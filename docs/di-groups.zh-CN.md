# 同一 World 的行为分组与 Microsoft DI

检查点为 `checkpoint/pre-di-groups-20261221`（`892e877`）。[可运行示例](../Arch.Behaviors.Sample/BehaviorGroupsDemo.cs)演示战斗与显示两个系统。运行 `dotnet run --project Arch.Behaviors.Sample -- groups`。

## 分组边界

选择一组需要共同装配的行为，把它们放进同一个 `BehaviorRuntime<TGroup>`。每个组单独维护描述符快照、计划、池、Graph、资源映射和故障报告。仍然按 Archetype 装配本组的全部适用实现。调用 `Borrow<T>` 或 `ForEach<T>` 时无需重新计算根依赖闭包。

```csharp
public sealed class Combat;
public sealed class Display;

[Behavior, BehaviorGroup<Combat>]
public sealed partial class HitBehavior : BehaviorBase, IHit {
    [FromComponent] private ComponentRef<HitPoints> _health;
    [FromResource] private DamageAmount _amount;
    public void Hit() => _health.Value.Current -= _amount.Value;
}
```

| 声明或配置 | 结果 |
|---|---|
| 普通 `[Behavior]` | 进入默认 `BehaviorCatalog` |
| `[Behavior, BehaviorGroup<Combat>]` | 只进入 `BehaviorCatalog<Combat>` |
| 多个不同的 `BehaviorGroup<T>` | 分别进入各组。同一具体类型在不同 Graph 中拥有不同实例 |
| `[Behavior(AutoRegister = false)]` | 保留生成的 Descriptor，关闭所有自动注册 |
| 抽象模板上的分组 | ARCHBEHAVIOR016。由具体行为声明组 |
| 显式描述符列表 | 替换自动目录，空列表有效，按传入顺序装配 |

泛型特性语法需要 C# 11 或更高版本。加载包含行为的程序集时，生成的模块初始化器注册描述符。只引用尚未加载的插件程序集不会触发注册。启动阶段完成加载和注册，随后再创建 Runtime。自动目录按程序集与类型身份稳定排序。已有 Runtime 不受后续注册影响。

组之间的 `[FromBehavior]` 不会自动穿透。必需的 One 缺失会按原有规则剔除消费者，Optional 缺失为 null，Many 可以为空。共享能力可以让同一行为加入多组。若要共享实例状态，可使用同一 World 的组件或同一作用域的外部服务。每组都可能重复构造公共行为，按实际使用设置池大小。分组不会为 World 或 Runtime 增加并发保证。

不用 Microsoft DI 时，直接构造 `new BehaviorRuntime<Combat>(world, initialPoolSize: 1)` 即可。构造接受现有的 resources、descriptors 和 services 参数。调用方负责先归还 Lease，再释放 Runtime，最后释放服务作用域与 World。

## 注册与注入

可选包 `Arch.Behaviors.DependencyInjection` 引用核心包和 Microsoft.Extensions.DependencyInjection.Abstractions。应用提供 Microsoft.Extensions.DependencyInjection 容器。核心包仍然只依赖 BCL 的 IServiceProvider 接口。使用与 Runtime 匹配的生成器重建行为声明。

```csharp
using Arch.Behaviors;
using Arch.Core;
using Microsoft.Extensions.DependencyInjection;

using var world = World.Create();
await using var provider = new ServiceCollection()
    .AddSingleton(world)
    .AddScoped<BattleLog>()
    .AddScoped<BattleSystem>()
    .AddBehaviors<Combat>(o => {
        o.InitialPoolSize = 1;
        o.Resources.Add(typeof(DamageAmount), new DamageAmount(12));
    })
    .AddBehaviors<Display>()
    .BuildServiceProvider(new ServiceProviderOptions {
        ValidateScopes = true,
        ValidateOnBuild = true
    });

await using var scope = provider.CreateBehaviorScope();
scope.ServiceProvider.GetRequiredService<BattleSystem>().Tick();
```

```csharp
public sealed class BattleSystem(BehaviorRuntime<Combat> combat,
                                 BehaviorRuntime<Display> display) {
    public void Tick() {
        combat.ForEach<IHit>(static target => target.Hit());
        display.ForEach<IShowHealth>(static target => target.Show());
    }
}
```

- `AddBehaviors()` 注册默认 Runtime。每种 Runtime 只注册一次。请使用这些工厂入口，直接 `AddScoped<BehaviorRuntime>()` 会让容器自动提供 IEnumerable&lt;BehaviorDescriptor&gt;，即使它为空也会覆盖默认目录，且绕过释放协调。
- 配置回调在每个作用域第一次解析该 Runtime 时执行。默认从当前 provider 解析 World。可设置 `o.World`，也可通过 `o.Services` 取得当前作用域的资源。World 应由应用显式共享，或在一个 scope 中注册为 Scoped。Transient World 无法保证组间共享。
- 显式模式使用 `o.Add(HitBehavior.Descriptor)` 或 `o.Descriptors = [HitBehavior.Descriptor]`。首次 Add 切换到显式列表。使用 `o.Descriptors = []` 明确选择空目录。初始池大小默认 8，可以逐组指定 0、1 或其他非负值。
- 每组在同一 scope 内获得固定 Runtime。同一 Scoped 注册在各组和普通业务系统中共享。不同 scope 之间重新解析。Transient 每个 Graph 的每个字段解析一次，复用期间保留。服务、外部资源和 World 的释放归其原始所有者负责。
- 配置工厂不会提前构造 Graph。容器的 ValidateOnBuild 无法验证行为字段。启动验收可在目标 Archetype 上调用 `Prepare(a, 1).RequireReady<IHit>().ThrowIfIncomplete()`，异步行为使用 PrepareAsync。

## 释放顺序

Graph 可能晚于 Runtime 很久才第一次请求 Scoped 服务。仅让容器逆序释放，服务可能在行为清理前就被销毁。集成包显式协调关闭，保留当前 scope 内的服务身份。

1. `CreateBehaviorScope()` 创建并拥有一个普通 DI scope。若已有外部 IServiceScope，先用 `BeginBehaviors()` 接入，结束时只关闭 Runtime。
2. 在解析依赖 Runtime 的系统之前打开作用域。未打开时，注册工厂会报告使用入口。每个 DI scope 允许一次行为生命周期。结束后不再解析或使用该 scope 的 Runtime。
3. 归还全部 Lease。关闭前统一调用 `EnsureCanDispose`，任何组存在活动 Lease、运行中的装配操作或同步关闭遇到异步专用行为，均可排除原因后重试，预检失败不会先关闭其他组。
4. 按 Runtime 创建顺序的逆序清理已使用的组，行为仍可使用已注入的服务。清理回调应避免重新借用其他组。如果回调改变其他组导致它拒绝关闭，保留服务并允许重试，已关闭的组保持关闭。
5. 已完成关闭的 Runtime 即使报告清理错误也不会阻止其他组清理。自有 scope 最后释放，多个失败合并报告。容器再次释放 Runtime 是幂等操作。外部 scope 仍由宿主释放。普通服务的 Dispose 此时不能再使用已关闭的 Runtime。

已有作用域的写法如下，两个句柄按声明的逆序释放。

```csharp
await using var hostScope = provider.CreateAsyncScope();
await using var behaviors = hostScope.BeginBehaviors();
hostScope.ServiceProvider.GetRequiredService<BattleSystem>().Tick();
```

只要服务或行为可能仅实现 IAsyncDisposable，就使用 await using。Runtime 只能预检自己拥有的行为，无法预检容器内所有服务。外部宿主应在关闭自己的 scope 之前等待行为清理完成。不要在共享同一 World 的不同组之间并发读写不安全的数据。

## 验证入口

[分组与生命周期测试](../Arch.Behaviors.Tests/Runtime/BehaviorGroupTests.cs)覆盖默认目录、显式空组、跨组隔离、同一 World、跨 scope 实例、同步与异步清理、失败继续和重试。[独立消费者脚本](../scripts/verify-packages.py)对运行库包、单独生成器和 DI 包分别在 net8.0 / net10.0 验证。DI 消费者只直接引用集成包和容器包，借此检查运行库、生成器传递依赖与跨程序集分组。

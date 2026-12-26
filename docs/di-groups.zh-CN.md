# 同一 World 的行为分组与 Microsoft DI

检查点为 `checkpoint/pre-di-groups-20261221`（`892e877`）。[可运行示例](../Arch.Behaviors.Sample/BehaviorGroupsDemo.cs)演示同一个 System 使用战斗和显示两组行为。运行 `dotnet run --project Arch.Behaviors.Sample -- groups`。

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
| 非泛型具体类上的 `[Behavior]` | 进入默认 `BehaviorCatalog` |
| `[Behavior, BehaviorGroup<Combat>]` | 只进入 `BehaviorCatalog<Combat>` |
| 多个不同的 `BehaviorGroup<T>` | 分别进入各组。同一具体类型在不同 Graph 中拥有不同实例 |
| `[Behavior(AutoRegister = false)]` | 保留生成的 Descriptor，关闭所有自动注册 |
| 泛型具体类 | 只生成绑定和元数据。可手动调用 `BehaviorCatalog<Combat>.Register(ValueBehavior<Health>.Descriptor)` |
| 抽象类或泛型类上的分组 | ARCHBEHAVIOR016。由非泛型具体子类声明组 |
| 显式描述符列表 | 替换自动目录，空列表有效，按传入顺序装配 |

泛型特性语法需要 C# 11 或更高版本。加载包含行为的程序集时，生成的模块初始化器注册描述符。只引用尚未加载的插件程序集不会触发注册。启动阶段完成加载和注册，随后再创建 Runtime。自动目录按程序集与类型身份稳定排序。已有 Runtime 不受后续注册影响。

组之间的 `[FromBehavior]` 不会自动穿透。必需的 One 缺失会按原有规则剔除消费者，Optional 缺失为 null，Many 可以为空。共享能力可以让同一行为加入多组。若要共享实例状态，可使用同一 World 的组件或同一作用域的外部服务。每组都可能重复构造公共行为，按实际使用设置池大小。分组不会为 World 或 Runtime 增加并发保证。

## 注册和作用域

核心包只依赖 BCL 的 `IServiceProvider` 接口。应用直接用 Microsoft DI 注册 World、Runtime 和 System，容器按各自的注册方式构造它们。Runtime 保留收到的 provider，不推断 World 的生命周期，也不会创建或释放 scope。

```csharp
using var world = World.Create();
await using var provider = new ServiceCollection()
    .AddSingleton(world)
    .AddScoped<BattleLog>()
    .AddSingleton(new BehaviorOptions<Combat> {
        InitialPoolSize = 1,
        Resources = new Dictionary<Type, object> { [typeof(DamageAmount)] = new DamageAmount(12) }
    })
    .AddScoped<BehaviorRuntime<Combat>>()
    .AddScoped<BehaviorRuntime<Display>>()
    .AddScoped<BattleSystem>()
    .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

await using var match = provider.CreateAsyncScope();
var system = match.ServiceProvider.GetRequiredService<BattleSystem>();
system.Tick();
system.Tick();
```

| World | Runtime | 用法 |
|---|---|---|
| Singleton | Singleton | 单世界长期运行。即使首次从子 scope 解析，行为也从根 provider 获取服务。System 可注册为 Singleton |
| Singleton | Scoped | 同一 World 上每个 scope 拥有独立的池和 Scoped 服务。适合需要隔离会话状态的 System |
| Scoped | Scoped | 每局创建一个 scope，使用 `AddScoped<World>(_ => World.Create())`。同一局的 System 和组共享 World，跨帧复用池 |
| Scoped | Singleton | Singleton 会持有短生命周期的 World。开启上面的作用域验证后，普通闭合类型注册会在构建容器时报告错误 |

使用 Scoped Runtime 的 System 通常也注册为 Scoped。Singleton System 不应捕获 Scoped Runtime。Transient Runtime 每次解析都会新建一套计划缓存和池，使用解析它的 provider。避免每帧新建 scope 或解析 Transient Runtime。共享 World 的组仍需由宿主安排访问顺序。

默认组用 `services.AddScoped<BehaviorRuntime>()`。所有类型组采用同一种生命周期时，可注册开放泛型 `services.AddSingleton(typeof(BehaviorRuntime<>), typeof(BehaviorRuntime<>))` 或对应的 Scoped 形式。各组生命周期不同时，分别注册具体类型即可。

## 配置与手动构造

默认组使用 `BehaviorOptions`，类型组使用 `BehaviorOptions<TGroup>`。配置可以省略，同步池首次使用时默认预填 1 个 Graph。同步嵌套借用可按需扩容。需要固定预热量时显式设置 InitialPoolSize，异步池使用 PrepareAsync。需要每局独立资源时，可按 Scoped 注册对应的配置工厂。Runtime 在构造时复制资源映射并冻结描述符，资源对象本身仍归调用方所有。容器中的 `IEnumerable<BehaviorDescriptor>` 不参与自动目录选择。

```csharp
using var combat = new BehaviorRuntime<Combat>(world, options: new() {
    InitialPoolSize = 1,
    Resources = new Dictionary<Type, object> { [typeof(DamageAmount)] = new DamageAmount(12) }
});
```

手动指定实现时可用 `new BehaviorRuntime(world, descriptors: [HitBehavior.Descriptor], resources: resources)`。旧版只传 `initialPoolSize` 或 `resources` 的调用改用 `options:`。可枚举的延迟序列可传给 `BehaviorOptions.Descriptors`。

## 并行遍历

```csharp
runtime.ParallelForEach<IMovement>(m => m.Update(dt), maxDegreeOfParallelism: 4);
```

调用方负责确认回调、共享服务、资源和跨实体访问可以安全并行。每段 Chunk 独占一个 Graph，同一 scope 中的 Scoped 服务仍可被多个 Graph 共享。例如上面示例的 BattleLog 写入普通 List，需要同步或改为分批汇总才能用于并行遍历。

调用线程负责借用、装配和归还，工作线程只在自己的区间内绑定和执行同步回调。默认并行度为处理器数。同步池可按需扩容，仅异步清理的池需要 PrepareAsync。可用 Graph 少于并行度时，已有实例分摊全部 Chunk。回调顺序不固定，禁止在回调中重入同一 Runtime、改变 World 结构或使用 async lambda。回调异常会在工作线程结束、Graph 归还后以 AggregateException 抛出，已完成的写入保留。

## 服务解析和释放

`[FromService]` 在 Graph 装配时逐字段解析一次。池复用、切换实体和 Tick 都不重新注入。Singleton Runtime 不应依赖 Scoped 服务。字段由生成代码延迟解析，容器构建时看不到这条依赖。开启 `ValidateScopes` 时，根 provider 拒绝解析 Scoped 服务，必需字段的消费者会变为 Unavailable，独立行为仍然可用。可选字段按原有规则取默认值并记录诊断。

宿主在结束 scope 前停止 System 并归还全部 Lease。有仅支持异步释放的对象时使用 `await using` 和 `CreateAsyncScope()`。Runtime 只清理自己接管的行为实例。外部服务、资源和 World 由容器或创建者管理。延迟解析的服务可能先于行为释放，因此 `Behavior.Dispose` 只清理自有资源。需要服务参与的结算或保存工作应在 scope 有效时由 System 显式完成。

[集成测试](../Arch.Behaviors.Tests/Runtime/BehaviorGroupTests.cs)覆盖作用域、目录和分组隔离。[独立消费者验证](../scripts/verify-packages.py)在 net8.0 和 net10.0 分别检查运行库包、单独生成器和标准 DI 跨程序集分组。

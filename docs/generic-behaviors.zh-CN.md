# struct Behavior 与泛型依赖特化

> 需要描述符协议 6。升级时用配套生成器重新编译行为程序集。基本解析规则见[行为解析与装配](di-redesign.zh-CN.md)。

同一 Runtime 内，每个 Archetype 的解析计划决定实现和闭合类型。每个 Graph 按这份计划创建实例。调用方仍通过业务接口使用 `Borrow`、`ForEach` 和 `ParallelForEach`。

## 如何声明依赖

下面的伤害结算要求生命值行为按值注入，护甲可选，效果列表允许混合多种实现。示例省略业务契约和组件定义。

```csharp
[Behavior]
public partial struct HealthBehavior : IHealth {
    [FromComponent] private ComponentRef<Health> _health;

    public void Reduce(float amount) => _health.Value.Current -= amount;
}

[Behavior]
public sealed partial class DamageBehavior<THealth, TArmor>
    : BehaviorBase, IDamageable
    where THealth : struct, IHealth
    where TArmor : IArmor
{
    [FromBehavior] private THealth _health;
    [FromBehavior] private TArmor? _armor;
    [FromBehavior] private IReadOnlyList<IDamageEffect> _effects;

    public void Damage(float amount) {
        amount = _armor?.Mitigate(amount) ?? amount;
        foreach (var effect in _effects)
            amount = effect.Apply(amount);
        _health.Reduce(amount);
    }
}
```

显式目录写作 `descriptors: [HealthBehavior.Descriptor, DamageBehavior.Descriptor]`。生成器为 `DamageBehavior<THealth, TArmor>` 生成同名非泛型静态类 `DamageBehavior`，用于声明开放类型的描述符及模块初始化器。请为此入口保留名称，同一命名空间内避免多个泛型行为共用同一短名称。自动注册和分组写法与普通 class 一致。

如果选中值类型 `PhysicalArmor`，计划闭合为 `DamageBehavior<HealthBehavior, PhysicalArmor>`。如果该 Archetype 没有护甲实现，计划闭合为 `DamageBehavior<HealthBehavior, IArmor>`，注入 null。两种情况使用相同的业务代码。

| 字段声明 | 表达的要求 |
|---|---|
| `IArmor`、`IArmor?` | 普通 One、Optional，通过接口访问。struct 提供者共享 Graph 内的装箱对象 |
| `TArmor`、`TArmor?` | 泛型 One、Optional，按计划闭合。实际为 struct 时复制值，class 时保存引用 |
| `IReadOnlyList<IArmor>`、`IEnumerable<IArmor>`、`IArmor[]` | 异构 Many，允许混合 class 和装箱 struct |

**选择建议**　希望护甲在任何装配故障下都能被忽略时，使用 `IArmor?`。希望有护甲实现时特化调用，并能接受值类型装配失败阻塞结算时，使用 `TArmor? where TArmor : IArmor`。

class 和 struct 都可声明泛型依赖。class 沿用 `BehaviorBase` 和现有清理协议。struct 采用值语义，允许复制，不拥有资源，不实现 `IDisposable` 或 `IAsyncDisposable`。普通字段在各副本之间独立，持久业务状态放在组件或共享服务中。复制引用不会复制服务实例。

## 解析计划如何闭合类型

1. 源码生成器从每个 `[FromBehavior]` 泛型参数的约束提取唯一业务契约。开放泛型定义只注册一次，沿用分组、显式目录和 `AutoRegister` 规则。
2. 计划编译器沿用组件筛选、缺少必需依赖时的结构排除、候选支配关系和优先级规则。先冻结每个契约的单值选择与 Many 列表。
3. 对选中的实现检查约束，按提供者在前的顺序闭合泛型。缓存闭合类型、工厂和注入方式。闭合后根据字段能否容纳 null 确定故障传播关系。
4. 在 `Explain` 中报告结果。编译计划不调用业务工厂、服务提供器或池事件。预热、扩池和 `RepairAsync` 均复用同一计划。

**同一契约只有一个单值选择结果。** 假设优先级较高的 `MagicArmor` 是 class，优先级较低的 `PhysicalArmor` 是 struct。要求 `struct, IArmor` 的消费者因约束不匹配而不可用。普通 `IArmor` 消费者仍使用 `MagicArmor`，Many 仍可包含两个实现。不会为个别消费者改选低优先级实现。

| 约束 | 唯一选中 struct | 唯一选中 class |
|---|---|---|
| `where T : IArmor` | 具体 struct | 具体 class |
| `where T : struct, IArmor` | 具体 struct | 消费者静态不可用 |
| `where T : class, IArmor` | 消费者静态不可用 | 具体 class |

显式 `class` 和 `struct` 都要求计划找到匹配的具体实现。即使 CLR 允许接口作为 `class` 约束的类型实参，本设计仍将缺少具体实现视为约束无法满足。

### One、Optional 和 Many

**One** 缺少候选时按原规则结构排除消费者。存在歧义、无法闭合或约束不匹配时，静态阻塞消费者。选中实现后，提供者的故障沿强依赖传播。

**Optional** 分两步处理。解析时判断是否能够确定类型。类型确定后，判断字段是否能表示缺失。下表最后两列假设选中的类型满足约束且已经闭合，但实例因静态阻塞、工厂或外部依赖失败而不可用。

| 字段与约束 | 无候选或歧义 | 选中的 struct 不可用 | 选中的 class 不可用 |
|---|---|---|---|
| `IArmor?` | null | null | null |
| `T? where T : IArmor` | 以 `IArmor` 闭合，注入 null | 消费者不可用 | null |
| `T? where T : struct, IArmor` | 无法闭合，消费者不可用 | null | 不符合约束 |
| `T? where T : class, IArmor` | 无匹配实现，消费者不可用 | 不符合约束 | null |

歧义保留诊断。已经选中但因递归等原因无法构造其类型时，报告闭合失败。装配阶段不更换类型、不重新选举，也不把未绑定的 `default(T)` 当作缺失值交给业务代码。

这里的区别来自 C# 字段布局。只有接口约束时，`T?` 代入 `PhysicalArmor` 得到的字段仍是 `PhysicalArmor`，无法存储 null。显式 `struct` 约束下的 `T?` 是 `Nullable<PhysicalArmor>`。前者在选中值类型后建立强依赖，后者只要求类型可确定，实例仍是可选的。生成器须保留源码中声明的 Optional 信息，单看闭合后的字段类型无法还原声明。

**Many** 保持冻结顺序，包含所有健康实现，包括单值竞争中落选的实现。集合始终非 null，数组各自独立，元素共享 Graph 实例。`RequireAll` 对所有计划内提供者建立强依赖，空集合满足要求。

## Graph 如何装配和切换 Chunk

### 只在装配时注入值副本

每个 Graph 为每个参与装配的实现创建一个实例。struct 在这里装箱一次。普通接口字段、同一实现提供的多个契约、Many 元素及 Lease 接口查询均指向这个装箱对象。泛型值字段持有独立副本。

1. 创建实例并解析外部服务与资源。每个外部字段只在原实例上解析一次，副本不会再次请求 DI。
2. 沿计划中的强依赖传播失败，清理不可用的已接管实例，构建健康集合。
3. 先连接普通接口、Many 和引用类型字段。再按值依赖的拓扑顺序复制已经连接完整的 struct，最后发布 Graph。

同一池的 Graph 可以因工厂或服务故障而具有不同的健康集合。计划选中的类型、依赖关系和闭合工厂保持一致。

### 切换 Chunk 时原地更新

[ComponentRef](../Arch.Behaviors/ComponentRef.cs) 保存组件数组和共享的 Binding。切换 Chunk 要刷新数组。切换实体只需修改 Binding 上的 `EntityIndex`。

`BindChunk` 遍历 Graph 中的健康实例。每个实例绑定自己的组件，并对内部按值存储的依赖递归传入可写 `ref`。下面是生成逻辑示意，`BindValue` 表示框架内部操作。

```csharp
void BindComponents(ref Chunk chunk) {
    _armor = new ComponentRef<Armor>(chunk.GetArray<Armor>(), Binding);
    BindValue(ref _resistance, ref chunk);
}
```

| 实际存储方式 | 更新方式 |
|---|---|
| 普通 struct 字段，包括仅有接口约束的 `T?` 闭合成 struct | 直接递归修改字段，保留副本自身的普通字段 |
| `Nullable<T>` | 无值时跳过。有值时取出局部副本，按 ref 绑定后写回原字段 |
| class、接口、Many | 当前消费者跳过。Graph 统一更新引用指向的实例，包括装箱 struct |

装箱实例要在原箱内更新。把接口强转成 struct 后修改临时值，会让接口消费者继续访问旧数组。值字段同样不能先转成接口再调用绑定方法，否则可能修改新箱中的副本。

例如 `Damage` 和 `Heal` 各自嵌入一份 `Health`，普通接口还引用装箱的 `Health`。从 Chunk A 切到 B 后，三份存储都必须指向 B。递归绑定可能重复查询同一组件数组，但无需在每次换块时从 Graph 取回整份 struct 覆盖字段。每个并行分区只更新自己借用的 Graph。

`MoveToIndex` 仍只写共享索引。特化机制不在逐实体路径上增加类型判断、反射、装箱、依赖解析或副本同步。

### 哪些环允许存在

| 声明关系 | 结果 |
|---|---|
| A 通过接口引用 B，B 通过接口引用 A | 允许，先建实例再连接 |
| `A<B>` 嵌入 B，B 通过接口引用 A | 允许，递归更新在接口处停止 |
| `A<TB>` 和 `B<TA>` 都要求对方的具体闭合类型 | 无法有限闭合，即使两者都是 class 也阻塞相关实现 |

计划编译器分别处理类型闭合顺序、值副本注入顺序和故障传播。普通引用环不参与泛型递归检测。闭合失败只影响相关实现和依赖它们的消费者，其他契约继续工作。

## 实现范围与诊断

- 生成器支持非泛型和泛型的 class、struct。类型参数须用于单值 `[FromBehavior]` 字段，并明确一个业务契约。第一版不推导开放泛型业务契约、交集查询、泛型 Many 及组件、服务或资源的类型参数。
- 无法确定契约、未使用的类型参数、不支持的字段形状和 struct 清理协议在编译期报告。约束不匹配、缺少闭合类型和递归闭合由 `Explain` 报告，给出消费者、参数、契约、选中实现和失败原因。Graph 装配报告保留实例故障及传播路径。
- [Descriptor 工厂](../Arch.Behaviors/BehaviorDescriptor.cs)返回 `IBehaviorInstance`，class 仍继承 `BehaviorBase`。可写的 partial struct 由生成器提供 Binding、自动字段布局和显式协议实现。`Graph.Behaviors` 公开 `IReadOnlyList<IBehavior>`。值字段由[按类型缓存的 ref 委托](../Arch.Behaviors/IBehaviorInstance.cs)原地绑定，第一次绑定该值类型时创建委托。
- [计划编译器](../Arch.Behaviors/BehaviorSpecialization.cs)通过 `MakeGenericType` 闭合实现并缓存生成工厂的委托。`Explain` 中成功的实现显示闭合类型。无法闭合时保留开放类型，查看 `StaticIssues` 中的 `GenericClosure`、`TypeParameter`、`ProviderType` 和 `ClosureFailure`。Native AOT 和裁剪尚未验证。

## [验收测试](../Arch.Behaviors.Tests/Runtime/GenericBehaviorTests.cs)

| 场景 | 应观察到的结果 |
|---|---|
| 高优先级 class 与低优先级 struct 同时实现护甲 | struct 约束消费者受阻，普通消费者仍使用 class，Many 顺序不变 |
| 同一计划预热两个 Graph，护甲工厂仅第一次失败 | 两个 Graph 闭合类型相同。按 Optional 表验证失败传播，修复时不重新选型 |
| 同一 struct 提供两个接口，另有 Many 和泛型消费者 | 接口与集合共享同一箱，泛型字段独立，外部字段只解析一次 |
| 两层嵌套、菱形值依赖、可空值有值及无值，依次切换 A → B → A | 从各入口读写的都是当前 Chunk 内指定行，旧 Chunk 数据不被误写，普通副本字段未被重置 |
| 混合引用环与递归泛型环同时出现 | 前者可绑定，后者有明确诊断，独立契约仍可借用 |
| 串行与并行遍历，含已预热的池 | 结果一致，Graph 独立，热循环无新增逐实体分配 |

性能验证沿用[伤害结算基准](damage-benchmark.zh-CN.md)的等价工作量。对比原生 Arch、class 接口、装箱 struct 接口、class 内嵌泛型值依赖和全 struct 组合。分开测首次计划编译、首次执行、预热遍历和频繁切换 Chunk。已有[控制变量测试与 JIT 汇编](damage-benchmark.zh-CN.md#控制变量与-jit-汇编)。当前伤害场景只特化计算器和护盾，尚未单独测量依赖深度、共享分支数量和 JIT 代码体积的影响。

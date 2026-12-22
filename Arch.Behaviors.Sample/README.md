# Arch.Behaviors 示例

需要 .NET 10 SDK。在仓库根目录运行：

```bash
dotnet run --project Arch.Behaviors.Sample
```

默认按顺序执行全部五个场景。也可以单独运行：

```bash
dotnet run --project Arch.Behaviors.Sample -- gameplay
dotnet run --project Arch.Behaviors.Sample -- services
dotnet run --project Arch.Behaviors.Sample -- groups
dotnet run --project Arch.Behaviors.Sample -- resilience
dotnet run --project Arch.Behaviors.Sample -- async
dotnet run --project Arch.Behaviors.Sample -- --list
```

每条 `[ok]` 对应实际检查的结果；预期不成立时程序失败。未知参数退出码为 2。示例只使用内存对象，无外部服务或网络要求。

## 阅读顺序

| 场景 | 入口与声明 | 重点 |
|---|---|---|
| gameplay | [GameplayDemo](Gameplay/GameplayDemo.cs)、[Contracts](Gameplay/Contracts.cs) 和同目录行为 | 组件选择、One/Many、优先级、排除条件、状态与渲染遍历 |
| services | [ServiceInjectionDemo](ServiceInjectionDemo.cs) | 抽象模板的私有注入字段、资源、Scoped 服务、MoveTo、Graph 与实体状态 |
| groups | [BehaviorGroupsDemo](BehaviorGroupsDemo.cs) | 战斗和显示各自拥有 Runtime，在同一作用域中连续运行两帧，共享 World 和 Scoped 服务 |
| resilience | [DegradationDemo](DegradationDemo.cs) | 必需服务失败、强弱依赖、故障报告、冻结选择与显式恢复 |
| async | [AsyncLifetimeDemo](AsyncLifetimeDemo.cs) | PrepareAsync、Busy、同步租借和异步释放 |

[Program](Program.cs) 仅负责场景选择；[SampleOutput](SampleOutput.cs) 负责输出和结果检查。分组示例使用自动注册。其他场景的具体行为使用 `AutoRegister = false`，每个场景显式列出 Descriptor，避免增加一个场景时污染其他 Runtime 的目录。正常应用也可使用默认自动注册；两种方式都使用同一份生成元数据。

## gameplay：组合与实际状态变化

玩家有 GridPosition、Health、Shield；幽灵有 FloatingPosition、Shield、Frozen；中毒角色有 GridPosition、Health、Poisoned。

- DamageDispatcher 的 One IPosition 随 archetype 选择坐标实现，Many IDamageable 提供全部健康层。一次命中平行作用于每层，用于演示组合，不模拟“护盾先吸收、再扣血”的战斗算法。
- 玩家 IDamageable 单值为 Ambiguous，TryGet 返回 false，但 Many 仍有 health/shield 两个结果。
- 两个 grid 渲染实现同时健康，Priority 10 的详细渲染胜出；Priority 0 的实现仍在 Many 中。
- Frozen 排除幽灵的 floating 渲染。Missing 是正常不参与，不会把 Graph 标为 Degraded。
- 伤害调度器只实现 IDamageDispatcher；中毒和冰冻各自实现 IStatusAction。状态遍历执行两个回调，幽灵剩余冻结回合变为 1，中毒角色生命从 42 降至 37。没有状态的玩家正常跳过。

在同一个实体上组合多个 IStatusAction 实现时，单值 ForEach 不会替你选择“全部状态”。应用应使用 Many，或为不同调度职责定义独立契约。

## services：三种状态寿命

VisitTrackingTemplate 声明必需 VisitCounter、可选 IVisitObserver 和必需资源 VisitOptions；VisitBehavior 只声明本层组件和行为逻辑。

| 状态 | 存放位置 | 示例结果 |
|---|---|---|
| 每实体访问次数 | VisitTarget 组件 | actor 1 为 2，actor 2 为 1 |
| 当前池化实例累计次数 | VisitBehavior 普通字段 | 移动及再次租借后累计为 3 |
| 当前外部 scope 总次数 | Scoped VisitCounter | 两个不同 Graph 共享同一服务，总次数为 3 |

Explain 不调用服务工厂。实际准备后验证 IVisit；缺少可选观察者属于正常情况。Scope 必须覆盖 Runtime 的整个使用期：先归还 Lease，再关闭 Runtime，最后关闭 scope。示例检查 Runtime 没有释放外部服务，scope 才释放它。资源是调用方提供的精确类型映射，没有容器回退。

不要把普通 Behavior 字段误当实体状态，也不要在 Lease 归还后持有 Behavior/组件引用。示例中跨 Lease 保留的 VisitCounter 是外部 scope 拥有的服务。

## resilience：故障隔离与恢复

通过真实 Microsoft DI 的 transient 工厂模拟效果后端离线，Behavior 的声明与工厂仍由生成器负责。

| 消费方式 | 后端离线 | 显式修复后 |
|---|---|---|
| One IRecoverableEffect | 消费者 Unavailable | Ready，可调用已连接协作者 |
| Optional IRecoverableEffect? | 消费者保留，字段 null | 字段连接到恢复的效果 |
| Many IDemoEffect | 只保留健康效果，数量 1 | 两个效果，数量 2 |
| RequireAll Many | 消费者 Unavailable | Ready，完整集合数量 2 |
| 独立移动能力 | 继续工作 | ECS 中的移动距离仍为 1 |

恢复效果的 Priority 更高，所以 IDemoEffect 的单值绑定在离线时为 Unavailable，不能因为另一个效果健康就自动改选。报告展示根服务错误、强依赖传播和字段降级。

Prepare(0) 不创建服务，不等于已验证实际能力。准备一个实例后只要求移动 Ready，允许其他能力 Degraded。将服务工厂切换为可用也不会自动改变现有 Graph；TryBorrow 不重试。归还全部 Lease 后 RepairAsync 创建完整候选、确认原有能力不丢失，再替换 Graph。持久组件状态留在 ECS 中。

业务 Apply 的异常在此向调用方传播，不能被当作 DI 构造故障。游戏调度层若希望逐效果捕获并继续，应明确实现该执行策略。

## async：预热与释放

AsyncAssetBehavior 只实现 IAsyncDisposable，并拥有一个内存流。异步能力要求来自清理协议，不表示每次访问资产都必须异步。

1. 没有预热时，TryBorrow 返回 AsyncPreparationRequired。
2. PrepareAsync 实际创建并验收实例；后续 Borrow/归还是同步的。
3. 唯一 Ready Graph 正被借用时，再借同能力返回 Busy，不误报为从未准备。
4. 归还不释放实例；离开 await using 后确认异步清理完成一次。

Lease 保持在同步辅助方法作用域，不跨 await。清理方法容忍外部字段尚未赋值，以支持部分构造后的撤销。

生成源可在 `obj/Debug/net10.0/generated/` 查看。不要编辑这些文件；修改 `[Behavior]` 声明后重新编译。更多规则见[行为解析与恢复](../docs/di-redesign.zh-CN.md)。

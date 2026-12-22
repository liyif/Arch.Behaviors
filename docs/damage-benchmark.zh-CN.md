# 伤害结算业务基准

本实验比较同一帧中 4,096 个目标各自受到一次攻击的成本。每个目标都有输入 Hit 和生命值 Health，分布在 32 个 Archetype 中。8 种可选组件决定该实体执行的计算和副作用。使用 Arch 2.1.0 公共查询接口，全程单线程，不直接遍历 Chunk。

## 业务与等价性

[公共规则](../benchmarks/Arch.Behaviors.DamageBenchmarks/Damage.cs)按顺序计算多段伤害、Boss 上限、护甲减免、抗性取整、免疫、护盾吸收，写入本次实际伤害与生命值，最后记录待反伤、怒气和统计。反伤只记录在防守方，不进行跨实体写入。因此多系统可以先为所有目标执行一个阶段，再进入下一阶段。此比较不涵盖必须在同一实体上立即递归处理的事件。

护盾按实体错开相位，每 4 帧补充一次。攻击力、免疫开关、上限、护甲和抗性等随实体变化。固定攻击输入用于持续重放，生命值使用足够大的初值，避免预热导致目标死亡或全场护盾耗尽。所有方法都写入 Hit.Last，多系统同时用它保存中间值。各路径在计时内读取相应的组件，准备阶段只确定调度，不预计算伤害。

[独立参考算法](../benchmarks/Arch.Behaviors.DamageBenchmarks/Reference.cs)不调用公共规则。每个实现使用独立 World，对每个实体连续 8 帧核对组件是否存在及全部字段，覆盖一轮 Graph 复用和两次护盾充能。Behavior 还检查处理数量、跳过列表、池余量和活动 Lease。校验在计时外运行。

| 场景 | 能力分布 | 组合数 | 分支式访问 | 多系统访问 | 特化式访问 | Behavior 访问 |
|---|---|---:|---:|---:|---:|---:|
| Full | 全部拥有 8 项能力 | 1 | 4,096 | 32,768 | 4,096 | 4,096 |
| Mixed | 每个能力覆盖一半实体，平均 4 项 | 32 | 4,096 | 20,480 | 4,096 | 4,096 |
| Sparse | 75% 无可选能力，25% 恰有 1 项 | 9 | 4,096 | 8,960 | 4,096 | 4,096 |

访问次数按实际匹配的实体回调计算，由场景掩码推导，不在热循环插桩。所有实体都能受伤。Sparse 的稀疏指业务能力分布，与旧基准中许多 Archetype 不匹配的场景不同。

## 四种实现

- [ArchBranch](../benchmarks/Arch.Behaviors.DamageBenchmarks/ArchPasses.cs) 每帧 1 次 InlineEntityQuery，直接取得 Hit 和 Health，用 TryGetRef 取 8 项可选组件。在业务组合随时可能变化时可直接复用。
- **ArchSystems** 每帧 10 次 InlineQuery。普通目标与 Boss 分开算伤害，有盾与无盾分开扣血，中间 3 个修正系统，最后 3 个监听系统。这种实现允许各系统连续处理一批同类组件。
- [ArchSpecialized](../benchmarks/Arch.Behaviors.DamageBenchmarks/generate-specialized.py) 在构建期为 8 个能力位生成 256 个强类型回调。WithAll 和 WithNone 只匹配能力，不受额外标签影响。建场时根据场景已知组合准备并缓存委托，每帧分别调用 1、32、9 次 InlineQuery。若运行中出现新的能力组合，必须补充调度表。该场景没有结构变更。
- [Behaviors](../benchmarks/Arch.Behaviors.DamageBenchmarks/DamageBehaviors.cs) 每帧调用 1 次 ForEach。每 Archetype 预填 8 个 Graph，One 按组件条件选普通或 Boss 计算器，Optional 注入护盾，两个 Many 用注入数组顺序调用修正器和监听器。数组是 Graph 级快照，循环内无集合拷贝。描述符显式排序，系统不依赖类型名排序。

新增一种独立监听器时，Behavior 需要实现监听接口并注册描述符，根流程不变。分支式要在主回调添加一次查找，多系统增加一条查询及其调用，特化式要扩展生成规则和掩码。当前生成器 64 行，生成 4,361 行 C#，新增一个独立二元维度会使可选组合从 256 增至 512。生成代码量与人工维护量应分开看。四组都需要同步更新测试数据和参考算法。

## 复现

见[运行说明](../benchmarks/README.md)。稳态使用 [DamageBenchmarks](../benchmarks/Arch.Behaviors.DamageBenchmarks/DamageBenchmarks.cs)，每个测例仅构建自己所需的执行路径。[StartupBenchmarks](../benchmarks/Arch.Behaviors.DamageBenchmarks/StartupBenchmarks.cs) 每次操作创建新的 World，填充实体，构造查询或预填 Graph，执行第一帧，然后释放。包含公共建场成本，不含进程启动、构建和首次 JIT。报告的分配量是每次操作的托管分配总量，无法代表存活内存。

```sh
cd benchmarks/Arch.Behaviors.DamageBenchmarks
dotnet build -c Release
dotnet run -c Release --no-build -- --verify
taskset -c 4 dotnet run -c Release --no-build -- --filter '*' --job short --iterationCount 8 --warmupCount 4 --iterationTime 300 --exporters json
taskset -c 4 dotnet run -c Release --no-build -- --startup --filter '*' --job short --iterationCount 8 --warmupCount 4 --iterationTime 300 --exporters json
taskset -c 4,5 dotnet run -c Release --no-build -- --filter '*' --job short --iterationCount 10 --warmupCount 5 --iterationTime 300 --exporters json
```

[场景矩阵](../benchmarks/Arch.Behaviors.DamageBenchmarks/Scene.cs)还覆盖固定 0/2/4 项能力、1/8/128 个 Archetype、65,536/262,144 个实体、4/16 段攻击。它是按维度选点的 13 个场景。额外验证用 8,192 个实体、256 个 Archetype 覆盖全部组合。计时只选取上表三组，完整矩阵用于正确性验证。

## 2026-12-21 实测

Ryzen 9 7900X，Linux x64，.NET SDK 10.0.116，运行时 10.0.16，Release，默认分层编译，Workstation GC，BenchmarkDotNet 0.15.8。进程使用普通优先级，系统未允许 BenchmarkDotNet 提升优先级。每组每方法独立启动一个进程，表内为 BenchmarkDotNet 报告的算术均值，保留原始采样与异常值记录。

[首次短跑](../benchmarks/results/damage-20261221/pilot-insufficient-warmup.json)没有额外预热，Full 的 Behaviors 正式采样从约 630 µs 下降至 77 µs，多系统也从约 97 µs 降到 36 µs。因此排除该轮，不用其均值推断稳态。随后各实现均在 GlobalSetup 完成正确性校验后额外运行至少 4 秒，再由 BenchmarkDotNet 校准、预热、计时。以下两轮的 CPU 亲和性和采样数不同，不合并为一个均值。

### 新建 World 至释放

[原始数据](../benchmarks/results/damage-20261221/startup-cpu4.json)。每格为一次新建、准备、首帧、释放的总时间和总分配。单位为 ms / KiB。CPU 4，每例 8 次采样。

| 场景 | Arch 分支式 | Arch 多系统 | Arch 特化式 | Behaviors |
|---|---:|---:|---:|---:|
| Full | 0.566 / 810 | 0.783 / 822 | 0.443 / 811 | 8.141 / 4,408 |
| Mixed | 0.456 / 883 | 0.390 / 893 | 0.596 / 914 | 7.105 / 4,037 |
| Sparse | 0.389 / 1,064 | 0.369 / 1,073 | 0.553 / 1,074 | 5.772 / 3,551 |

全量预填 32 × 8 = 256 个 Graph 的成本很明显。此配置沿用满池实验，单线程非嵌套业务本身并不要求同时有 8 个可用 Graph。不能把差值归到某一次注入或单个 Graph。Full 多系统以及 Sparse 特化的时间标准差分别约 230 和 165 µs，原生路径之间的启动排名不宜外推。

### 预填后的每帧耗时

每格为每帧 µs，[CPU 4，8 次采样](../benchmarks/results/damage-20261221/steady-cpu4.json) / [CPU 4 和 5，10 次采样](../benchmarks/results/damage-20261221/steady-cpu4-5.json)。后者同样是单线程业务，允许运行时后台线程使用另一颗核心。所有路径使用同一业务规则与输入。

| 场景 | Arch 分支式 | Arch 多系统 | Arch 特化式 | Behaviors |
|---|---:|---:|---:|---:|
| Full | 156.99 / 170.95 | 36.28 / 37.34 | 18.18 / 25.80 | 69.65 / 94.04 |
| Mixed | 135.37 / 127.90 | 19.85 / 19.78 | 13.70 / 11.61 | 45.86 / 46.47 |
| Sparse | 166.88 / 92.38 | 17.59 / 5.28 | 4.37 / 3.49 | 16.96 / 17.41 |

两轮均观察到 Behaviors 分配 **32 B/帧**，对应一次迭代报告，三种 Arch 实现均为 0 B/帧。Mixed 中 Behaviors 平均每实体约 11 ns。与多系统相比，每 4,096 个实体每帧多花约 26–27 µs，与特化式相比多花约 32–35 µs。相对逐实体查找可选组件的分支式，节省约 81–90 µs。

两轮 Full 和 Mixed 都是特化式最快，多系统其次，Behaviors 快于分支式。多系统在 Mixed 需要 5 倍的实体回调，依然比 Behaviors 快。单凭遍历次数无法预测总耗时。这里的多系统能顺序处理组件，单个回调很短，反伤也允许延后记录。结果不支持仅为提速把这种系统改写成行为图。

Sparse 首轮分支式标准差约 52 µs，特化式在最后两个样本也出现阶跃。多系统从首轮约 17.6 µs 到复测 5.3 µs，差异足以改变排名。不能据首轮结果声称 Behaviors 在稀疏场景比多系统快，也不能把全部变化归因于 CPU 亲和性。两轮均未排除系统负载、分层编译和代码布局的影响。

[完整校验输出](../benchmarks/results/damage-20261221/verification.txt)列出每个场景的调度和访问次数。原始 JSON 的 Measurements 包含预热与正式样本，Statistics 包含 BenchmarkDotNet 统计结果，Memory 包含每次操作的分配。

## Beta 默认预填量复测

在同一次 BenchmarkDotNet 运行中比较每池预填 1 和 8 个 Graph。4,096 个实体，32 个 Archetype，单线程，无嵌套。以新建 World、建场、预填、执行首帧和释放为一次操作。下表给出均值和每次操作的托管分配量。[原始测量](../benchmarks/results/damage-20261221/startup-pool-size.json)包含 15 个测例。

| 场景 | 1 个 Graph，µs / KiB | 8 个 Graph，µs / KiB |
|---|---:|---:|
| Full | 1074.9 / 2588 | 1797.0 / 4364 |
| Mixed | 963.9 / 2477 | 1633.3 / 3998 |
| Sparse | 795.6 / 2429 | 1199.3 / 3528 |

本轮 CPU 亲和性为 4 和 5，和上面的单核结果分开解读。每池预填 1 个 Graph 时，三组耗时下降约 34%–41%，分配量降低约 31%–41%。这些数据描述整个建场和首帧流程，无法推出稳态帧耗时变化。两种配置都通过连续 8 帧的逐实体结果校验。

在基准项目目录用以下命令复现。BehaviorsSingleGraph 显式预填 1 个，Behaviors 保留历史对照的 8 个，二者都不依赖 Runtime 的默认值。

```sh
dotnet build -c Release
taskset -c 4,5 dotnet run -c Release --no-build -- --startup --filter '*' --job short --iterationCount 8 --warmupCount 4 --iterationTime 300 --exporters json
```

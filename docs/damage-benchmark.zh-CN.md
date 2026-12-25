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

## 泛型与 struct 对照

在原有四种实现的基础上，[值类型对照组](../benchmarks/Arch.Behaviors.DamageBenchmarks/ValueDamageBehaviors.cs)保留相同组件、Many 顺序和护盾逻辑。`Boxed` 使用原 class 根行为，通过接口调用 struct 提供者。`Embedded` 将计算器和可选护盾按具体类型嵌入泛型 class。`Values` 进一步把根行为改成 struct。三组的修正器与监听器都通过接口数组调用，根行为仍由 `ForEach<IDamageable>` 访问。

以下为 Mixed 场景的一次独立 ShortRun，使用 .NET 10.0.16、Ryzen 9 7900X、单进程、3 次预热和 3 次正式测量。只在本表内比较。原有完整实验见下文。

| 实现 | 每帧均值 | 每帧分配 |
|---|---:|---:|
| ArchSpecialized | 11.03 μs | 0 B |
| Behaviors | 42.26 μs | 32 B |
| Boxed | 47.37 μs | 32 B |
| Embedded | 44.60 μs | 32 B |
| Values | 49.59 μs | 32 B |

这轮短测中，特化单值依赖没有超过原 class 方案。Many 和根接口调用仍然存在，嵌入字段还会增加换块工作量。仅凭这些测量无法分离各项成本。用 `--specialization` 可单独测量计划编译、已预热 Graph 的首次遍历和含借还的换块成本。

```sh
cd benchmarks/Arch.Behaviors.DamageBenchmarks
dotnet run -c Release -- --job short --filter '*ArchSpecialized*Mixed*' '*Behaviors(*Mixed*' '*Boxed*Mixed*' '*Embedded*Mixed*' '*Values*Mixed*'
dotnet run -c Release -- --specialization --filter '*Archetypes*32*Mode*'
```

## 控制变量与 JIT 汇编

**在这个场景里，优先让 Many 继续使用 class。** 泛型单值特化能消除接口调用，默认动态 PGO 已经优化了原 class 路径的一部分。Hybrid 在不同进程中的排名会变，不宜据此批量改写现有业务。

[对照组](../benchmarks/Arch.Behaviors.DamageBenchmarks/BehaviorPass.cs)使用同一份 Mixed 数据，固定 4,096 个实体、32 个 Archetype，每池 8 个 Graph。每个根实现都通过 `ForEach<IDamageable>` 调用。单值指计算器和护盾，Many 指修正器和监听器。直接实现的[根方法由同一代码生成](../benchmarks/Arch.Behaviors.DamageBenchmarks/generate-roots.py)，四根组按 Boss 和 Shield 是否存在拆分成 9、7、7、9 个 Archetype，每个 Archetype 恰有一个适用根。每个测例先校验 8 帧，再预热 2 秒。

.NET 10.0.16 x64，Ryzen 9 7900X，Linux 逻辑 CPU 6。两列均使用 BenchmarkDotNet 0.15.8，每组启动 2 个独立进程，每进程预热 3 轮、正式 7 轮，目标每轮 120 ms。计时子进程同步输出 JIT 汇编。单位为 μs/帧，越低越好。关闭 PGO 的列仅用于归因。

| 组 | 相对哪一组改变了什么 | 默认 PGO | 关闭 PGO |
|---|---|---:|---:|
| Classes | 单个 class 根，全部依赖为 class | 43.73 | 62.57 |
| ManyOnly | Classes 只把 Many 元素改成装箱 struct | 47.80 | 70.56 |
| SinglesOnly | Classes 只把单值改成装箱 struct | 45.22 | 68.09 |
| Boxed | SinglesOnly 再把 Many 改成装箱 struct | 48.46 | 75.11 |
| RootOnly | Classes 只把根改成装箱 struct | 45.83 | 68.76 |
| SplitRoots | Classes 拆成四个相同方法体的 class 根 | 45.32 | 61.11 |
| SplitSingles | SplitRoots 只把单值改成装箱 struct | 46.87 | 65.31 |
| Hybrid | SplitSingles 将单值内嵌到四种闭合 class 根，保留 class Many | 45.22 | 55.06 |
| DirectEmbedded | Hybrid 只把 Many 改成装箱 struct | 46.94 | 59.27 |
| DirectValues | DirectEmbedded 只把根改成 struct | 48.59 | 63.35 |
| EarlyHealth | DirectEmbedded 提前取得 Health 的 ref | 48.19 | 59.94 |
| Embedded | EarlyHealth 改用原有静态辅助方法 | 47.51 | 63.76 |
| Values | Embedded 只把根改成 struct | 48.36 | 68.04 |

### 汇编能验证什么

- **Many**。每实体平均调用 3 次。三对仅替换 Many 的对照在默认 PGO 下分别增加 4.07、3.24 和 1.72 μs。首次启动的护甲快路径中，class 用 `add rdi, 16`，装箱值用两条 `add rdi, 8`，随后直接读组件并做减法。两者均有类型检查，未命中时走 `call [r11]IModifier:Modify`。关闭 PGO 后，Classes 和 ManyOnly 的根方法均为 253 字节，归一化地址后指令相同，差异仍存在。证据支持装箱提供者的调用路径有额外开销，未直接测得运行时 unboxing stub 的独立耗时。每帧只分配 32–33 B。
- **单值特化**。从 SplitSingles 到 Hybrid，保持根数量、Many 和提供者实现不变。四份闭合方法中都没有 `ICalculator.Calculate` 接口调用。有盾的两份也没有 `IShield.Absorb` 调用。无盾版本用接口类型闭合，保留判空后的接口分支，实际字段为 null。默认 PGO 下收益 1.65 μs，关闭后为 10.25 μs。原 class 也能根据类型反馈内联部分业务。
- **根多态**。Classes 的 `ForEach` 有直调 `DamageBehavior` 的快路径。Hybrid 第一次启动优先直调 Boss 加护盾，第二次优先直调普通计算器加护盾，其他类型走接口分派。SplitRoots 有相同的分派现象。拆成四根也会改变下游各调用点的类型分布和代码体积，不能从整帧差值直接求出根接口成本。两次 Hybrid 的四份根方法合计 1,929 和 1,905 字节，Classes 仅 589 和 583 字节。这是已编译的根方法体大小，不代表指令缓存损失。
- **方法边界**。默认 PGO 下，Embedded、Values 两轮的最终 Tier1 根方法与 `ForEach` 均无到 `ValueDamage.Run` 的调用。关闭 PGO 后，每组四份根方法均保留 `call` 或 `tail.jmp`。原先怀疑的固定逐实体辅助调用成本在默认配置下没有得到支持。
- **换块**。Hybrid 带盾版本的 `BindComponents` 确实多出两个缓存委托调用。独立 Bind 测试每次借还并绑定全部块，Classes 8.856、Boxed 8.970、Hybrid 8.981、DirectEmbedded 9.132、Values 9.294 μs，均为 0 B。该测试走公开 Borrow，不能直接从 ForEach 耗时里相减。换块差距不足以解释数微秒的整帧差距。

### 复核与限制

[汇编摘录](../benchmarks/results/dispatch-20261225/tier1.asm) · [逐进程 PGO](../benchmarks/results/dispatch-20261225/pgo.csv) · [逐进程关闭 PGO](../benchmarks/results/dispatch-20261225/no-pgo.csv) · [均值、误差和预实验](../benchmarks/results/dispatch-20261225/summary.csv) · [复现命令](../benchmarks/README.md#dispatch-and-jit-controls)

表中误差与均值以 BDN 汇总为准。逐进程表的 MeanUs 使用该进程的 WorkloadResult，RootBytes 合计各闭合根方法的 Tier1 字节数，HelperCalls 仅统计根方法及 ForEach 中静态出现的调用点。未启用高优先级。两轮未采集汇编的预实验中，Classes 分别为 45.09 和 51.07 μs，ManyOnly 为 48.32 和 48.82 μs，单组排名发生反转。Hybrid 对 DirectEmbedded 的优势在两轮预实验中均出现。只做两次进程启动，无法推断跨机器或更深调用链的收益。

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

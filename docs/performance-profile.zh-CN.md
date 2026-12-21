# Arch.Behaviors 性能实测与优化依据（2026-10-23）

> 后续已落地 [Many 视图与 ForEach 优化](priority-optimizations.zh-CN.md)，含匹配源码的 ABBA 和完整 warm 复测。本文保留优化前的诊断证据与指纹。

已完成预填池的稳态吞吐、CPU 采样、硬件计数器、JIT 反汇编、分配/GC、冷构造/修复，以及普通组件不匹配场景的诊断。最明确的可行改进是热点 Many 字段的表示方式；另一个独立方向是减少稀疏场景每个 archetype 的固定工作。依赖解析发生在构图阶段，不能用它解释满池循环中的主要差距。

本轮增加诊断工具和证据，运行库及生成器保持本轮分析开始时的实现。Many 数组实验在临时源码副本中完成，没有应用到主工作区。之前删除热路径检查的改动仍在工作区。

## 证据与测量条件

完整小体积证据保存在 [profiling-20261023](../benchmarks/results/profiling-20261023/manifest.json)，包含原始 JSONL、perf stat/report、EventPipe 摘要与折叠调用栈、最终 Tier1 机器码及验证日志；[summary.json](../benchmarks/results/profiling-20261023/summary.json) 汇总数据。约 193 MB 的原始 trace、perf/JIT 文件仍在 `/tmp/arch-behaviors-profiling-20261023`，清单记录路径、大小和 SHA-256；临时目录不保证长期保留，结论所需文本证据已归档。

- AMD Ryzen 9 7900X，Linux 7.2.11-zen / EndeavourOS；SDK 10.0.113、运行时 .NET 10.0.13，Release、默认分层编译、workstation GC。
- 测量进程固定到逻辑 CPU 4，同核 SMT 线程为 16；未关闭 turbo、SMT 或系统后台任务。亲和性使 `Environment.ProcessorCount == 1`，不能把本轮值直接拼到此前未绑核的表中。
- 稳态主场景：32 archetype × 128 实体，实际 32 chunk，共 4096 实体；每池预填 8 个 Graph。稀疏场景：512 archetype × 1 实体，实际 512 chunk。
- 独立进程预热 4 秒、计时至少 4 秒；两轮关键吞吐复测。计时内以 256 次操作为一组检查时钟。完整 warm 矩阵另保留每场景至少 2 秒预热、5 × 4096 次遍历的原始样本。
- `perf stat` 以握手门控覆盖计时循环，所有计数器运行比例 100%，没有复用缩放。`perf record` 使用用户态 `cycles:u`、999 Hz、JIT 符号；三份有效原生报告均为 0 lost samples。没有修改系统 perf 权限配置。
- EventPipe 用自定义 measurement-start/end 事件截取计时窗口；CPU 样本只聚合该窗口的业务主线程，分配按窗口汇总。有效托管报告均有完整阶段标记、0 个无栈样本。
- 每次稳态测量结束核对组件增量、处理/跳过实体数、工厂/provider 调用、扩池、Graph/闲置数量和活动 Lease。所有稳态计时的工厂/provider/扩池增量为 0，活动 Lease 最终为 0。

源指纹（HEAD 为 `d5b4103`，包含未提交工作区改动）：

```
runtime   BA04BC6A101305452388BB2D4EBD2775D6F7CEBBBF2E943C8D735A6BA5658F56
generator 67D8E119277CB7D48AAB9B920272E6A4E80B00BB547A207AE07DFF2E93186417
harness   57F0AD8DC6097313DED1747138DC91787EF4027E94B182355E6C6D0F75966B65
arrays    23D6EAD735CE31EA51F71BA9F177E507CE8D5F8AAD076D0E11DBBEB73E677E78
```

数组消融只改变 harness 的两个私有字段及 Count→Length，runtime/generator 指纹相同。[实际差异](../benchmarks/results/profiling-20261023/many-array-variant.diff) 可直接审阅。

Arch 对照遵守公开 API 约束：使用 `World.InlineQuery` 或复用委托的 `World.Query`，不手写 archetype/chunk 循环。复合回调逐实体读取相同 Options、Service、Leaf、Optional 和两份 provider 引用数组的长度，并更新相同 Value/Auxiliary；没有预先计算成常量 7。依赖引用在计时外从活动 Lease 获取。三个不同输入组合、0/1/2 个 effect 和逐实体断言验证业务等价，详见 [对照修正](equivalent-arch-benchmark.zh-CN.md)。允许正常 JIT 内联、常量传播和循环优化。

## 吞吐：必须保留调用历史

以下为无 profiler 的整段平均值，每次操作是一遍完整场景；单位 µs。两轮是独立进程，不是置信区间。

| 场景 | 第一轮 | 第二轮 | 稳态线程分配 |
|---|---:|---:|---:|
| Behavior 简单，4096 实体 | 5.751 | 5.743 | 32 B/遍历 |
| Behavior 复合，单独预热 | 14.392 | 14.467 | 32 B/遍历 |
| Behavior 复合，先运行简单业务 | 18.091 | 17.879 | 32 B/遍历 |
| Arch Inline 简单 | 2.202 | — | 0 |
| Arch Inline 复合，独立进程 | 11.885 | 11.620 | 0 |
| Arch Query 复合，独立进程 | 11.906 | — | 0 |
| Behavior 稀疏，512 实体 | 46.598 | 46.271 | 32 B/遍历 |
| Behavior 简单，16 个绑定行为 | 10.974 | — | 32 B/遍历 |
| Behavior 空回调，4096 实体 | 3.633 | — | 32 B/遍历 |

独立进程中简单 Behavior 约为 Arch Inline 的 2.61 倍；复合约 1.21–1.25 倍，先运行简单业务后约 1.51 倍。它们不是框架的统一倍率。单实体 `Borrow<IProbe>(Entity) + GetBehavior + Touch + Dispose` 另测为 47.16 ns，包含 Entity 定位及业务写入，不能称作纯队列出入耗时。

空回调不是可相减的“纯框架成本”：它改变了内联和循环形状。16 个绑定行为约 10.97 µs 对比单绑定约 5.75 µs，说明按 chunk 对所有健康行为重绑组件的成本可观；不据此推导每次虚调用的独立纳秒数。

完整原始 warm 矩阵的无采样复测还显示：P=8 简单 Behavior 5.733 µs；复合 27.648 µs，公开 Arch 复合 Inline 8.149 µs、Query 9.622 µs。同一矩阵的简单 Inline 样本为 8.23–13.23 µs，而 Query 中位数为 2.129 µs；简单 P=128 Behavior 为 10.903 µs。这些明显依赖调用上下文或尚未稳定的样本全部保留，不用慢的简单 Inline 当作最优 Arch 对照，也不把 P=128 的变化直接归因于池扫描。健康池的快路径只检查队首，不随 P 线性扫描。

因此 benchmark 仍有测量策略改进空间：固定预热秒数不等于所有调用点已收敛。需要同时报告独立进程、混合调用历史、逐样本范围，不能只挑一个中位数。下面的机器码解释了复合业务的重要一部分变化；未定位的简单 Inline 波动没有被强行归因。

## JIT：源码调用层数不等于实际调用次数

[简单 ForEach Tier1](../benchmarks/results/profiling-20261023/jit-simple/foreach-tier1.asm) 的匹配快路径已将 Action 回调、`ProbeBehavior.Touch`、`ComponentRef.Value` 和 `MoveToIndex` 内联。逐实体仍需：

```
把 j 写入共享 Binding.EntityIndex
读取组件数组及 Binding.EntityIndex
执行 CLR 数组边界比较
修改组件、更新 processed / 循环计数
```

委托目标与行为具体类型也有守卫及回退路径；有些守卫被提升至循环外。不能再把简单稳态差距表述为“每个实体必然支付若干委托、接口、getter 调用”。手写检查已移除，CLR 数组边界检查仍存在；本轮没有改成 Unsafe 数组访问。

复合单独预热时，[ForEach Tier1](../benchmarks/results/profiling-20261023/jit-composite/foreach-tier1.asm) 还内联了 Touch，并对 Leaf.Step 和集合 Count 做守卫去虚化。先运行简单业务时，[同一泛型 ForEach 的 Tier1](../benchmarks/results/profiling-20261023/jit-composite-after-simple/foreach-tier1.asm) 仍偏向 ProbeBehavior，CompositeBehavior 命中回退，保留业务接口调用。这是同源码 14.4→18.0 µs 的已证实解释之一。

完整 warm 矩阵进一步出现集合守卫不匹配：

- [同进程类型与委托映射](../benchmarks/results/profiling-20261023/jit-warm-type-map/result.jsonl.delegates.json) 表明 ForEach 期待的 Action 正是 WarmLoop 的回调，不是 VerifyArchWork 的回调；行为类型快路径仍为 ProbeBehavior。
- [CompositeBehavior.Touch Tier1](../benchmarks/results/profiling-20261023/jit-warm-type-map/touch-tier1.asm) 内联了 ReadOnlyCollection.Count，但其内部 IList 类型守卫期待 **BehaviorAssemblyIssue[]**，实际 Many 存储为 **IEffect[]**。
- 该进程守卫常量 `0x7F0DCF805E90` 在类型映射中对应 BehaviorAssemblyIssue[]。两处 `jne` 均会跳到 ICollection.Count 接口调用回退。

这说明泛型共享代码的 profile/调用上下文会影响去虚化效果；具体哪一次其他集合调用首先贡献这个 profile 尚未单独隔离。不能宣称这是错误结果、CLR 缺陷，或 DI 重新解析。反汇编标题为 **Synthesized PGO**，包含带 PGO 数据的 inlinee；不能把整个方法误称为纯 Dynamic PGO。

还做了反证：在同一 benchmark assembly 中先运行完整正确性验证和准备路径、再单独测复合，得到 14.404 µs。故“仅正确性验证就必然造成全部退化”的假设被否定。

## CPU 与硬件计数器

原生采样是 exclusive 占比；内联业务会计入 ForEach，不等价于可独立删除的框架耗时。

| 方法/符号 | 复合单独预热 | 复合先运行简单业务 | 稀疏简单 |
|---|---:|---:|---:|
| ForEach（含内联业务） | 90.87% | 19.94% | 21.41% |
| CompositeBehavior.Touch | 已内联 | 64.15% | — |
| VSD_DispatchStub | 未进主要项 | 7.28% | — |
| TryBorrow | 2.50% | 2.80% | 41.65% |
| GetResolutionPlan | 1.97% | 2.05% | 12.33% |
| ValidateArchetype | 1.28% | 1.02% | 14.58% |
| GetPool | 1.15% | 0.95% | 3.67% |

原始报告：[复合](../benchmarks/results/profiling-20261023/record-composite-valid/perf-report.txt)、[混合历史](../benchmarks/results/profiling-20261023/record-composite-after-simple-final/perf-report.txt)、[稀疏](../benchmarks/results/profiling-20261023/record-sparse-final/perf-report.txt)。稀疏四项固定工作合计 72.23%，密集场景应优先看实体循环。

| 场景 | ns/操作 | cycles/操作 | instructions/操作 | IPC | 分支 miss |
|---|---:|---:|---:|---:|---:|
| 简单 | 5,761.7 | 29,906 | 94,188 | 3.15 | 0.0462% |
| 复合单独 | 14,464.3 | 74,386 | 305,504 | 4.11 | 0.0133% |
| 复合混合历史 | 18,104.4 | 93,044 | 396,104 | 4.26 | 0.0346% |
| Arch 复合 | 11,619.0 | 60,345 | 219,353 | 3.63 | 0.0280% |
| 稀疏 | 46,525.1 | 246,411 | 383,653 | 1.56 | 0.0219% |
| 单实体借用和业务 | 47.42 | 246.5 | 828.5 | 3.36 | 0.0094% |

分支 miss 比例很低，因此主差距没有证据支持“主要来自大量错误预测”。混合复合约多 9.1 万 retired instructions/遍历，和调用/寻址路径增加一致。计数器不能独立证明某一条指令的因果耗时。

通用 cache-misses/cache-references 比例：简单 0.26%、复合单独 1.19%、Arch 复合 0.32%、稀疏 38.74%。事件的具体 AMD cache 层级未校准，故不能把它们标为 L1/L3 miss 或直接据此计算内存延迟。稀疏 IPC 较低、cache 事件比例较高，支持优先压缩多 archetype 的元数据访问；尚未证明某个数据布局改动的收益。

托管采样在稀疏场景把 76.14% 样本归到 ForEach，而原生采样为 21.41%；二者显著不同，可能涉及采样机制和可观测位置偏差。本报告用原生结果判断 CPU 占比，不混算两套百分比。EventPipe 用于分配类型、阶段定位及辅助交叉验证。Cold trace 中 PollGC 或异常分派的样本比例也不解释为真实 GC 暂停比例。

## 分配、GC 与正常跳过

全匹配稳态每次遍历精确分配 32 B；EventPipe 分配样本只观察到 BehaviorIterationReport。Profile 计量自身另有约 432 B 的固定开销，Arch/borrow 的极小 B/op 是这笔常数被摊薄，不是每次操作都分配。

无采样复合运行 4 秒的 GC 暂停约 1.824 ms（0.046%），简单约 3.488 ms（0.087%）；有的复测没有触发 GC。工厂与 provider 均未调用。故 GC 和 DI 构造不能解释密集满池场景的主要吞吐差距。采样 AllocationTick 是类型归属估计，不是精确逐类型字节计量；暂停以 `GC.GetTotalPauseDuration()` 和 CollectionCount 为准。

[普通跳过探针](../benchmarks/Arch.Behaviors.ProfilingHost/SkipProbe.cs) 用 Tag0 条件使一半 archetype 缺少目标行为，全程没有工厂或服务故障。每池预填 8 个 Graph，公开 InlineQuery 按相同条件更新实体，验证匹配结果、未匹配实体不变、Missing 原因、无扩池和无活跃 Lease。

| 场景 | 实际处理实体 | 跳过项 | Behavior 分配 | Arch 分配 |
|---|---:|---:|---:|---:|
| 32 archetype ×128 | 2048 | 16 | 1,048 B/遍历 | 0 |
| 512 archetype ×1 | 256 | 256 | 14,584 B/遍历 | 0 |

来源是每项 BehaviorIterationSkip、List 扩容、ToArray 快照及只读包装。该探针的耗时未充分收敛：32 archetype 的五次约 32.10–32.38 µs；512 archetype 首样本 77.67 µs、后四次 26.29–27.33 µs。保留 [全部样本](../benchmarks/results/profiling-20261023/skip-probe.jsonl)，这里只采用稳定的精确分配证据，不据此宣称跳过一定造成某个固定倍率。报告负载是正常业务覆盖范围，不能把无关 archetype 一律当作调用错误。

## 冷构造与修复

计量范围包括 World/Runtime 构造、配置冻结、场景建立、准备 Graph 和最终 Dispose，经过预热后反复执行。这里的“冷”指每次新建对象生命周期，不是进程第一次 JIT。

| 生命周期场景 | µs/操作 | 线程分配/操作 | 4 秒 GC 暂停 |
|---|---:|---:|---:|
| 复合，预填 0 Graph | 20.44 | 98,443 B | 见原始记录 |
| 复合，预填 1 Graph | 20.22 | 103,968 B | 见原始记录 |
| 复合，预填 8 Graph | 59.19 | 138,140 B | 58.00 ms |
| 先准备 8 个降级 Graph，再全部修复 | 118.39 | 186,735 B | 44.70 ms |

0/1 Graph 的时间接近，说明固定开销、优化上下文和噪声足以覆盖单 Graph 增量，不能按 59.19/8 给出“每 Graph 创建耗时”。0→8 的分配差约 39.7 KB，才是此生命周期中额外 8 个 Graph 带来的总体增量（包括相关池/报告等）。

冷构造分配采样主要出现 Arch 的 EntityData[]、Entity[]、组件数组，以及配置冻结迭代器、Graph 和集合缓存；修复场景另包含人为工厂异常、异常包装和候选 Graph/清理。Trace 中冷修复从无采样约 118 µs 变成约 257 µs，观察者效应很大；本表只使用无采样数据，trace 只定位活动类型/栈。未把异常采样 CPU 比例当作常规健康循环的成本。

外部 IServiceProvider 的真实实现、I/O 和用户业务没有覆盖；当前 provider 只返回内存对象。异步调度、并发吞吐、结构编辑期间访问和所有硬件/运行时的表现也不在本次数据的外推范围内。已有 mixed-health/异步/内存保留 benchmark 仍可单独运行；本轮 profiler 不冒充覆盖所有组合。

## 单变量消融：Many 使用数组

临时副本仅将 `_many` / `_all` 从 IReadOnlyList<IEffect> 改成 IEffect[]，对应 Count→Length。使用项目已有的 T[] 注入协议，每个字段取得独立快照；业务读取的 provider 和组件相同。三个变化输入的等价性验证、所有满池生命周期断言均通过。

| 调用形状 | 当前实现 | 数组字段 | 改善 |
|---|---:|---:|---:|
| 独立复合，第一轮 | 14.392 µs | 12.258 µs | 14.8% |
| 独立复合，第二轮 | 14.467 µs | 12.406 µs | 14.3% |
| 先简单后复合，第一轮 | 18.091 µs | 16.044 µs | 11.3% |
| 先简单后复合，第二轮 | 17.879 µs | 15.335 µs | 14.2% |
| 原始 warm 矩阵 P=8，无 profiler | 27.648 µs | 15.729–15.997 µs（两进程） | 42.1–43.1% |

原始矩阵的两次数组进程控制组：Arch 复合 Inline 8.168/8.189 µs，Query 9.617/9.619 µs；当前实现控制分别 8.149/9.622 µs，处于相近水平。简单 Behavior P=8 仍约 5.72–5.80 µs。

数组方案同时减少集合包装访问、接口调用和对 Count 去虚化 profile 的依赖。实验证实这组表示变化有收益，不能把全部收益只算给某一条守卫。在当前 64 位、两个 provider 的场景，新增两个非空快照数组约 80 B/Graph；默认 32×8 个 Graph 约多 20 KB 的构图分配，稳态仍为 32 B/遍历。结果依赖具体依赖数量、JIT 和业务；不是运行库整体必然加速 42%。

## 优化计划

| 优先级 | 具体工作 | 依据与预期 | 约束与验收 |
|---|---|---|---|
| 1 | 热点私有 Many 字段优先用已有 T[] 注入，业务用 Length | 已验证约 11–15% 的隔离收益，完整矩阵约 42% | 保持每字段独立快照、顺序和失败语义；计量额外构图/保留内存 |
| 1 | benchmark 将独立场景与混合历史分别运行，保留原始样本和 JIT 层级 | 同源码 14/18/28 µs；简单 Inline 存在明显未收敛 | 业务等价、公开优化 Arch API 和无构图断言始终保留；不以慢对照抬高成绩 |
| 2 | ForEach 内对已验证的 World archetype 快照走内部路径，合并 plan/pool 查询 | 稀疏约 72% CPU 在借用/计划/校验/池查询 | 保留公开入口的 World 归属语义、嵌套借用、Busy/Unavailable 区分；做稀疏及密集 ABBA |
| 2 | 对 Missing/排除条件维护可失效的目标 archetype 集合，或减少重复计划查找 | 稀疏和无关 archetype 都不能充分分摊固定工作 | World archetype 新增必须可见；回调结构变化的现有保证不能意外改变；跳过报告语义需明确 |
| 2 | 提供显式低分配遍历/报告选项，按需构建详细跳过项 | 全匹配 32 B，普通跳过可达 14.6 KB | 既有 ForEach 返回详细报告的行为保持可用；避免隐藏异常或复用会被调用方持有的可变报告 |
| 3 | 探索更易内联的具体行为/struct 回调入口，或对同形绑定批量执行 | 消除接口回退、共享索引反复加载及重绑成本 | 单态/多态都测；保持业务依赖访问和 ECS 持久状态语义；先原型再决定 API |
| 3 | 按 archetype/Graph 复用不可变构图数据、减少集合和配置中间分配 | 冷路径中有冻结/集合缓存分配 | 按 Graph 的健康状态不同；数组快照不能变成共享可写存储；与稳态优化分开验收 |

暂不建议把优化重点放在继续删构造阶段检查、宣称 GC 是密集瓶颈，或默认增大预填池。池大不会减少每 archetype 的借还，且增加对象驻留；P=128 的实测没有显示统一收益。共享索引的 CLR 边界检查也不直接转成 Unsafe 改动，先验证能否通过循环/API 结构让 JIT 优化。

## 复现

从仓库根目录运行，每个采样进程串行执行；CPU 4 应替换为目标机器实际可用的逻辑 CPU。

```sh
dotnet build benchmarks/Arch.Behaviors.Benchmarks/Arch.Behaviors.Benchmarks.csproj -c Release
dotnet build benchmarks/Arch.Behaviors.ProfilingHost/Arch.Behaviors.ProfilingHost.csproj -c Release
dotnet build benchmarks/Arch.Behaviors.TraceAnalysis/Arch.Behaviors.TraceAnalysis.csproj -c Release

dotnet tool install dotnet-trace --version 10.0.750501 --tool-path /tmp/arch-behaviors-profiling-tools
python3 benchmarks/profile.py --case composite --mode timing --duration-ms 4000 --output /tmp/repro-timing
python3 benchmarks/profile.py --case composite-after-simple --mode stat --output /tmp/repro-stat
python3 benchmarks/profile.py --case sparse --mode record --output /tmp/repro-record
python3 benchmarks/profile.py --case composite --mode trace --output /tmp/repro-trace
python3 benchmarks/profile.py --case composite --mode jit --output /tmp/repro-jit

dotnet benchmarks/Arch.Behaviors.TraceAnalysis/bin/Release/net10.0/Arch.Behaviors.TraceAnalysis.dll /tmp/repro-trace/trace.nettrace /tmp/repro-trace/summary.json
python3 benchmarks/ablate-many.py --output /tmp/repro-arrays

taskset -c 4 dotnet benchmarks/Arch.Behaviors.ProfilingHost/bin/Release/net10.0/Arch.Behaviors.ProfilingHost.dll --probe-skips --output /tmp/repro-skips.jsonl
taskset -c 4 dotnet benchmarks/Arch.Behaviors.Benchmarks/bin/Release/net10.0/Arch.Behaviors.Benchmarks.dll --suite warm --output /tmp/repro-warm.jsonl
```

`profile.py --seed-validation` 先通过原 benchmark assembly 跑正确性/准备路径，再执行指定 profile。复原完整 warm 矩阵的类型守卫可用：

```sh
DOTNET_JitDisasm='*ForEach* *Touch* *InlineQuery* *Update* *b__*' DOTNET_JitStdOutFile=/tmp/repro-warm.asm taskset -c 4 dotnet benchmarks/Arch.Behaviors.ProfilingHost/bin/Release/net10.0/Arch.Behaviors.ProfilingHost.dll --no-seed --inspect --suite warm --output /tmp/repro-warm-inspect.jsonl
```

Host 的反射和私有 Delegate 指针读取只在诊断工具、计时结束后使用；产品注入不使用反射成员赋值。地址因进程而变，按该次输出的 MethodTable/Delegate 映射比对，不能硬编码上面的十六进制地址。TraceAnalysis 使用 TraceEvent 3.1.23。

工具依据：[dotnet-trace 官方文档](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-trace)、[PerfMap/JITDump 配置](https://learn.microsoft.com/en-us/dotnet/core/runtime-config/debugging-profiling)、[JIT 反汇编说明](https://github.com/dotnet/runtime/blob/main/docs/design/coreclr/jit/viewing-jit-dumps.md)。本轮使用普通 EventPipe collect 与用户态 perf；没有使用需要 root 的 collect-linux。

最终验证记录见 [verification/results.json](../benchmarks/results/profiling-20261023/verification/results.json)：Release 多目标构建成功，199 项测试通过，全部示例及四个独立 net8/net10 包消费者通过；TraceAnalysis/ProfilingHost 构建和 Python 编译检查成功。纳秒结果没有写成单元测试断言。

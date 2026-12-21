# 高优先级优化落地（2026-10-23）

本轮完成 Many 只读视图和 ForEach 内部路径两项优化，并补充独立进程 ABBA 对照。按用户决定，本轮到此收尾；回调/Binding API、可选报告和更大范围缓存留待真实业务出现需求时再评估。

## 实际改动

1. **Many 视图直接访问数组。** 新增内部 sealed `BehaviorCollection<T>`，继承 ReadOnlyCollection<T> 并重新实现 IReadOnlyList 的 Count/索引器，直接读取私有数组。保留现有注入字段类型、缓存、顺序、协变、枚举、IList/非泛型 IList 的只读行为及各数组字段独立快照。索引器的越界由 CLR 数组访问抛异常。该类型每个视图多持有一个数组引用；没有把用户字段批量改成数组，也没有修改生成器或 descriptor schema。
2. **ForEach 复用自身快照和能力检查结果。** contract ID 在遍历外获取一次；来自当前 World 的 archetype 快照直接进入内部计划/能力借用路径，省去每 archetype 的重复 World 签名查找和公开入口校验。成功借用已证明目标 Ready，内部直接读对应 slot。计划和 pool 字典仍各自查询，没有宣称已消除所有元数据访问。公开 archetype/Entity 入口继续校验归属和有效性；嵌套借用、队列顺序、Busy/Unavailable/Missing、局部失败与异常归还路径保持有效。未扩展活跃绑定期间结构编辑的安全保证。
3. **隔离性能对照。** 新增 `benchmarks/compare-priority.py`，每个场景使用新进程，按 baseline/candidate/candidate/baseline 执行，保存命令、源指纹、分配和原始结果。分别覆盖独立与混合业务历史，并保留公开优化的 Arch 控制。

源码：[只读集合](../Arch.Behaviors/BehaviorCollection.cs)、[集合工厂](../Arch.Behaviors/BehaviorContract.cs)、[Graph](../Arch.Behaviors/BehaviorGraph.cs)、[ForEach](../Arch.Behaviors/BehaviorRuntime.cs)、[能力借用](../Arch.Behaviors/BehaviorRuntime.Capabilities.cs)。本轮精确差异见 [runtime-change.patch](../benchmarks/results/priority-20261023/runtime-change.patch)，其中不包含之前已经完成的 guard 精简。

## 对照结果

环境与前一轮一致：Ryzen 9 7900X、CPU 4、.NET 10.0.13/SDK 10.0.113、Release、默认分层编译、workstation GC。每个 profile 进程先预热 4 秒，再测至少 4 秒；混合场景先额外运行简单业务。32 archetype ×128 实体、P=8 为密集场景，512 archetype ×1 实体为稀疏场景。

ABBA 中两次独立进程的范围，单位 µs；改善按两次平均值计算，不是置信区间。

| 场景 | 优化前 | 优化后 | 改善 |
|---|---:|---:|---:|
| 简单遍历 | 5.875–5.894 | 5.495–5.539 | 6.24% |
| 独立复合 | 14.554–14.555 | 12.991–13.073 | 10.46% |
| 先简单后复合 | 18.017–18.261 | 16.565–16.946 | 7.63% |
| 稀疏遍历 | 45.031–45.242 | 40.840–41.730 | 8.53% |
| 16 个绑定行为 | 10.647–11.457 | 10.663–10.957 | 2.19%，未确认稳定收益 |
| Arch Inline 简单 | 2.172–2.173 | 2.179–2.190 | -0.57% |
| Arch Inline 复合 | 11.637–11.662 | 11.636–11.653 | 0.04% |
| 冷构造完整生命周期 | 42.505–52.808 | 42.078–61.604 | 波动较大，未确认收益或稳定回归 |

Arch 控制逐实体读取相同依赖输入、执行相同组件更新，使用公开 InlineQuery，没有手写 archetype/chunk 循环或预先折叠为常量。所有热循环仍为约 32 B/遍历；没有工厂/provider 调用或扩池，Graph 数/可用数不变，最终活动 Lease 为 0。完整 ABBA 数据与计算表见 [comparison.md](../benchmarks/results/priority-20261023/abba/comparison.md)。

另外复测原始完整 warm 矩阵（每项至少 2 秒预热、5×4096 次遍历），复合业务中位数为：

| 每池预填 Graph | 优化前 µs | 优化后 µs | 改善 |
|---|---:|---:|---:|
| 1 | 26.743 | 17.172 | 35.8% |
| 8 | 27.021 | 17.066 | 36.8% |
| 128 | 27.730 | 17.996 | 35.1% |

P=8 的公开 Arch 复合 Inline 为 8.206→8.185 µs，Query 为 9.703→9.645 µs。简单 Query 为 2.129→2.132 µs；同矩阵的简单 Inline 仍有明显未收敛样本，不用它充当最优对照。候选 P=8 复合首样本 26.727 µs，随后四次约 17.04–17.07 µs，原始样本全部保留。

同样的源码在不同调用历史下收益不同。上轮约 42% 来自把 benchmark 私有字段改成数组的隔离实验；本轮约 37% 来自保持 IReadOnlyList 字段的运行库改动，不能混为同一实验。

## 机器码及消融

[最终 Composite.Touch Tier1](../benchmarks/results/priority-20261023/touch-tier1.asm) 已将两个 Count 的匹配快路径变成“读取 `_items`，读取数组 Length”。外层类型守卫及其 IReadOnlyCollection 回退仍存在；原先每次命中错误数组类型、继而调用 ICollection.Count 的内层回退消失。Touch 代码体积由前轮 386 B 变为 296 B，这只是该方法的代码大小，不能当作整个运行库体积或性能比例。

[ForEach Tier1](../benchmarks/results/priority-20261023/foreach-tier1.asm) 调用 GetResolutionPlanCore 和内部能力借用，没有逐 archetype 调用 ValidateArchetype。此次 Touch 的反汇编标题为 Dynamic PGO；与前轮 Synthesized PGO 输出分别保留，不笼统假定所有方法有相同优化状态。

在两个独立副本中分别只保留一项改动，各验证相同业务和生命周期后测一次：

| 副本 | 混合复合 µs | 稀疏 µs | 冷生命周期 µs |
|---|---:|---:|---:|
| 只改集合 | 17.086 | 47.050 | 43.337 |
| 只改 ForEach | 17.462 | 40.062 | 43.679 |

结果支持“集合改动改善复合访问、内部路径改善稀疏固定成本”的方向。单次消融不构成稳定收益比例，两个改动也不能按耗时差简单相加。

冷生命周期线程分配：ABBA 基线约 137.96–138.04 KB/操作，候选约 138.96–139.06 KB/操作，增加约 1 KB；此操作包含 World/Runtime 创建、8 个复合 Graph 的准备与 Dispose。仅集合副本约 139.05 KB，仅 ForEach 副本约 137.96 KB。视图额外引用是内存代价之一；没有把全部差额硬算成每 Graph 的精确对象尺寸。冷计时差异未收敛，故不宣称冷路径加速；本轮主要收益是正常满池业务遍历。

## 验证与复现

最终 Release net6/net8/net10 构建、200 项测试、全部示例及四个独立 net8/net10 包消费者通过。新增/强化测试覆盖只读泛型及非泛型修改拒绝、协变/原始 ID 查询、数组字段隔离、回调创建新 archetype 时留待下次快照处理。原有跨 World、Clear/TrimExcess 后旧 archetype 拒绝、嵌套借用、业务异常归还、混合健康与队列顺序测试全部通过。

证据目录：[priority-20261023/manifest.json](../benchmarks/results/priority-20261023/manifest.json)，包含逐文件 SHA-256、ABBA、完整 warm、消融、机器码和 [验证日志](../benchmarks/results/priority-20261023/verification/results.json)。

```
baseline runtime BA04BC6A101305452388BB2D4EBD2775D6F7CEBBBF2E943C8D735A6BA5658F56
candidate runtime 2AB33DD36CD9FAAC388C70AAE3893F635FACBBA6161F69E1AE6E8B36DB55802A
generator         67D8E119277CB7D48AAB9B920272E6A4E80B00BB547A207AE07DFF2E93186417
harness           57F0AD8DC6097313DED1747138DC91787EF4027E94B182355E6C6D0F75966B65
```

基线是保存本轮开始时未提交源码的独立副本，不是直接使用 HEAD，路径 `/tmp/arch-priority-20261023/baseline`。临时目录失效后，可在当前源码的临时副本反向应用归档 runtime-change.patch 恢复相同基线；不要在当前工作区执行反向应用。harness/generator 必须一致。

```sh
python3 benchmarks/compare-priority.py --baseline /tmp/arch-priority-20261023/baseline --output /tmp/priority-repeat
```

`--output` 须为新目录，CPU 亲和性可用 `--cpu` 修改。没有引入计时单元测试断言。本轮改动及文档均保留在本地工作区，未提交或发布。

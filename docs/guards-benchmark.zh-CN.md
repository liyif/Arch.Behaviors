# 热路径检查精简的性能结果（2026-10-23）

> 对照修正：旧复合 Arch 控制预先将业务计算折为增量 7，不能用于衡量完整等价业务的框架开销。旧 Arch 行仅保留为历史组件写入下限；当前主对照采用逐实体读取相同输入的公开 InlineQuery，见 [修正后的对照](equivalent-arch-benchmark.zh-CN.md)。

基线 `d5b4103`，候选为本次检查精简后的工作区。CPU AMD Ryzen 9 7900X；Release、.NET 10。默认分层 JIT 和关闭分层 JIT 各顺序运行一次完整 suite，每组覆盖 75 个计时场景及内存观察；业务写入、factory/provider 调用和生命周期断言均通过。原始 JSONL 包含环境、源码指纹和逐样本数据。

## 业务遍历复测

首轮默认 JIT 的复合 static 回调曾从 40.45 µs 变成 76.13 µs，存在明显异常。关闭分层 JIT 时对应值为 58.42→58.19 µs，未重复该回归；完整 suite 的直接 Arch 控制项也有运行间偏差。因此补充独立进程的加长采样，不将首轮短批次当作稳态结论。

复测使用同一份临时 harness：默认 JIT，每场景至少预热 2000 ms，每样本 4096 次遍历，5 个样本；按基线→候选→候选→基线（ABBA）运行。只改变临时 harness 的预热/采样，正式 benchmark 源码不变。32 个 archetype、4096 个实体、1 个组件绑定 behavior；复合场景额外含两层模板、组件/服务/资源和行为依赖。

下表为每组两个进程的样本中位数再取中位数；不是置信区间。

| 场景 | 修改前 µs/遍历 | 修改后 µs/遍历 | 耗时下降 | 修改前两轮 µs | 修改后两轮 µs |
|---|---:|---:|---:|---|---|
| 简单 static 回调 | 8.036 | 5.540 | 31.1% | 8.072 / 8.001 | 5.525 / 5.556 |
| 简单 复用捕获回调 | 17.444 | 10.114 | 42.0% | 17.689 / 17.199 | 10.154 / 10.073 |
| 简单 旧写入下限 | 2.455 | 2.435 | 0.8% | 2.467 / 2.443 | 2.446 / 2.423 |
| 复合 static 回调 | 20.302 | 17.700 | 12.8% | 20.329 / 20.276 | 17.790 / 17.610 |
| 复合 复用捕获回调 | 23.911 | 21.358 | 10.7% | 23.702 / 24.121 | 21.440 / 21.276 |
| 复合 旧写入下限 | 3.404 | 3.441 | -1.1% | 3.405 / 3.402 | 3.454 / 3.427 |

复测中所有 ForEach 场景仍为 32 B/遍历，直接 Arch 控制为 0 B/遍历。直接控制项两组平均耗时差在约 1% 内，支持此次业务遍历收益并非整机统一变快；本实验没有将收益分别归因到单个 guard。初次异常未在加长采样的两轮候选中复现；分层 JIT 及短预热是可能影响因素，未以 JIT 跟踪证明具体机制。

旧 Behavior 的简单/复合 static 耗时约为 1.35/4.32 ns/实体，包含调度和报告。旧 Arch 省略的业务读取使两者差额不能直接解释为框架开销；新版采用逐实体读取同一业务输入的公开 InlineQuery 主对照。

## 全量观察与范围

首轮默认 JIT：Ready 借用 P=1 为 48.4→45.5 ns，P=1024 为 56.9→52.8 ns；温借用均保持 0 B/op。这些小幅变化只有一组完整 suite，不像加长复测的遍历收益那样经过进程间复查。冷启动和 Repair 有升有降，不宣称全面提速；单实体/archetype 极稀疏遍历也没有一致改善。

默认 suite 的实际预热次数随吞吐变化，因此默认对照核对相同的最短预热策略、计时迭代数、样本数和源码环境，而不要求预热实际次数相等。关闭分层 JIT 的固定采样对照由原 compare.py 生成。

- [默认 JIT 全量表](../benchmarks/results/guards-comparison-default.md)
- [关闭分层 JIT 全量表](../benchmarks/results/guards-comparison-tier0.md)
- 原始全量数据：`benchmarks/results/guards-{baseline,candidate}-{default,tier0}.jsonl`
- 原始 ABBA 数据：`benchmarks/results/guards-recheck-{1-baseline,2-candidate,3-candidate,4-baseline}.jsonl`
- [ABBA 可复现脚本](../benchmarks/results/guards-recheck-protocol.py)：从仓库根目录运行 `python3 benchmarks/results/guards-recheck-protocol.py`；候选取运行时当前工作区，请保留该次源码指纹。

## 正确性与交付验证

- Release 全目标构建通过（runtime net6/net8/net10，generator netstandard2）；仅既有 TestTile.X CS0649 警告。
- 全套 199 项测试通过；原先针对过期 Lease 和主动 InvalidBinding 的测试按新调用约定调整，未继续保证这些旧语义。
- 示例全部场景通过。
- 两个包打包及布局检查通过；runtime-package/standalone-generator × net8/net10 四个独立消费者通过，温借用分配均为 0。记录见 `/tmp/arch-behaviors-guards-packages/verification.json`。

## 后续满池循环的适用范围校验

新增 [显式满池循环](warm-loop-benchmark.zh-CN.md) 已确认没有扩池或 factory/provider 调用。相同 runtime 源码下，简单业务仍有明显收益，复合业务在新 harness 中没有确认稳定改善。上表 12.8% 仅适用于当时的调用形状和采样协议，不能概括为所有复合业务循环的收益；目前没有通过 JIT 跟踪证明差异机制。

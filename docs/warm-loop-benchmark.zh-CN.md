# Graph Buffer 预填满后的循环 benchmark

> 对照修正：旧复合 Arch 控制预先将业务计算折为增量 7，不能用于衡量完整等价业务的框架开销。旧 Arch 行仅保留为历史组件写入下限；当前主对照采用逐实体读取相同输入的公开 InlineQuery，见 [修正后的对照](equivalent-arch-benchmark.zh-CN.md)。

目的：独立确认稳态 ForEach 在 Graph Buffer 全部准备完毕时的表现，并排除计时中的扩池和重新构图。此次只扩展 benchmark，没有继续修改运行库或做 guard 消融。

既有 Fixture 已在计时前 Prepare。本场景将“满池”变成显式门槛和 JSONL 验证记录，而不是把旧结果解释为首次建池耗时。

## 协议

- 32 个 archetype，每个 128 个实体，共 4096 个实体。每池预填 1/8/128 个 Graph；简单与复合业务各测。
- World、Runtime、所有 Graph 创建及填池均在计时外。预填时包装所有 behavior factory 计数，简单每 Graph 一次、复合每 Graph 四次；设置前提检查确保计数覆盖完整。
- 默认分层 JIT，Release、.NET 10；每项至少预热 2000 ms，每样本连续执行 4096 次 ForEach，共 5 个样本。外部循环每次只做 ForEach 和累计报告数量，实体回调不做 visits++。
- 顺序为候选→基线→基线→候选，两组 runtime 各用两个独立进程；基线 d5b4103、候选当前检查精简实现。harness、generator、环境、采样策略指纹一致；候选 runtime 指纹与上一轮 guards benchmark 一致。
- 下表将每个进程的样本中位数再取组中位数；不提供置信区间。

## 结果

| 业务 | 每池 Graph | 修改前 µs/遍历 | 修改后 µs/遍历 | 耗时变化 | 修改前两轮 µs | 修改后两轮 µs |
|---|---:|---:|---:|---:|---|---|
| 简单 | 1 | 8.172 | 5.739 | -29.8% | 8.196 / 8.149 | 5.671 / 5.807 |
| 简单 | 8 | 8.187 | 5.685 | -30.6% | 8.342 / 8.033 | 5.705 / 5.665 |
| 简单旧写入下限 | — | 2.887 | 2.850 | -1.3% | 2.865 / 2.909 | 2.888 / 2.812 |
| 简单 | 128 | 8.819 | 6.485 | -26.5% | 8.888 / 8.750 | 6.478 / 6.493 |
| 复合 | 1 | 27.903 | 28.159 | +0.9% | 27.835 / 27.971 | 28.609 / 27.710 |
| 复合 | 8 | 27.920 | 27.710 | -0.8% | 27.888 / 27.952 | 27.375 / 28.045 |
| 复合旧写入下限 | — | 3.471 | 3.473 | +0.1% | 3.457 / 3.485 | 3.468 / 3.479 |
| 复合 | 128 | 28.826 | 28.261 | -2.0% | 29.169 / 28.483 | 28.049 / 28.472 |

所有 ForEach 保持 32 B/遍历，直接 Arch 为 0 B/遍历。24 条循环验证记录全部通过：循环中 factory/provider 调用、PoolExhausted、跳过和未归还 Lease 均为零；前后总 Graph/空闲数保持为 32、256、4096（取决于每池大小）。每个场景的累计遍历次数和实体访问量保存在 JSONL 中，不包含 World/Runtime 构造耗时。

## 如何解释

简单业务在三种满池大小下仍约有 26%–31% 收益，说明上一轮简单业务改善不依赖冷启动或扩池。满池为 128 时比 1/8 更慢，但这些 Graph 会轮流被借出，容量同时改变工作对象集合；尚不能把差异认定为队列长度复杂度或 cache miss。

复合业务在本 harness 中变化约 -2.0% 至 +0.9%，两个进程之间也有波动；不能确认稳定提速。上一轮加长采样 harness 的复合 static 为 20.302→17.700 µs；新满池循环使用不同调用点和计时外层，不能跨 harness 将两组绝对值作单变量比较，也不能推广此前 12.8% 为普遍收益。调用形状、JIT/profile 和对象布局都是待验证因素。

旧 P=8 Arch 3.47 µs 等数值不再用来推断完整复合业务的框架开销。旧实验仍能比较修改前/后的 Behavior 实现，但 Arch 主对照已修正，结果见 [等价业务对照](equivalent-arch-benchmark.zh-CN.md)。

## 复现与原始记录

```sh
python3 benchmarks/run.py --suite warm --tiering default --output /tmp/warm-candidate.jsonl
python3 benchmarks/run.py --ref d5b4103 --suite warm --tiering default --output /tmp/warm-baseline.jsonl
python3 benchmarks/compare.py /tmp/warm-baseline.jsonl /tmp/warm-candidate.jsonl
```

- `benchmarks/results/warm-loop-{1-candidate,2-baseline,3-baseline,4-candidate}.jsonl`：原始环境、源码指纹、5 个样本及验证记录。
- [首组对照](../benchmarks/results/warm-loop-comparison-first.md)、[第二组对照](../benchmarks/results/warm-loop-comparison-second.md)。
- 对应场景在 `benchmarks/Arch.Behaviors.Benchmarks/Program.cs` 的 WarmLoop；入口 `benchmarks/run.py --suite warm`。比较器按最短预热策略及计时样本数核对设置，允许快实现完成更多预热迭代。

验证：四轮均正常退出，32 个计时场景及 24 条满池/工作量验证全部通过；Python 入口语法和 git diff --check 通过。没有在运行库中新增性能断言。

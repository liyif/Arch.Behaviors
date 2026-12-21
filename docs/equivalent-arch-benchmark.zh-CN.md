# 修正后的等价业务 Arch 对照（2026-10-23）

> 后续 [CPU/JIT 实测报告](performance-profile.zh-CN.md) 补充了独立进程、混合调用历史和集合表示的影响。同一公开 Arch API 的结果也会随调用上下文变化；应同时保留 InlineQuery、Query 和逐样本数据，选用有效的优化对照。

旧复合 Arch 对照将完整业务手工折成增量 7，只更新 Value/Auxiliary。这不足以满足“使用优化的公开 Arch 循环执行同一业务”的比较标准，不能用它推算完整业务的框架开销。本次已替换控制实现，旧原始数据保留为历史记录。

## 对照约束

- 主对照使用公开 `World.InlineQuery<TQuery, ...>` 和 `IForEach` struct 回调；另外报告复用 lambda 的 `World.Query`。两者均不手工遍历 Archetype/Chunk。
- 简单业务只请求并写 Value；不请求无用 Auxiliary。复合业务请求 Value、Auxiliary，每实体读取 Options.Delta、Service.Delta、LeafBehavior.Step、optional.Step（本场景为空）和两个 provider 集合的数量，再进行相同计算与写入。
- Arch 使用已知具体类型；provider 引用在准备阶段从同一批注入对象生成数组，循环内读取 Length。没有手工将依赖计算合成 7，也不人为禁用 JIT 的内联、常量传播或循环优化。
- 控制组准备时持有一个活动 Lease，以取得相同依赖对象并保证生命周期；计时中不调用 Runtime/Graph，不做服务查找、provider 构造、委托创建或对象装配。计时外依赖准备同 Behavior 的预填 Graph 一样不计入循环。
- provider 数组是同一 provider 序列的准备期快照，允许 Arch 采用适合其公开循环的直接表示，不强迫它复制 Behavior 的绑定/接口封装。Many/RequireAll 原业务只读取 Count，不调用每个 Effect 的方法；对照也只读取数量。

## 防止再次测成“相同输出、不同业务”

计时前运行三组变化输入：

| Options.Delta | Service.Delta | 每组 Effect 数 | 每实体预期增量 |
|---:|---:|---:|---:|
| 2 | 5 | 0 | 8 |
| 11 | -2 | 1 | 12 |
| -3 | 8 | 2 | 10 |

每组覆盖 21 个实体，分别运行 Behavior、InlineQuery 和 Query。每条路径之后既检查总增量，也逐实体检查 Value/Auxiliary；仍写死 7 的控制会失败。空/非空集合均通过。当前 optional 始终为空、Leaf.Step 始终为 1；本报告不宣称覆盖非空 optional 或依赖 ECS 状态的 Leaf。

## 两轮独立进程结果

32 个 archetype / 4096 个实体，每池预填 1/8/128 个 Graph；主对照与每池 8 个 Graph 的 Behavior 比较。默认分层 JIT、Release、.NET 10；每项至少预热 2000 ms，5 个样本，每样本 4096 次完整遍历。两进程使用相同 runtime/generator/harness 指纹；运行库指纹与旧满池实验相同。

下表为两个进程的样本中位数再取中位数；括号内为两进程结果，单位 µs/4096 实体。不是置信区间。

| 业务 | Behavior ForEach，P=8 | Arch InlineQuery | Arch Query | Behavior / InlineQuery |
|---|---:|---:|---:|---:|
| 简单 | 5.672 (5.674/5.669) | 2.067 (2.068/2.067) | 2.094 (2.085/2.104) | 2.74× |
| 复合 | 26.648 (25.906/27.389) | 8.070 (8.019/8.121) | 9.512 (9.433/9.592) | 3.30× |

Behavior 仍分配 32 B/遍历；两个 Arch 对照均为 0 B/遍历。12 条满池验证均为零扩池、零循环内 factory/provider 调用、零遗留 Lease，前后 Graph/空闲数一致。总计 20 个计时场景、6 组变化输入验证通过。复合 Behavior 的两进程差异大于 Arch 控制，表中保留范围，不把均值精度当稳定保证。

修正后复合优化 Arch 约 8.07 µs，旧的 3.47 µs 不再作为完整等价业务基线；相应地，旧差额及倍数归因撤回。当前约 3.30× 的比值仅描述这个具体组合业务与 API，不等于每次接口调用的独立开销，也不能推广到其他业务。后续归因应以这些等价控制为起点。

## 源码与复现

- [ArchQueryWorkloads.cs](../benchmarks/Arch.Behaviors.Benchmarks/ArchQueryWorkloads.cs)：逐实体完整业务。
- [Program.cs](../benchmarks/Arch.Behaviors.Benchmarks/Program.cs)：MeasureArch、VerifyArchWork、WarmLoop。
- `benchmarks/results/equivalent-arch-{1,2}-candidate.jsonl`：两轮环境/源码指纹、逐样本及验证数据。

```sh
python3 benchmarks/run.py --suite warm --tiering default --output /tmp/equivalent-arch.jsonl
```

普通 hot 矩阵也已经替换为相同控制；旧 arch/direct 与 warm-direct 计时路径已移除。此修正只改变 benchmark 和报告，没有修改库的运行时实现。

验证补充：共享声明的 TraversalStartup 项目 Release 构建通过；完整 hot 矩阵 59 个计时场景及其工作量/生命周期断言通过。该轮关闭分层 JIT，仅用于检查控制路径覆盖，不混入上表的默认 JIT 两轮结果。

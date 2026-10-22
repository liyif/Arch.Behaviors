# 优化实施记录

日期：2026-10-22。基线：`0d651ea` / alpha5。范围：[优化计划](optimization-plan.zh-CN.md) 的 S0–S4。运行库改动和集成验收已完成；F1 池回收、F2 可选服务刷新仍是独立功能议题。

## 实现与语义

| 切片 | 实际改动 | 验证 |
|---|---|---|
| S0 | 独立 net10 基准、真实生成行为、源码指纹、跨提交快照运行器、比较工具 | 基线与优化版使用相同 harness/generator 指纹；业务写入、创建、provider 和清理计数均校验 |
| S1 | 队首 Ready 直接借出；其他情况保留完整有序扫描 | 首/中/尾首个 Ready 与剩余队列顺序回归；1/8/128/1024 Graph 借还查询均零分配 |
| S2 | World.TryGetArchetype 签名查找加引用身份检查；内部复用已取得的计划 | 相同签名跨 World、Clear、同签名重建、TrimExcess 后旧 archetype/pool 的所有入口拒绝回归 |
| S3 | 每次 ForEach 独立租用快照、finally 清除并归还；惰性跳过列表、共享不可变空集合 | 嵌套遍历/借用、回调异常归还、旧报告不变、分配不随 archetype 数增长 |
| S4 | 完整复测正常/降级借用、真实业务、冷路径、保留内存 | 保留已声明的混合池扫描与扩容对象驻留，不新增未经场景预算支持的索引或回收机制 |

没有改变单值排名、冻结歧义、Many 顺序、强弱依赖传播、Graph 健康、无隐式重试或服务所有权。没有新增公共执行接口，descriptor 仍为 5，template 仍为 2，包版本仍为 alpha5。

原有遍历分配回归在优化前失败，其余 10 项新增安全/顺序用例先通过；实施后 11 项均通过。原有借用零分配回归扩展为 4 个池规模，最终完整测试由 189 增至 203。

## 性能结果

复现入口见 [benchmark guide](../benchmarks/README.md)。原始数据、五批采样和完整逐项对照分别在：

- [基线、关闭分层编译](../benchmarks/results/baseline-tier0.jsonl)
- [优化版、关闭分层编译](../benchmarks/results/optimized-tier0.jsonl)
- [优化版、默认运行时](../benchmarks/results/optimized-default.jsonl)
- [完整基线/优化版对照](../benchmarks/results/comparison-tier0.md)

两个固定编译设置运行使用相同的 Release/net10 harness 和 generator 源码指纹；运行库源码分别为基线快照和实际工作树。默认设置另记录，不与关闭分层编译结果混算。默认每个场景在最低操作次数外还预热至少 250ms，以减小后台 JIT 晋升干扰；实际预热次数和采样范围在原始输出中。

| 定位场景 | 基线 | 优化版 | 结论 |
|---|---:|---:|---|
| 全健康能力借用，P=1 | 79.8 ns | 71.3 ns | 无单 Graph 路径回退证据 |
| 全健康能力借用，P=8 | 117.0 ns | 75.1 ns | 0 B/op |
| 全健康能力借用，P=1024 | 4173.9 ns | 82.2 ns | 约 50.8 倍；P=1024/P=8 约 1.10，满足 ≤2 目标 |
| 能力借用，A=512、单 Graph | 287.7 ns | 72.0 ns | 不再由线性归属扫描主导 |
| ForEach，A=128、每类一个实体 | 15.40 μs / 1112 B | 10.00 μs / 32 B | 报告为固定分配 |
| ForEach，A=512、每类一个实体 | 117.20 μs / 4184 B | 57.68 μs / 32 B | 约 2.03 倍；不声称整个接口零分配 |

以上是本机定位结果，不是跨机器承诺。默认运行时下，优化版 P=1/8/1024 借用约为 47.2/47.6/57.3ns；A=128/512 的遍历约为 7.07/43.75μs，均为固定 32B 结果成本。大场景还受缓存和组件/chunk 绑定影响，不以理想线性比例代替实际数据。

原始完整运行中的直接 Arch 对照存在明显跨进程波动，因此不据此宣称所有业务都变快。另对 A=32/E=4096 的真实组件写入，在默认设置下交替执行三轮基线/优化版，结果见 `benchmarks/results/business-default-*.jsonl`。三轮的静态回调中位数范围为基线 8.27–8.32μs、优化版 8.20–8.65μs；直接 Arch 对照为基线 2.45–2.53μs、优化版 2.40–2.54μs。重用捕获委托的三轮中位数再取中位数为 19.19/19.82μs，优化版其中一轮出现 34.06μs 的尖峰。这不支持普遍业务加速，也未显示稳定的大幅回退；仍保留波动，不能据此保证尾延迟。调用方委托创建分配与库自身分配分开；每批都验证相同写入总数。

## S4 的结论与保留限制

- 混合池仍有 O(P) 回退，只有一个 Ready 且处于队尾、或能力正被借走的 P=1024 场景仍为微秒量级。没有引入多份按能力的对象池，也没有通过查询触发失败工厂重试。
- 冷路径测量包含 World/Runtime 创建、操作和关闭，不能把总分配全部归给计划编译。Explain 和预热数 0/1/8、同步/异步准备、首次集合、恢复成功/无改善/拒绝候选的计数均通过，数据没有支持本轮追加冷路径重写。
- 单个简单行为场景中，8/128 个已准备 Graph 的堆保留差值约为 9.8/156.6KB，约 1.2KB/Graph；这不含真实游戏对象负载的通用估算。嵌套借用扩容至 128 后，全部归还仍保留 128 个 Graph；关闭时恰好清理 128 次。小规模受控 GC 差值含噪声，不用负的关闭后差值宣称精确释放量。
- ForEach 仍返回新的不可变报告，存在固定 32B 稳态分配；有跳过项时增加相应报告数据成本。ArrayPool 首次使用及更大租用可能分配，不计作稳态保证。
- 抽象行为、绑定和回调仍有相对直接 Arch 查询的成本，组件密集循环应结合真实工作负载决定入口。
- 正常可选服务缺失不会使 Graph 可重试；后续服务出现不会被当前 Repair 默认目标捕获。保留该规则，未偷偷增加刷新功能。

## 集成与包验证

实际执行：

```sh
dotnet restore Arch.Behaviors.sln --ignore-failed-sources
dotnet build Arch.Behaviors.sln --no-restore
dotnet test Arch.Behaviors.sln --no-restore --no-build
dotnet run --project Arch.Behaviors.Sample/Arch.Behaviors.Sample.csproj --no-build --no-restore
python3 scripts/verify-packages.py
```

- SDK 10.0.113：解决方案构建成功，运行库 net6/net8/net10、模板库 net8/net10 和 netstandard2 生成器均构建；保留既有 TestTile.X CS0649 一项警告，无新增运行库警告。
- 完整测试 **203/203**，0 失败、0 跳过；gameplay/services/resilience/async 四组示例全部通过。
- Runtime 和独立 Generator 的 Release nupkg/snupkg 打包成功；运行库具有三个 lib，一个 analyzer；独立生成器只有 analyzer、没有 lib；核心包无 DependencyInjection 包依赖。
- 两条独立消费路径各在 net8/net10 编译执行，四次均通过。真实独立模板程序集中的私有组件和隐藏契约、schema5/2、Many 故障隔离、冻结歧义、显式恢复、scope 所有权、100000 次零分配借用、async-only Busy 和清理均校验。
- 使用新缓存恢复候选包，校验缓存内 nupkg 的 SHA-256 与实际产物一致。摘要见 [package verification](../benchmarks/results/package-verification.json)；脚本保留完整源代码与日志到所报告的临时目录。
- net6 只验证构建和打包，本机没有 net6 执行时；net8/net10 有实际消费者执行证据。

源码修改、基准及验证均为本地工作，没有推送或发布包。

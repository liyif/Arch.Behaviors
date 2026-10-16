# DI 重新设计实施记录

日期：2026-10-17。基线：2358fbc，alpha4 / descriptor 4 / template 1。目标：alpha5 / descriptor 5 / template 2。用户在完整设计及原实现对照后明确指令“做吧”。

规范：[DI 重新设计](di-redesign.zh-CN.md)。保留原有先解析计划、再创建实例、最后连接引用的骨架；将故障处理改为逐节点传播和健康子集发布。无需外部容器接管 Graph。

## 已实现切片

| 切片 | 实现 |
|---|---|
| 计划与不动点 | 冻结选择/Many 列表，强依赖边、局部静态阻塞、反向队列传播，Explain 展示静态资源问题与 RequireAll |
| 生成协议 | ResolveExternalDependencies/ConnectBehaviors 分离，模板逐层一次，RequireAll 元数据及015诊断，descriptor5/template2 |
| 局部装配 | 工厂/必需外部依赖故障局部淘汰，可选异常默认值和上下文，健康缓存，部分初始化清理、所有权及取消保护 |
| 查询与池 | Missing/Ambiguous/Unavailable/Ready、报告、能力借用、Busy 区分、局部 ForEach、无隐式重试 |
| 准备与恢复 | 报告式 Prepare、零观察不通过验收、批次回滚，RepairAsync 保留旧 Graph、集合不退化后提交、提交后清理报告 |
| 迁移与示例 | alpha5 版本，README/AGENTS/迁移指南同步，原文档标记历史，游戏效果插件故障和显式恢复演示 |

生成构造函数仍只接收 Binding，Service/Resource 为创建后的字段注入。所有纯计划分析和必需资源检查在工厂之前；循环 Behavior 引用在最终健康集合稳定之后连接。没有加入服务构造函数注入或新的容器 builder。

## 验证记录

- 第一个 Many 故障回归先在 alpha4 失败，随后新装配流程通过。
- 准备报告/能力借用、显式修复各先增加失败用例，再贯通实现。
- 迁移后的运行时和生成器相关 180 项测试通过；追加修复/取消/协议及诊断检查后，55 项重点用例通过。
- 所有目标框架的解决方案构建成功，保留既有 TestTile.X CS0649 警告。
- 最终完整解决方案测试 **189/189 通过**，0失败、0跳过。审查发现的异步 Busy 分支另有精确回归，预热能力借用热路径测试为0分配。
- 完整示例运行成功：Degraded 时移动继续且1个效果可用；Repair 替换1个 Graph 后 Complete，2个效果可用。原示例及 scoped 服务访问继续正常。
- Runtime/Standalone Generator 的 Release nupkg/snupkg 均打包成功。运行库具有 net6/net8/net10 三个 lib；两个包各有1个 analyzer，单独生成器无 lib；核心无 DependencyInjection 包依赖。
- 两条独立消费路径均在 net8/net10 编译执行通过：运行库包自带生成器；单独生成器包加 Runtime 项目。四次执行均覆盖 schema5/2、Many 故障隔离、冻结歧义、安全 Try、显式恢复、真实已编译外部模板私有字段及 Microsoft DI scope 所有权。
- 四次包消费执行在预热后测量100,000次能力租借/查询/归还，均为0字节线程分配；scope 服务最终清理1次。它只证明这个热路径，不是吞吐量基准。
- 独立包缓存中的 nupkg SHA-256 与本轮实际包一致，布局/哈希记录在 package-layout.json。net6 验证构建和打包；无 net6 runtime，执行覆盖 net8/net10。

有限图设计模型另通过 102,902 条断言；这不是运行库集成测试。所有本轮临时日志、模型及包消费验证位于 /tmp/arch-behaviors-di-redesign/。

## Standards

审查基线为2358fbc，完整当前差异（含新文件）暂存后检查。发现1项文档问题：README 的外部模板仍写 schema1，且只笼统描述 injector。已改为 schema2，并明确外部解析与 Behavior 连接每层各一次。审查者复核关闭；无遗留标准问题。

## Spec

发现1项行为问题：已预热 async-only Graph 正被借用、无空闲实例时错误返回 AsyncPreparationRequired。已先检查已有 Ready Graph，返回 Busy；新增精确回归通过，审查者复核关闭。其余冻结绑定、强弱边、所有权、恢复包含关系及提交前后语义符合规范。

审查发现数：Standards 1、Spec 1，全部已修复；两轴均无遗留项。没有推送或发布包。

## 生命周期与适用限制

Runtime 仍不提供并行安全或结构性 ECS 修改安全。Graph 的普通字段跨租借复用，显式恢复会重建整个 Graph；实体持久状态放 ECS/外部服务。外部服务/provider/scope、资源和 World 仍归调用方，运行库不能回滚用户工厂或业务方法的外部副作用。

正常可选缺失与结构排除不是故障；没有动态可重试问题的 Graph 不会因 Repair 重新创建。元数据/资源映射改变需新 Runtime。同步路径仍需提前排除可能必须异步清理的装配，已预热 Graph 可同步租借。

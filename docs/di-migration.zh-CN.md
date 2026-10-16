# DI 策略迁移与验收

适用版本：0.3.0-alpha5，descriptor schema 5、template schema 2。尚未发布到 NuGet。设计规范见 [DI 重新设计](di-redesign.zh-CN.md)，实际验证见 [实施记录](di-redesign-implementation.zh-CN.md)。alpha4 的严格装配记录保留在原实施计划中。

## 从 alpha4 迁移

1. 重建所有行为、模板及消费者程序集，运行库和生成器使用同版本。生成协议分为 ResolveExternalDependencies 和 ConnectBehaviors；手写 BehaviorBase 子类也要迁移，外部取值必须位于前者。旧 schema 明确拒绝；跨程序集不兼容模板报 ARCHBEHAVIOR014。
2. 一个 Graph 现在可以是 Ready 且 Degraded。普通 Borrow 保证已发布引用完整；它不保证所有候选构造成功。使用 Lease.Report 查看逐实现、逐字段故障；使用 GetBehaviorStatus 区分 Missing/Ambiguous/Unavailable/Ready。
3. TryGetBehavior 对所有非 Ready 领域状态返回 false/null。GetBehavior 仍严格抛错，并携带 Availability、纯计划 Report 和实际 AssemblyReport。原整数查询的负数/未知 ID 缺失语义保留。
4. One 是强依赖，失败沿强边传播。Optional 为弱依赖，歧义/提供者失败时为 null。普通 Many 过滤故障元素；需要全部计划元素时在集合字段声明 FromBehavior(RequireAll = true)，空计划集合仍合法。ARCHBEHAVIOR015 拒绝非集合 RequireAll。
5. 胜出者和歧义在计划中冻结。失败后不会提升次优实现，也不会重新消解平局；Many 可包含健康的单值落选者。健康提供者不会因消费者失败而被删除。
6. 必需服务失败只使消费者及强依赖消费者不可用。可选服务异常/错误类型注入默认值并记录原始异常；正常缺失不视为故障。服务按精确 CLR 类型解析，每字段每 Graph 最多一次，不在租借、移动、归还时解析。
7. 必需资源缺失成为局部静态阻塞，工厂不执行。错误映射类型仍使 Runtime 配置失败。映射是快照，对象归调用方；Service/Resource 不回退，Nullable<T> key 仍精确匹配。
8. 池级静态检查更名为 HasUniqueCandidate；Graph/Lease 的 HasUniqueBehavior 表示当前实例 Ready。同池 Graph 可有不同健康集合。Borrow<T>/TryBorrow<T> 选择可用实例；有空闲降级实例但能力不可用时不隐式重试。Busy 与 Unavailable 分开。
9. ForEach 返回处理数和跳过原因，局部歧义/故障不撤销其他 archetype 的回调。业务回调异常仍传播并归还 Lease。游戏若需逐对象捕获继续，在业务调度层明确处理，不永久禁用池中行为。
10. Prepare/PrepareAsync 返回报告。Prepare(0) 不调用工厂/provider，不把零实例视为服务已验证。RequireReady<T>/ThrowIfIncomplete 是显式严格验收；失败不自动销毁已发布 Graph。取消/连接协议故障撤销本批新 Graph，保留原池。
11. 所有 Lease 归还后调用 RepairAsync。候选必须保留旧 Ready 实现及已成功可选外部字段，并增加能力，才替换整个 Graph。构造期间保留旧对象；未改善候选清理；提交后旧对象清理错误写入报告，不能回滚到已释放对象。普通实例字段会重置，持久状态放 ECS/外部服务。
12. Behavior 清理必须容忍部分注入，Runtime 对每个接管对象至多清理尝试一次。拒绝的工厂返回值仍归工厂；服务/provider/scope、资源和 World 归调用方。先归还 Lease，再关闭 Runtime，再关闭外部作用域。
13. AssemblyCompleted、PoolExhausted、ResolutionAmbiguity 在发布后通知，装配/通知期间禁止同 Runtime 重入。普通观察者异常写入操作报告和 LastNotificationErrors，不使 Graph 失效。可通过 Pool.Report/AssemblyReports 读取快照。

不增加每 archetype 的容器 builder、按根的池、每实体 scope 或并行安全。仅外部标准服务由 IServiceProvider 管理，Behavior 协作和 ECS 绑定继续由运行库管理。裸对象/组件引用不能逃逸 Lease 的移动和归还约束。

## 验收位置

| 要求 | 验收 |
|---|---|
| 冻结选择、One/Optional 歧义、结构不动点 | StrictResolutionTests、BehaviorPlanTests |
| Many 单元素失败、强环/弱环/混合环、RequireAll 空集及失败 | BehaviorDegradationTests |
| 池内健康差异、能力借用 Busy/Unavailable、局部遍历、业务异常 | BehaviorDegradationTests、BehaviorLeaseSafetyTests |
| 显式修复、能力和可选字段不退化、取消、活动 Lease、提交后清理失败 | BehaviorDegradationTests |
| 外部服务、精确 Nullable key、正常可选缺失与故障默认 | ServiceInjectionTests、StrictResourceTests |
| 资源预检、快照、无效映射仍全局拒绝 | StrictResourceTests、BehaviorConfigurationTests |
| 部分初始化清理、至多一次、共享/错误工厂返回、异步清理 | BehaviorLifetimeTests |
| 准备取消/连接协议故障撤销新批次而保留原池 | BehaviorLifetimeTests、BehaviorDegradationTests |
| 模板私有/同名字段、跨程序集每阶段一次 | BehaviorTemplateTests、独立 TemplateLibrary |
| schema/模板协议和 RequireAll 诊断 | BehaviorDiagnosticTests、BehaviorConfigurationTests |
| 只读 Many 缓存、独立数组快照、父契约身份 | BehaviorCollectionTests、BehaviorContractInheritanceTests |
| 真实游戏降级及恢复 | Sample.DegradationDemo |
| 三框架构建、两个包及独立包消费者 | 重新设计实施记录 |

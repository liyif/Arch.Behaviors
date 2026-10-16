# DI 策略迁移与验收

适用版本：0.3.0-alpha4。运行库描述符 schema 4，跨程序集模板 schema 1。此版本包含完整 DI 策略的实现；不表示 NuGet 已发布。设计依据为 di-strategy.zh-CN.md，阶段记录见 di-implementation-plan.zh-CN.md。

## 迁移

1. 重新编译所有行为声明和模板程序集，使用匹配的运行库/生成器。旧描述符 schema 会在配置时拒绝，旧或不完整模板会产生 ARCHBEHAVIOR014。运行库包自带生成器；不必再引用另一份分析器。
2. 具体行为改为顶层、非泛型的 sealed partial class；复用层声明为 [Behavior] abstract partial class。模板无需业务契约，不注册、不创建实例。每层只声明本层字段，生成器处理基类调用和元数据组合；不手写 Binding 构造函数。
3. 核对单值契约。None 与 Ambiguous 分开处理；Try 只对 None 返回 false/null。One/Optional 歧义使整个对应 Graph 不可实例化。Many 保留全部存活实现。ForEach 先检查有目标能力的 archetype，已知歧义前不调用业务回调。
4. 排名先比较归一化 R/E 集合的包含关系，再比较极大候选的 Priority。FromComponent 隐式条件也参与；重复条件不加分；更一般的实现不能用高 Priority 越过更具体实现。
5. 非空 FromResource 字段现在必需。允许缺失时显式使用可空字段。Runtime 复制类型到对象的映射；之后替换原字典值只影响新 Runtime。对象本身仍可变且由调用方拥有。资源与服务均精确按请求 CLR 类型，不自动回退来源或 Nullable<T> key。
6. GetBehaviors 返回每 Graph 缓存的只读视图。需要可改数组时使用数组注入字段，每字段有独立快照；不要把只读接口强转成数组修改。未绑定的 Borrow(archetype) 要先 MoveTo，才可访问 Entity/组件。归还清除绑定状态。
7. 用 using/await using 关闭 Runtime。先归还全部 Lease，再关闭 Runtime，之后结束服务 scope 和 World。活动 Lease 会阻止关闭；同步 Dispose 遇到现有 async-only 行为 Graph 会在状态改变前拒绝。Runtime 只清理自有行为，不释放服务、资源、provider/scope 或 World。
8. async-only 行为使用 PrepareAsync(archetype, count) 预热；已预热的 Graph 仍同步 Borrow/归还，耗尽后再次异步准备。Prepare(count) 只补足可用数，活动借用不计入；Prepare(0) 仅验证计划与资源，不验证服务工厂。
9. 工厂必须交付声明的具体类型和本次 Binding，不复用另一 Graph 的实例。装配/预热失败会逆序清理本次接管的行为，保留原始及清理错误。未交付或被拒绝的工厂对象由工厂负责。行为 Dispose 只释放自身创建的对象。
10. Graph/Pool 构造入口已收为内部；高级调用改用 Runtime.GetPool、Borrow、Prepare。构造/清理期间不能重入同一 Runtime；普通业务中允许嵌套 Borrow。

BehaviorQueryException 区分 MissingBehavior/AmbiguousBehavior，并携带契约类型、状态和完整只读 Report。BehaviorInjectionException 携带实现、声明字段、InjectionSource、请求类型与阶段；BehaviorConstructionException 保留原装配异常。查看 InnerException 可定位外部提供器原错误。

Lease 代次检查继续保护复制、重复归还和旧代次。裸行为/组件引用不能跨移动或归还保留；实现继承、绑定状态检查和 DI 不提供结构性修改安全或并行安全。

## 完整验收映射

| 策略要求 | 实际证据 |
|---|---|
| 缺组件、显式排除、缺失依赖原因链 | BehaviorResolutionTests、BehaviorPlanTests |
| 三层级联及循环中缺组件 | StrictResolutionTests：六种目录顺序得到相同排除结果和 provider 链 |
| 合法相互引用、歧义循环不再剔除消费者 | StrictResolutionTests：同 Graph 身份、两种反序均报告问题 |
| Many 歧义合法，One/Optional 歧义失败且零工厂副作用 | StrictResolutionTests + 示例 DamageDispatcher |
| 隐式条件、重复条件、较低 Priority 的更具体实现、不可比候选 | StrictResolutionTests、BehaviorResolutionTests |
| 父接口、菱形去重与同实例 | BehaviorContractInheritanceTests、四个实际包消费者 |
| 深冻结、重复实现、ID/schema 验证 | BehaviorConfigurationTests、BehaviorRegistrationSnapshotTests |
| Explain 纯度、只读报告、池与计划一致 | BehaviorPlanTests、包消费者 |
| Scoped/Transient/Optional/集合/可空值服务规则 | ServiceInjectionTests，真实 Microsoft DI 提供器 |
| 资源快照、非空必需、可选缺失/null、精确 Nullable key | StrictResourceTests、迁移后的旧资源用例 |
| Many 缓存、数组字段隔离、规范集合工厂 | BehaviorCollectionTests；100,000 次非空查询零分配 |
| Prepare0 无工厂、批次回滚、已有池保留、重试 | BehaviorLifetimeTests |
| 构造及清理重入、正常嵌套 Borrow | BehaviorLifetimeTests |
| 失败清理逆序且继续、原错误与清理错误均保留 | BehaviorLifetimeTests |
| 未绑定与归还清空状态、实体归属/存活 | BehaviorCollectionTests、BehaviorBindingSafetyTests |
| Lease 副本、旧代次、默认值 | BehaviorLeaseSafetyTests |
| 活动借用关闭拒绝、纯异步准备/清理、双接口偏好 | BehaviorLifetimeTests |
| 自有行为至多清理一次、服务/资源/World 不被释放 | BehaviorLifetimeTests、StrictResourceTests、ServiceInjectionTests、包消费者 |
| 模板私有/同名字段、三层一次、条件/优先级0覆盖 | BehaviorTemplateTests |
| 真正跨程序集的私有字段、内部组件/契约 | 独立 TemplateLibrary 项目与两个最终包消费者引用的 DLL |
| 跨程序集旧/缺失元数据、不完整方法、条件冲突 | BehaviorDiagnosticTests：真实 emitted foreign assemblies，明确014/013 |
| 三 TFM 构建/打包、两个包消费路径 | 最终包验证记录；net6构建/打包，net8/net10执行 |

最终结果及两轴审查记录写入实施计划末尾。完整测试、包、隔离消费者、stdout 和 SHA/layout 证据位于 /tmp/arch-behaviors-di-final/。预热热路径的零分配观察不涵盖 Graph 创建或任意业务方法，也不作为吞吐量基准。

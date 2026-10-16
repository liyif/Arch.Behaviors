# 完整 DI 策略实施计划

> 本文记录 alpha4 的严格装配实现及历史验收。当前 alpha5 采用 [局部失败与显式恢复设计](di-redesign.zh-CN.md)，迁移见 [di-migration.zh-CN.md](di-migration.zh-CN.md)。

日期：2026-10-16。起点：98b6a3d。
用户已选择“规划后直接开始实现”。范围覆盖 di-strategy.zh-CN.md 的完整目标，不以首阶段完成替代全部策略落地。分阶段提交，每阶段记录实际证据。

## 一、实施顺序与依赖

| 切片 | 对应阶段 | 改动 | 可观察验收 |
|---|---|---|---|
| S1 | P1 | 完整元数据快照、字段声明身份、Service/Resource 描述、重复实现验证 | 修改原始描述符、嵌套列表和公开导出值不影响 Runtime |
| S2 | P1 | 纯 BehaviorPlanCompiler、只读报告、Explain、池消费计划 | Explain 不运行行为工厂或服务工厂；筛选原因与实际池一致 |
| S3 | P2 | 条件归一化与包含关系排名、None/Unique/Ambiguous、单值依赖校验 | 顺序无关；Many 可歧义；One/Optional 不任意选实现 |
| S4 | P2 | 安全 Lease 查询、ForEach 预检查、生成器声明验证 | 缺失与歧义区分；已知歧义之前没有业务回调 |
| S5 | P3 | 强类型集合创建元数据、Graph 只读缓存、数组字段隔离、显式未绑定 | 重复查询复用；数组修改不影响其他消费者；未绑定访问失败 |
| S6 | P3/P5 前置 | 实例所有权、构造失败清理、重入保护、同步/异步内部 Graph 创建 | 半成品不发布；借来对象不释放；清理继续并保留原错误 |
| S7 | P4 | 资源映射快照、严格必需资源、错误上下文 | 资源缺失为配置错误；可选缺失正常；旧 Runtime 映射不变 |
| S8 | P5 | Prepare/PrepareAsync、Runtime Dispose/DisposeAsync、活动 Lease 跟踪 | 异步预热可借用；活动借用拒绝关闭；自有对象至多释放一次 |
| S9 | P6 | 同程序集抽象模板、元数据组合与逐层生成链 | 私有基类字段和同名派生字段各注入一次；抽象类型不注册 |
| S10 | P6 | 跨程序集模板 schema、版本诊断与独立包消费者 | 源码不可见的私有模板字段正确；错误版本明确拒绝 |
| S11 | 全部 | 最终迁移说明、示例、包版本及完整验收 | 三 TFM 构建、两个包消费、设计验收矩阵全部有证据 |

S1→S2→S3→S4；S5 需要 S2 和 S4；S6 为 S8 的前置；S7 依赖 S1/S6；S9 需要稳定的字段身份与生成元数据；S10 依赖 S9。完整验收在 S11，不能只用某个单文件的绿灯证明完成。

## 二、代码职责与扩展点

### Runtime

- BehaviorDescriptor 继续作为可生成、可显式提供的声明模型。
- 内部冻结表示隔离原始声明及导出副本；执行路径不读可被调用方修改的声明对象。
- 新增字段来源元数据，携带声明类型、字段名、请求类型与可选性。行为/组件字段同样记录声明类型，为 P6 私有继承字段准备身份。
- 注册配置检查类型重复、契约 ID 冲突及无效数据；自动目录排序，显式目录保序。
- 只读 BehaviorResolutionReport 不暴露工厂或可写稀疏表。
- BehaviorPlanCompiler 只接收冻结元数据和组件集合；不接触 IServiceProvider、Entity、工厂或事件。
- ArchetypeBehaviorPool 管理编译结果和 Graph，不重复维护另一套解析算法。
- BehaviorGraph 保持生成式强类型创建、赋值和组件绑定。

### SourceGenerators

- 将 Service/Resource 声明输出到 Descriptor，而不只输出赋值语句。
- 更新 GeneratedTypeNames 与 schema；runtime/生成器版本不匹配必须明确失败。
- 从可写实例字段验证开始，再增加组合来源、行为标记、组件条件冲突、保留构造签名等诊断。
- 为契约创建强类型只读集合的委托，避免泛型缓存依赖成员反射。
- P6 分开处理抽象模板和具体实现；模板导出元数据，不输出实例工厂与模块注册。
- 为显式目录和晚注册测试增加 AutoRegister 开关；默认仍自动注册，关闭后仍生成完整 Descriptor。

## 三、必须调整的现有测试

1. Existing_runtime_uses_one_registration_snapshot_for_all_archetypes 目前重复注册同一类型；改用不自动注册的真实生成实现，以证明晚注册只影响新 Runtime。
2. Build_does_not_mutate_input_Descriptors 不能继续通过声明对象身份/集合引用相等判断深冻结；改为结构等价与外部修改后行为不变。
3. ForEach_skips_tied_candidates 在 P2 转为歧义异常且无业务回调，显式标注规范变化。
4. Resource_is_null_when_resource_absent 与对应运行时资源缺失用例在 P4 改为必需失败，并另设只有可选资源的真实生成行为。
5. 默认目录测试中的外部依赖场景实现使用专用组件条件，避免严格 Resource 后污染无关 World。
6. 保留现有 Lease 副本、实体身份、借用失败归还、父接口与菱形接口等回归。
7. 新行为尽量在单个场景内通过显式 Descriptor 子集使用，不增加全局单值候选歧义。

## 四、异步清理补充决策

完整策略同时要求同步借用、纯异步行为释放及失败清理。同步 Borrow 不能等待纯异步清理；BehaviorLease 为 ref struct，也不能作为 Task/ValueTask 的普通结果。

补充 PrepareAsync(archetype, count)：

- 声明实现只要存在 async-only 自有行为，Graph 必须通过异步预热构造。
- 预热完成的 Graph 仍同步 Borrow/Dispose；Lease 归还不做用户异步清理。
- 该池耗尽时同步 Borrow 报告需要异步准备，不隐式阻塞或后台创建；普通同步可清理 Graph 保留自动扩容。
- PrepareAsync 使用同步行为/服务工厂，异步能力用于可靠的失败清理，不引入异步 DI 工厂。
- 装配失败时 await 清理，再报告原始异常与清理异常。
- Runtime.DisposeAsync 完成正常关闭的异步释放；同步 Dispose 对 async-only Graph 在状态改变前拒绝。
- 不能在异步准备期间并发修改同一 Runtime；生命周期/租借重入在状态修改前拒绝。
- 工厂返回错误类型或已属于其他 Graph 的实例时不接管；该工厂对未交付的对象负责。

此补充保留 async-only 能力，避免同步阻塞和丢失后台清理异常；不把这一问题推迟到 P5 才发现。

## 五、每阶段验证门槛

- 先针对实际故障/新增行为增加小范围真实 World 用例，修改后运行该范围。
- 编译对应 runtime 三 TFM 与生成器，关注新警告，不机械重复无关测试。
- 每个阶段整合完成时运行完整测试；报告通过、失败及跳过，不预先固定最终数量。
- 源码生成和元数据形状变化必须通过实际 PackageReference 验证，不只依赖项目引用。
- runtime-only 包及 standalone generator 路径均用隔离缓存；检查包哈希、程序集布局和 generator 配置。
- 生命周期阶段加入 IDisposable/IAsyncDisposable、异常释放、活动借用、重入及所有权交叉场景。
- 模板阶段使用真实独立基类程序集和消费程序集，不以源码同编译单元冒充跨程序集。
- 最终逐项映射完整策略验收矩阵；尚无证据的条目视为未完成。

## 六、提交与迁移

工作分支：feat/di-resolution-plan。每个可验证切片独立提交，避免把排名语义、资源语义和继承一起混入一次无法审查的变更。

公开声明 schema、Strict Resource、排名和查询语义会产生兼容性变化。最终包使用新的预发布版本并给出迁移说明；测试期间同版本本地包必须使用独立缓存。无发布/推送授权，不自动发布包或推送远端。

现有 AGENTS.md 中“不得顺便修改”仍适用于无关清理；本次用户授权的完整 DI 计划是上述有意变更的依据。逐阶段更新当前事实，不能提前把计划写成运行库保证。

## 七、状态

- [x] 完整实施计划及代码耦合审查。
- [x] S1 完整元数据冻结与声明：关键回归已通过，完整 82 项及两个包消费已通过，两轴审查完成，无实质问题。
- [x] S2 纯计划与 Explain：纯度、只读报告、原因链与池一致性用例已通过；完整包消费通过。
- [x] S3/S4 严格解析及安全查询；109 项初验通过；阶段审查的两个问题均已修复并通过针对性回归。
- [x] S5 集合缓存与绑定状态；113 项通过，后续装配清理继续。
- [x] S6 构造失败清理及所有权；已与 S8 共享状态机一起实现。
- [x] S7 严格资源；138 项通过，Standards 0 / Spec 0。
- [x] S8 同步/异步生命周期；130 项通过，Standards 0 / Spec 0。
- [x] S9/S10 实现模板与跨程序集；155项初验通过，Standards 0 / Spec 0；独立包消费按S11继续。
- [x] S11 最终包、示例、迁移与验收；162项及四个实际包消费者通过。

## 八、P1 实施证据

- 完整测试：82/82 通过，0 失败、0 跳过；新增 16 项配置/计划用例。
- 最初 4 项配置隔离用例在旧实现全部失败：胜者被外部修改、嵌套元数据导致越界、重复类型未拒绝；修复后通过。
- 真实契约 ID 表及 Arch.ComponentRegistry 校验捕获单个错误身份；不只检查快照内的碰撞。
- runtime 三 TFM Release 打包成功；生成器 netstandard2.0 成功；版本为 0.3.0-alpha1，schema 1。
- runtime-only 与 standalone-generator 两个独立消费者，分别在 net8/net10 执行成功，验证 Explain 不构造服务、深冻结、关闭自动注册、真正晚注册与父契约状态。
- 四个消费者的预热 100,000 次借用/移动/读取/归还仍为 0 线程托管分配，作用域服务只构造 1 次、关闭释放 1 次。
- 两个 nupkg 与隔离缓存哈希一致；运行库含三份 lib 和单份 analyzer，独立生成器无 lib DLL。
- 示例输出包含 2 个服务声明的纯计划，然后跨实体/复用的作用域计数 1、2、3。
- 证据位于 /tmp/arch-behaviors-di-p1/results/，包括 p1-plan.trx、verification.json、四个消费者及示例 stdout。net6 仅构建/打包，没有安装运行时。
- P1 仍保留旧排名、并列 One 可用性及资源缺失默认值；没有提前宣称严格 DI 或完整生命周期。
- 两轴代码审查固定比较 98b6a3d...ef2852b：Standards 0、Spec 0。修正 AutoRegister 的说明，明确其他生成成员仍可用。
- 旧 0.2.0-alpha1 生成器配新运行库的独立消费者在 net8/net10 均明确拒绝 schema 0 并要求重新生成。
- S3–S11 尚未完成，完整目标继续。

## 九、P2 实施证据

- 条件按集合包含关系选极大候选，再用 Priority；隐式组件参与比较，重复条件不加权。
- One/Optional 歧义记录声明字段、实现及候选，CanInstantiate=false；Many 保留所有存活提供者。歧义不触发第二轮消费者剔除。
- 安全 Lease Try/HasUnique 泛型入口；Get 单值缺失/歧义有明确错误。ForEach 先检查全部有实体 archetype，已知歧义前零回调。
- 正常循环依赖、循环歧义顺序无关性，以及所有权、父接口等既有回归保留。
- 新增 ARCHBEHAVIOR008–013，17 个真实 Roslyn 输入验证字段/来源/形状/构造/条件诊断。
- 默认目录快照测试改用专用组件，避免其业务歧义与注册快照验证耦合。
- 测试证据：/tmp/arch-behaviors-di-p2/p2.trx；本切片尚未改变集合、资源和生命周期。

### P2 审查修复

- Standards：1 项，ForEach 未先跳过目标 None 的无关 archetype；已修正两轮相关性判断并补回归。
- Spec：2 项，上述 ForEach 及保留构造诊断未区分 ref 参数；已限定 RefKind.None，并验证 ref 重载不误报。
- 修复后的针对性验证包括相关性、诊断和下一阶段集合/绑定回归。

## 十、S5 实施证据

- 生成的 RegisteredType.FromContract<T> 提供强类型只读集合工厂，执行快照包含该委托；schema 2 / 0.3.0-alpha2。
- 每 Graph 缓存泛型/整数只读视图；IReadOnlyList 与 IEnumerable 共享，数组字段各自复制。无反射写入或动态泛型构造。
- 自身 Many 可见同 Graph 实例；只读视图拒绝修改，数组1修改不影响数组2或缓存。100,000 次已知非空查询测得 0 线程分配。
- Behaviors 公共视图只读；实体/组件访问在 Borrow(archetype)、归还、重新借出未移动时均失败，MoveTo 后恢复。
- 全套 113 项通过（0 失败/跳过），证据 /tmp/arch-behaviors-di-p3/s5.trx。构造失败清理仍在 S6，未宣称 P3 全部完成。

### S5 审查修复

Standards 1、Spec 1，均指向公开可替换集合工厂可能捕获整数缓存底层数组或返回可写泛型缓存。现校验注册表中的规范强类型工厂身份，拒绝自定义替换；元数据修改不能绕过只读保证。新增配置期拒绝回归，恶意工厂不会执行。P2 两项修复经审查复核已解决。

## 十一、S6/S8 实施证据

为避免临时暴露无主 Graph，构造所有权与关闭共享同一状态机一起落地；S7 严格资源单独继续。

- 工厂精确类型、当前 Binding 与 Runtime 内实例身份验证在接管前完成；错误/共享对象不被误清理。
- 全对象创建后缓存/注入，Ready 后发布。失败逆创建顺序清理，原错误保持 InnerException，清理错误聚合。
- 新池预热和已有池增量预热均批次发布，失败回滚本批成功对象；保留旧可用对象且允许重试。
- 活动 Lease 按代次计数，归还不调用用户 Dispose。活动借用和 async-only 同步关闭均在状态改变前拒绝。
- Dispose/DisposeAsync 清理全部自有行为并继续处理失败；重复关闭不重复释放。双接口异步优先，纯异步创建使用 PrepareAsync。
- 构造/清理重入拒绝，普通业务嵌套 Borrow 保留。异步失败清理确实等待，期间禁止新操作。
- 新增 16 个生命周期用例；全套130项通过，0失败/跳过，证据 /tmp/arch-behaviors-di-p3/lifetime.trx。
- 示例开始使用 using Runtime，保证其在作用域/World 前关闭。Service 异常现在由 GraphConstruction 包装，旧断言改为检查原 InnerException。
- Graph/Pool 构造函数收为内部，公开高级操作从 Runtime 获取受管理句柄，避免绕过所有权和关闭跟踪。

## 十二、S7 实施证据

- 映射复制为只读快照，对象仍可变且由调用方拥有；错误 CLR 类型在配置阶段拒绝。
- 必需资源缺失/null 在计划实例化前检查，Prepare(0) 也检查，Explain 仍纯。可选缺失/null 正常，Nullable<T> 精确 key 语义保持。
- 生成赋值携带声明类型/字段，BehaviorInjectionException 记录实现、字段、来源、请求类型、阶段及签名，原错误保留；不记录对象值。
- 旧资源缺失的两个断言有意改为失败，并将全局资源 fixture 门控到专用组件。新用例覆盖快照、可变对象、错误映射、可空值、服务错误类型及零工厂副作用。
- 全套138项通过，0失败/跳过，/tmp/arch-behaviors-di-p4/resources.trx。
- schema 3 / 0.3.0-alpha3。模板与最终包验收仍继续。
- S6/S8 两轴审查均0问题；S5规范工厂修复已复核。schema2的两个隔离包路径在net8/net10共4次执行成功，0热路径分配，Runtime不释放服务；包与缓存SHA一致，见 /tmp/arch-behaviors-di-p3/package-verification.json。

## 十三、S9/S10 实施证据

- abstract partial [Behavior] 是无工厂、无注册的模板；sealed concrete 才生成 Descriptor/注册。模板可无业务契约。
- 每层只处理本层字段，构造/Bind/Inject 逐层调用一次。具体 Descriptor 合并模板不可变元数据，字段以声明类型+名称区分。
- R/E 合并，隐式组件与继承条件冲突诊断，最近显式 Priority，继承契约保持同一具体对象。
- 新独立项目 Arch.Behaviors.Tests.TemplateLibrary 在 net8/net10 真正构建程序集，包含私有字段、内部组件、内部契约；下游测试跨程序集继承后再同程序集派生，移动正确，三个同名服务字段只解析3次。
- 元数据特性只导出本层条件，编译器逐基类读取。避免下游生成 typeof(私有祖先组件) 的不可访问代码；完整运行时 Template 仍合并全部祖先。
- 生成器验证跨程序集模板schema1、元数据非空、public Template 类型、受保护构造和完整非sealed方法；旧版本/缺失/错误类型/私有构造/sealed方法用真正 emitted foreign assembly 验证014。
- 新增模板及诊断17项；全套155项通过，0失败/跳过，/tmp/arch-behaviors-di-p6/templates.trx。schema4 / 0.3.0-alpha4。
- S7 两轴审查均0问题。独立包消费、最终验收与迁移说明继续S11。

## 十四、S11 收尾与验收

- 增加 BehaviorQueryException，缺失/歧义携带契约、签名、候选排名依据及只读 Report；绑定错误标明 InvalidBinding。
- 最终补验三层循环级联的全部6种目录顺序、Many歧义消费者、不可比候选Priority、显式Priority0覆盖、清理回调重入与构造期访问限制。
- 全套162项通过（0失败/跳过），/tmp/arch-behaviors-di-final/results/final.trx。
- 新增 di-migration.zh-CN.md，逐项映射策略验收矩阵；README/设计稿明确区分历史基线与现行规则。
- 示例的服务复用层改为抽象模板，私有服务字段在基类注入，具体行为只绑定实体组件；Runtime使用using关闭。
- 两个最终0.3.0-alpha4包路径各在net8/net10执行成功，引用独立已编译模板DLL，验证私有/隐藏字段、契约、Priority、3个服务声明及移动不重注入。
- 100,000次预热借用/移动/读取/归还为0线程分配，作用域服务只构造1次、scope释放1次，Runtime不释放它；集合查询缓存身份也通过。
- 最终运行库包包含net6/net8/net10和单份analyzer，独立生成器只有analyzer；无核心DI框架依赖。nupkg SHA与隔离缓存一致。
- 实际旧0.2生成器+最终运行库在net8/net10明确拒绝schema0；旧schema模板DLL在两TFM编译时明确ARCHBEHAVIOR014。关闭生成器的包开关也真实验证。
- 示例运行成功，基类2个服务声明、访问计数1/2/3、最终3。
- 最终Spec审查0新增问题。Standards发现README历史82项/不支持继承/未来能力的旧说明1项，已更新为当前162项及已实现规则，入门代码使用using Runtime；历史测试/正确性文档标明基线与现行规则。
- 最终证据 /tmp/arch-behaviors-di-final/results/verification.json、final.trx、四个消费者stdout、sample.stdout、incompatible-template.stdout及两个legacy-schema stdout。net6仅构建/打包，没有安装运行时。
- S1–S11全部实现与验证完成。未推送远端、未发布NuGet。

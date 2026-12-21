# Arch.Behaviors 完整 DI 策略

> 本文记录 alpha4 的严格装配实现及历史验收。当前 alpha5 采用 [局部失败与显式恢复设计](di-redesign.zh-CN.md)，迁移见 [di-migration.zh-CN.md](di-migration.zh-CN.md)。

日期：2026-10-16。设计基线：d293f27。
状态：P1–P6 已实施，最终包与验收按实施计划记录。本文件保留设计基线的对比；其中 d293f27/66项测试属于历史状态。迁移和验收映射见 di-migration.zh-CN.md，实际证据见 di-implementation-plan.zh-CN.md。

> 后续重新设计见 [稳定解析、局部失败与显式恢复](di-redesign.zh-CN.md)。该文件对应 alpha5 的重新设计；本文件及已有验收描述 alpha4 严格装配实现。

## 1. 核心决策

采用“按 archetype 编译的行为装配 + 标准外部服务 DI”。

BehaviorRuntime 根据组件集合编译一次解析计划；BehaviorGraph 按计划创建和连接行为，作为整体复用。外部对象的构造与服务生命周期交给调用方的 IServiceProvider。运行库不创建容器，不为 archetype 建立 DI builder，也不依赖 Autofac。

保留 FromComponent、FromBehavior、FromService、FromResource 四个明确来源。它们共用依赖描述和错误上下文，但不互相回退，不共用一套含糊的解析优先级。

~~~mermaid
flowchart LR
    G[生成的声明元数据] --> F[Runtime 配置快照]
    F --> P[每 archetype 的解析计划]
    P --> O[Graph 创建与装配]
    S[调用方 IServiceProvider] --> O
    R[资源映射快照] --> O
    O --> Q[整体对象池]
    Q --> L[Lease]
    L --> B[当前 ECS 绑定]
~~~

长期稳定的使用入口集中为 BehaviorRuntime、BehaviorLease 和只读诊断结果。计划编译、稀疏表、生成工厂与装配过程属于内部机制；不引入可替换容器后端接口或每行为生命周期配置。

## 2. 术语与所有权

| 术语 | 定义 |
|---|---|
| Contract | IBehavior 派生业务接口；表达能力，不持有实例。 |
| Implementation | 提供一个或多个 Contract 的具体行为类型。 |
| Descriptor | 实现的声明信息：契约、条件、依赖与生成工厂。 |
| Resolution plan | 一个 archetype 在固定注册配置下的解析结果，不含行为实例。 |
| Graph | 按计划创建的一组行为实例及其协作关系。 |
| Binding | Graph 当前访问的组件位置；可改变，不是对象身份。 |
| Lease | 对 Graph 的一次借用；归还不销毁 Graph。 |
| Service | 由外部服务提供器解析的对象，其构造、复用与释放遵循该提供器。 |
| Resource | 调用方显式提供的值或句柄；不由 Arch.Behaviors 构造或释放。 |
| Composition root | 应用为一个 Runtime 确定实现目录、资源和服务提供器的位置。 |

必须保持以下关系：

- 一个 Runtime 绑定一个 World，World 由调用方拥有。
- 一个 archetype 对应一个解析计划和一个 Graph 池。
- 一个具体实现，在同一个 Graph 中只有一个实例；它的所有契约和父契约都引用该实例。
- 两个同时借出的 Graph 具有独立的行为实例与 Binding；外部 Service 可以按其作用域共享。
- Graph 的寿命跨越多次 Lease 和多个实体。实体状态放在 ECS 组件中。
- 租借复制不创建新的所有权。任何副本归还后，同次借用的所有副本均失效。

## 3. 依赖声明

### 3.1 来源规则

| 声明 | 解析对象 | 缺失策略 | 注入时机 |
|---|---|---|---|
| FromComponent + ComponentRef<T> | 当前 archetype 的 T 组件数组 | 排除不适用实现 | 绑定 chunk 时设置数组；移动索引时读取新实体 |
| FromBehavior + TI | 同 Graph 的唯一胜出实现 | 无提供者：级联排除消费者；有歧义：配置错误 | Graph 构造时一次 |
| FromBehavior + TI? | 同 Graph 的可选唯一胜出实现 | 无提供者为 null；有歧义为配置错误 | Graph 构造时一次 |
| FromBehavior + IReadOnlyList<TI> / IEnumerable<TI> / TI[] | 同 Graph 全部存活实现 | 空集合；不因歧义失败 | Graph 构造时一次 |
| FromService + T | 外部提供器的精确服务类型 T | 必需服务缺失或工厂失败：构造失败 | Graph 构造时一次 |
| FromService + T? | 外部提供器的可选服务类型 | 缺失为默认值；提供器异常仍传播 | Graph 构造时一次 |
| FromResource + T | 资源快照中精确类型 T 的值 | 必需资源缺失为配置错误 | Graph 构造时一次 |
| FromResource + T? | 资源快照中的可选值 | 缺失为默认值 | Graph 构造时一次 |

FromResource 严格必需性已作为破坏性改变实施；历史基线允许非空字段缺失，现已替换对应断言并增加可选资源用例。

### 3.2 注入目标限制

- FromBehavior 只接受业务接口，排除 IBehavior 标记自身。
- FromComponent 只接受非可空的 ComponentRef<T>。可选组件访问暂不隐式支持；使用不同实现表达不同组件条件。
- FromService 与 FromResource 不接受行为契约或 BehaviorBase 实现，避免绕过 Graph 身份及借用生命周期。
- 每个注入字段只允许一种来源，且为可写实例字段。static、readonly、const、重复来源和不支持的形状给出生成器诊断。
- 不把属性自动注入或任意成员扫描作为默认能力。生成的 Binding 构造函数签名保留给生成器；重复手写同签名构造函数给出诊断。Behavior 不混用构造函数依赖解析与字段依赖解析。
- 外部服务类型的接口、开放泛型、集合及重复注册策略由外部容器决定。
- FromService 的 T? 若为可空值类型，请求 Nullable<T>，不自动改为请求 T。这与现有实现一致。
- FromResource 也按请求的 CLR 类型精确取值，不进行可赋值搜索或 Nullable<T> 到 T 的隐式回退。
- FromBehavior 的可空集合外层仍表示 Many，始终获得非空集合；生成器可提示可空标注没有额外语义。集合元素必须为非空业务接口。
- 不将字段名当作服务名称、注册 key 或实现选择器。
- 不自动支持 keyed service、装饰器、Lazy<T> 或 Func<T> 行为注入。需要的普通服务包装由外部容器显式注册；需要的业务流水线通过组合契约表达。

### 3.3 生命周期含义

FromBehavior 始终是 Graph 内引用，不提供 Singleton/Transient/Scoped 切换。

FromService 的 Transient 指每次向提供器解析时创建。两个字段可以拿到两个 transient；一个字段拿到的实例则随 Graph 保留，不会在每次 Borrow 时刷新。Scoped 是否共享取决于传入的 provider scope。

FromResource 表示借用已有对象，既不暗示按 World 唯一，也不暗示对象不可变。

## 4. 注册与冻结

Runtime 构造时完成配置冻结：

1. 读取显式 descriptors；未提供时读取当时的 BehaviorCatalog。
2. 校验实现身份、契约身份、条件和依赖声明。
3. 复制所有描述符及其嵌套集合，形成内部不可变快照；调用方后续修改原描述符或数组不影响 Runtime。
4. 复制资源字典的类型到对象映射。只冻结映射，对象本身仍可变，所有权仍属于调用方。
5. 保存调用方的 IServiceProvider，不复制、不构造、不释放它。

资源映射中的值必须与注册类型匹配；错误类型不能在可选解析中被当作缺失。必需字段解析到 null 也属于缺失。可空字段容许缺失或 null，但不容许错误类型。服务提供器返回错误 CLR 类型时同样报告构造错误。

Factory 委托可以保留，但任意闭包及外部容器状态不能被深度冻结。工厂必须符合声明的实现类型；返回 null、错误类型或重复使用另一 Graph 的实例属于构造错误。重复实例在本 Runtime 内通过构造期身份校验拒绝；跨 Runtime 的自定义工厂共享只能作为禁止的作者契约，不能承诺全局检查。

同一具体实现类型重复注册一律报告配置错误；不以“不同 Descriptor 对象”生成两份相同实现。自动模块注册仅作为发现便利。显式目录是测试隔离、插件组合和运行时配置的权威入口。

自动发现不等于每个实现都应进入每个 World。对具有不同服务/资源配置的世界，应显式选择各自目录。无组件条件的实现会适用于所有 archetype；若其必需外部依赖未配置，整个对应 Graph 构造应失败，不能靠“业务暂时没查询它”掩盖。

显式目录保留调用方顺序。自动目录按程序集完整身份和类型完整名称进行序排序，消除模块初始化顺序对 Many 顺序的影响。无法区分的稳定身份冲突报错，不以装载顺序消歧。

契约 ID 与组件 ID 属于不同空间；ID 不持久化、不作为跨进程或跨版本协议。快照内校验同 ID 不得指向不同类型。第一版可沿用已有稀疏表；无需为了 DI 重构额外设计全局 ID 系统。

新插件注册、资源映射替换或服务配置切换通过创建新 Runtime 生效。已有 Runtime 不进行热更新。可变配置可通过调用方提供的稳定服务对象访问。

## 5. 解析算法

### 5.1 归一化组件条件

对实现 i：

    R(i) = 显式 RequiresComponent ∪ FromComponent 引出的组件需求
    E(i) = 显式 ExcludesComponent

全部按集合处理，重复声明不提高优先程度。R(i) 与 E(i) 有交集是声明错误，不生成永远无法适用的实现。

archetype 组件集合为 S。初始候选满足：

    R(i) ⊆ S 且 E(i) ∩ S = ∅

### 5.2 缺失依赖固定点

从初始候选集合 V 开始，反复执行：

    若 i 的某个必需 FromBehavior 契约在 V 中没有提供者，则从 V 移除 i。

Optional、Many、Service 和 Resource 不参与该排除过程。后两者缺失属于配置或构造错误，不能悄悄改变业务能力集合。

集合只会缩小，因此必然终止。以轮次或工作队列实现，结果不得依赖遍历顺序。循环引用只要每个必需契约都有存活提供者，就不会因为“没有起点”被排除。

### 5.3 胜者选择

候选集合稳定后，对每个契约：

- 无候选：None。
- 有唯一胜者：Unique。
- 仍有并列胜者：Ambiguous。

已用条件包含关系替代历史基线“条件数量”的计分：

    A 比 B 更具体 ⇔
      R(A) ⊇ R(B)，E(A) ⊇ E(B)，且至少一个是严格包含。

先去掉被更具体候选支配的候选，得到极大候选集合；再在该集合内选择最高 BehaviorPriority。最高优先级仍并列则 Ambiguous。

例如：需要 Position + Health 的实现胜过只需要 Position 的实现；需要 Health 与需要 Shield 的两个实现互不可比，必须通过显式 Priority 决定单值胜者。数量更多本身不构成逻辑上更具体。

FromComponent 的隐式需求也参与比较，避免同样的条件仅因写成不同注解而改变选择结果。低具体程度实现不能仅靠高 Priority 越过严格更具体的实现。

Many 保留整个 V 中的提供者，包括单值选择落败的实现。Priority 不定义 Many 的业务执行顺序。

### 5.4 单值依赖验证

胜者选择完成后，检查每一个存活实现的 One 和 Optional 字段：

- One 不应再指向 None；出现时属于解析器不变量失效。
- One 或 Optional 指向 Ambiguous：记录完整依赖位置，计划标记为不可实例化。
- Many 指向 Ambiguous：合法，不标记失败。

不要因为单值依赖有歧义而再次排除消费者。这会改变提供者集合，可能使其他契约由歧义变唯一，并产生顺序相关的结果。

例：A 提供 IA、必需依赖 IB；B 提供 IB、必需依赖 IA；另有 X 提供 IA、Y 提供 IB。先移除 A 或先移除 B 会得到不同结果。正确结果是报告两个单值依赖歧义，而非选择某个移除顺序。

### 5.5 查询语义

| 操作 | None | Unique | Ambiguous |
|---|---|---|---|
| HasUniqueBehavior | false | true | false |
| GetBehavior | 缺失异常 | 返回胜者 | 歧义异常 |
| TryGetBehavior | 返回 false / null | 返回胜者 | 歧义异常 |
| GetBehaviors | 空集合 | 全部提供者 | 全部提供者 |
| ForEach<T> | 跳过该 archetype | 遍历实体 | 在调用业务回调前报告歧义 |

目标业务查询面为：

    TContract GetBehavior<TContract>();
    bool TryGetBehavior<TContract>(out TContract? behavior);
    IReadOnlyList<TContract> GetBehaviors<TContract>();
    bool HasUniqueBehavior<TContract>();

Try 的 false 仅表示 None，并把 out 参数设为 null；Ambiguous 抛出歧义异常。实际签名约束为引用类型业务契约，并按可空分析为成功路径标注非空。整数 ID 重载和底层图查询保留为生成器/高级使用入口，不要求普通调用方操作 ID。现有 checked 整数路径对负数及越界值返回缺失的规则继续保留。

目标为 Lease 增加安全的 TryGetBehavior；公开 GetBehavior 使用清晰的失败结果。生成器装配和已验证循环可使用内部未检查访问，保留热路径。

ForEach 先检查调用开始时的相关 archetype 计划，避免已知计划歧义在部分回调后才被发现。服务工厂失败、实体结构变化或业务回调异常仍可能发生在执行阶段，不能承诺整个遍历事务性回滚。

如果计划因某个存活实现的单值依赖无效，则不创建该 archetype 的整个 Graph。第一版仍构造全部存活实现，不引入按根契约裁剪子图。只存在 Many 使用者的契约歧义不使计划失败。

## 6. 解析计划与模块职责

内部增加一个具体的 BehaviorPlanCompiler，输入冻结的描述符和组件集合，输出只读 BehaviorResolutionPlan。它不接触 World 实体、不调用 Factory、不调用 IServiceProvider，也不创建 Graph。

计划包含：

- 组件匹配和排除结果，包括缺失依赖的原因链。
- 存活实现的稠密顺序。
- 每个契约的 None/Unique/Ambiguous 状态、胜者与完整提供者集合。
- 每个行为字段的已解析目标，以及单值验证错误。
- Service/Resource 注入的声明位置和请求类型，供装配诊断使用。
- 计划是否可以实例化。

ArchetypeBehaviorPool 只管理一个计划和可借用 Graph，不再同时承担筛选规则、诊断构造和对象所有权决策。

BehaviorGraph 根据计划执行生成工厂和注入逻辑。内部解析槽可以预计算；源码生成器继续产生强类型赋值，不使用运行时成员反射来写字段。

行为依赖集合按 Graph 缓存：

- IReadOnlyList<T> 与 IEnumerable<T> 共用只读视图，不暴露可修改的内部数组。
- TI[] 字段得到该字段自己的数组快照，避免一个消费者修改数组后影响其他消费者。
- GetBehaviors 的同契约同 Graph 重复调用复用只读结果。
- 缓存建立发生在装配阶段；单纯移动实体、归还和再次借用不解析服务或重建集合。每个已知契约的生成元数据提供强类型集合创建委托，避免为了构造泛型只读视图而进行运行时成员反射或动态泛型发射。尚未声明的契约查询直接返回对应类型的共享空集合。

计划缓存限定在一个 Runtime 内，不能仅以全局组件签名跨 World 共享绑定信息。无效计划也可缓存诊断，因为配置已经冻结。外部提供器或工厂异常不改变纯解析计划，不缓存为永久的 archetype 不适用结果。

不为上述内部职责新增一组公开的 IResolver、IContainerBackend、IPlanBuilder 接口。

## 7. 构造、循环依赖与初始化

保留生成式字段注入。普通外部服务遵循其容器的构造函数注入；Behavior 的 Graph 内引用采用两阶段装配：

1. 校验计划可实例化，检查可静态检查的资源需求。
2. 创建所有存活行为，先校验结果类型和实例所有权，确认本次接管后才记录到清理列表。拒绝复用实例时不得释放仍属于其他 Graph 的对象。
3. 完成所有行为、服务和资源字段的注入。
4. 建立 Graph 的只读集合缓存。
5. Graph 标记 Ready，才允许发布到池或借用。

第 3、4 步可以交错，但所有注入和集合准备必须在第 5 步之前完成。

构造函数和字段初始化器只能建立本对象局部状态。不得读取当前 Entity、组件值或尚未注入的协作者，也不得在构造中解析其他 Behavior。

A 引用 B、B 引用 A，或 Many 包含自身，在对象连接层面允许；必须由业务逻辑避免无限递归。支持引用环不等于定义初始化调用顺序。

第一版不新增依赖顺序不明的 OnReady、OnRent 或逐实体自动回调。需要有副作用的准备，通过已经构造好的外部服务，或借用后显式的业务入口完成。异步资源由调用方先准备好，再建立 Runtime；DI 装配不阻塞等待异步工厂。

任何装配步骤失败：

- Graph 不进入池，不返回 Lease。
- 工厂或构造函数在抛异常前创建、但未成功交付的对象，由工厂或构造函数自己清理；Runtime 只能清理已经接管的实例。
- 按创建的逆序清理已创建的 Graph 自有行为。
- 清理继续执行，最终同时报告原始错误与清理错误。
- 不释放任何已解析的 Service 或借用的 Resource；它们仍由原所有者负责。
- 预热第 N 个 Graph 失败时，还要清理该次池构造此前成功预热的 Graph，且不能缓存半成品池。
- 下一次显式 Prepare/Borrow 可以重新尝试构造，不进行隐式无限重试。

Graph 构造、装配或清理期间，禁止通过工厂或回调重入同一 Runtime 的 Prepare、Borrow、ForEach 或关闭操作；在修改状态前报告重入错误。正常业务回调中嵌套 Borrow 可以保留，仍受独立 Lease 与 Graph 身份约束。

## 8. 生命周期与释放

### 8.1 作用域策略

默认只有外部服务提供器的作用域和内部 Graph 寿命：

| 对象 | 建议寿命 | 释放方 |
|---|---|---|
| World | 调用方定义的 ECS 世界寿命 | 调用方 |
| 应用级服务 | 应用寿命 | 应用容器 |
| 世界级服务 | Runtime 完整使用期 | 调用方建立的 world scope |
| 行为实例 | Graph 寿命，跨多次借用 | Runtime / Graph |
| 资源值与句柄 | 调用方保证覆盖使用期 | 调用方 |
| 一次业务操作的短期对象 | 显式操作寿命 | 业务操作或专用工厂 |

Runtime 接收一个已建立的 provider，不负责创建 root、world、graph 或 entity scope。world scope 是应用的组织约定，不要求某种容器具有父子 scope 继承能力。

每个实体不创建 DI scope。每次借用不创建 DI scope。archetype 也不对应一个服务容器。

不能直接把 request/frame scope 中的对象长期注入 Graph。短期工作通过外部服务暴露的业务工厂创建并在操作内释放；不要注入裸 provider 后在行为方法中随意查服务。

启用容器自身的作用域验证，但 IServiceProvider 不提供通用的注册寿命反射能力，因此运行库不承诺自动发现全部 captive dependency。

DI 容器可能为释放而长期跟踪 disposable transient。Graph 释放不代表这些服务被释放；频繁扩容时需要考虑外部 scope 的对象累计。普通可共享服务优先按合适的应用或世界作用域注册，短期 disposable 对象采用明确的操作工厂。此项遵循 [Microsoft DI 生命周期指导](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/guidelines)。

### 8.2 Graph 状态

~~~mermaid
stateDiagram-v2
    [*] --> Constructing
    Constructing --> Ready: 全部装配成功
    Constructing --> Faulted: 工厂或注入失败
    Faulted --> Destroyed: 清理自有实例
    Ready --> Leased: 借出
    Leased --> Ready: 归还
    Ready --> Destroyed: Runtime 关闭
    Destroyed --> [*]
~~~

Ready 但尚未绑定实体的 Graph，不允许读取 Entity 或组件值。Borrow(archetype) 得到未绑定 Lease；MoveTo 或 BindChunk 完成绑定后才可访问组件；这些是调用前提，getter 不主动检查。MoveToIndex 只写索引，不完成绑定。归还清除“已绑定”状态；再次借出不会沿用上次实体位置作为有效绑定。

保持实体归属、存活及 archetype 检查。低层 BindChunk/MoveToIndex 仍要求调用方保证合法位置；DI 不赋予结构性修改安全或并行安全。

Lease 不再维护或校验代次；每次借用仅归还一次，任何副本归还后均不得继续使用或再次归还。运行库无法区分同一复用实例上的新旧裸行为引用。禁止跨移动或归还保留行为用于实体访问；即使添加未绑定检查，也不能声称引用逃逸已经被解决。异步业务不得捕获可移动 Behavior 或 ComponentRef 并在 Lease 结束后继续访问；先复制所需输入交给外部异步服务，返回结果后重新借用并验证目标实体。

### 8.3 Runtime 关闭

目标新增 IDisposable / IAsyncDisposable 支持，明确所有权结束：

1. 必须先归还全部 Lease。仍有借用时 Dispose/DisposeAsync 拒绝关闭，报告数量；不等待、不强制取消、不默默泄漏活动 Graph。
2. 关闭前检查释放方式：若存在仅实现 IAsyncDisposable 的行为，同步 Dispose 在改变状态前失败，要求使用 DisposeAsync。
3. 成功开始关闭后，拒绝新的 Prepare、Borrow 和 ForEach。
4. 遍历所有池，按每 Graph 逆创建顺序释放自有行为。同步走 IDisposable；异步优先 IAsyncDisposable，否则 IDisposable。
5. 即使某个清理失败，也尝试其他清理；清空持有关系，标记已关闭，再聚合报告错误。
6. 重复关闭不重复释放。关闭不释放 World、外部 provider、scope 或 Resource。

Graph 自有行为的 Dispose 只释放自己创建的对象，不读取 Entity/组件、不调用注入协作者或释放借来的依赖。循环依赖不产生可依赖的析构拓扑顺序。

Lease.Dispose 仅归还，不调用用户清理钩子。初始池大小仍是预热量，按峰值借用数量保留 Graph，第一版不引入返回时淘汰策略，避免在归还路径上混入任意用户析构。

推荐关闭顺序：归还 Lease → Runtime → world service scope → root provider → World。同步与异步路径都遵守此顺序。

## 9. 接口继承与实现继承

### 9.1 业务接口

保留现有父接口展开与菱形去重。Parent、Child、Diamond 契约映射到同一具体实例；IBehavior 自身不注册为业务能力。

### 9.2 实现类继承的目标规则

实现继承需要生成器支持，不能只扩大 Roslyn 字段扫描后宣称可用。建议作为独立实施阶段，采用以下确定规则：

- 具体实现为 [Behavior] sealed partial class，只有具体实现注册并创建实例。
- [Behavior] abstract partial class 表示实现模板：不创建工厂、不自动注册、不要求自身有业务契约。
- 每层模板生成接收 Binding 的受保护构造函数，以及只处理本层字段的绑定和注入方法。
- 派生层调用基类生成的方法，再处理本层字段；每层只执行一次。
- 模板导出只读的生成元数据，派生 Descriptor 通过组合模板元数据获得基类的条件、契约和依赖。私有基类字段仅由基类方法赋值，不由派生代码直接访问。
- 字段身份使用“声明类型 + 字段名”，允许不同层存在同名字段但不混淆。
- Required/Excluded 条件合并为集合；冲突报错。Priority 使用距具体实现最近的显式声明，未声明为 0。
- 抽象模板之间可继承。禁止从已注册的具体实现派生，避免把模板复用与两个具体实现注册混为一谈。
- 跨程序集模板必须带匹配版本的生成模板元数据与可访问的生成方法；否则生成器明确拒绝，不回退为不完整字段注入。
- 非泛型、顶层类型限制先保留。泛型模板和嵌套实现不在本策略第一版内。

继承复用绑定与依赖声明，组合通过业务契约完成。模板及跨程序集生成契约已实现。

## 10. 诊断、预热与使用入口

目标提供三个互相区分的操作；纯异步自有行为另使用下述 PrepareAsync：

| 操作 | 作用 | 是否构造服务或行为 |
|---|---|---|
| Explain(archetype) | 返回纯计划：匹配、排除、胜者、歧义及原因链 | 否 |
| Prepare(archetype, count) | 验证可实例化并预热实际 Graph | 是 |
| Borrow(entity) | 获取或构造 Graph 并绑定实体 | 池不足时是 |

在设计基线 d293f27 中，Explain、Prepare 和安全的 Lease 查询尚未实现。现 Explain、Prepare/PrepareAsync 和安全 Lease 查询均已实现，证据见实施计划。Explain 返回只读 BehaviorResolutionReport，不暴露内部计划的可执行工厂或可写表。第一版不额外加入通用 RuntimeBuilder。

Prepare(archetype, count) 将当前可用 Graph 数补足至 count，只增加不清空，count 必须非负；活跃借用不计入可用数量。count 为 0 时只完成纯计划与静态资源检查，不能据此宣称服务工厂已验证。

接受 Archetype 的公开高级入口必须确认其仍属于 Runtime.World，不能把组件签名相等当作世界归属相同。由有效 Entity 得到 archetype 的内部热路径可以复用已知归属，避免每次借用扫描世界目录。

实施时补充 PrepareAsync(archetype, count)：涉及仅实现 IAsyncDisposable 的自有行为时，通过异步预热可靠等待失败清理；预热后的 Graph 仍同步借用。此类池耗尽时同步 Borrow 报告需要异步准备，不能隐式阻塞或丢失后台清理异常。同步可清理的 Graph 保留自动扩容。这是满足同步 Lease 与异步清理约束的必要补充，详见实施计划第四节。

不通过预先 GetService 再丢弃结果来“验证服务”，否则 transient 被重复创建，并可能带来副作用。服务缺失只能在实际装配中权威确认；提供器支持的无副作用预检查可作为补充，不能替代实际构造。

诊断至少包含：阶段、实现类型、声明类型/字段、依赖来源、请求类型、archetype 组件签名、候选及排名依据、排除原因链、原始异常。

示例：

    MovementBehavior._position -> IPosition
      archetype: Position, Health
      state: Ambiguous
      candidates:
        GridPositionBehavior: requires Position; priority 0
        AlternatePositionBehavior: requires Position; priority 0

    CombatBehavior._clock -> IClock
      source: Service
      stage: GraphConstruction
      provider result: no registration
      behavior was applicable; this is not an archetype exclusion

服务工厂异常保留为 InnerException，并保留原始调用栈。MissingBehavior、AmbiguousBehavior 和 GraphConstruction 保持不同失败原因。绑定有效性属于调用前提，Entity/组件 getter 不再主动抛 InvalidBinding。

编译期诊断负责注入形状、字段可写性、来源冲突、条件矛盾、保留标记、模板版本和不支持的类型。运行期负责冻结配置冲突、archetype 解析、外部服务和工厂失败。新增诊断 ID 按正式实现统一分配，不在设计稿虚构已发布编号。

不记录服务实例的 ToString 或资源内容。诊断展示结构与身份即可。

## 11. 建议的作者体验

下列依赖声明沿用已有注解；严格资源必需性、只读集合缓存和 Runtime 关闭均已实现。

    public interface IMovement : IBehavior {
        void Move(float seconds);
    }

    [Behavior]
    public sealed partial class MovementBehavior : BehaviorBase, IMovement {
        [FromComponent] private ComponentRef<Position> _position;
        [FromBehavior] private IReadOnlyList<ICollisionRule> _rules;
        [FromBehavior] private IVelocity? _velocity;
        [FromService] private IClock _clock;
        [FromResource] private MovementSettings _settings;

        public void Move(float seconds) {
            // 在有效绑定中访问 ECS 数据。
            // 协作者来自同一 Graph，clock 来自调用方的服务作用域。
        }
    }

组合根只需要描述符目录、已建立的服务提供器、资源映射和 World。无需逐 archetype 手写注册。与外部容器结合时，应用按该容器的约定注册普通服务；[FromService] 不改变容器的重复注册选择规则。

例如 Microsoft DI 单值取最后注册项、IEnumerable<T> 返回注册集合，是该容器的规则。Behavior 的唯一胜者策略由本项目单独定义。[Microsoft 服务注册规则](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/service-registration)。

## 12. 与设计基线的差异

| 项目 | 历史基线 d293f27 | 现行策略 |
|---|---|---|
| 外部服务入口 | IServiceProvider + FromService，已实现 | 保留 |
| Archetype 容器 builder | 没有 | 继续没有 |
| 注册快照 | 成员列表复制，嵌套描述符可变 | 冻结完整元数据；拒绝重复实现 |
| 资源映射 | 保留外部字典引用 | 复制类型到对象的映射 |
| Resource 必需性 | 非空字段缺失仍得默认值 | 非空必需，可空可选 |
| 具体程度 | 显式条件数量，不含注入隐式条件 | 归一化条件包含关系 |
| 单值行为歧义 | 报事件，仍保存某个候选供单值使用 | 状态明确；单值访问和注入失败 |
| ForEach 歧义 | 跳过 | 预检查并报告 |
| Many | 每次非空查询创建数组 | Graph 内只读缓存；数组字段独立快照 |
| 服务/资源声明 | 主要体现在生成赋值中 | 描述符保留字段来源与请求元数据 |
| 初始绑定状态 | 索引默认为 0，没有显式未绑定状态 | 装配与有效实体绑定分离 |
| 实现继承 | 不支持 | 按模板规则独立阶段实现 |
| Runtime 释放 | 不实现确定性释放 | 释放自有行为，借来对象仍归原所有者 |
| 计划诊断 | 主要为歧义事件 | Explain 与可检查的只读计划 |
| 线程与结构变化 | 调用方负责 | 本策略不改变该约束 |

这些差异不能作为“兼容重构”隐藏发布。当前包尚未由仓库证明已发布；若存在外部消费者，采用新的预发布版本和迁移说明，不在同一运行路径长期叠加两套解析策略。

## 13. 分阶段实施

| 阶段 | 交付 | 验收 |
|---|---|---|
| P1 | 完整冻结描述符；服务/资源字段元数据；纯计划编译与 Explain | 不调用工厂也能说明全部行为筛选与依赖；原规则暂保持 |
| P2 | 新具体程度规则、明确三态、单值严格验证和安全查询 | 多实现、Optional、Many、父契约、循环与顺序无关性通过 |
| P3 | 只读集合缓存、装配失败清理、显式未绑定状态 | 查询缓存不可外部篡改；失败没有半成品 Graph 入池 |
| P4 | 严格 Resource 与映射快照 | 可空资源缺失正常；非空缺失报告配置错误；更新映射不影响旧 Runtime |
| P5 | Runtime 同步/异步关闭与所有权清理 | 活动 Lease 拒绝关闭；每个自有实例最多释放一次；借来对象不被释放 |
| P6 | 抽象实现模板与跨程序集生成契约 | 私有继承字段、构造链、绑定链、注入链、条件合并和契约身份通过 |

每阶段只发布一套实际行为，文档标注完成状态。P2、P4 需要明确更新现有行为断言；不删除旧测试来掩盖变化，而是记录规范变化并替换相应期望。

P1 可先提取模块而保留旧排名策略。P2 后才宣称严格 DI 解析生效。P3 后才宣称缓存和失败清理完成。P5 后示例才能使用 using/await using Runtime。P6 后才开放实现继承。

迁移全局测试目录时，需要给只用于服务/资源场景的测试行为设置专用组件条件，或在使用默认目录的测试中提供其全部必需外部依赖。否则严格 Resource 会使无条件资源测试行为污染原本只验证目录快照的 World。这是测试组合根的显式调整，不是把缺失依赖重新改为静默排除。

## 14. 验收矩阵

| 场景 | 预期 |
|---|---|
| 缺必需组件 | 实现排除，有原因 |
| A 必需 B，B 缺组件；C 必需 A | B、A、C 全部排除，原因链完整 |
| A 与 B 相互必需，组件都满足 | 两个实例构造完成后互相注入 |
| 环中某实现缺组件 | 缺失固定点排除相关必需依赖 |
| 两个并列实现，只有 Many 消费者 | 计划有效，Many 包含两者 |
| 同上，存在存活 One 或 Optional 消费者 | 计划不可实例化，报告字段及候选 |
| 改变候选遍历顺序 | 存活集合、胜者和歧义状态不变；Many 顺序只遵守明确的目录顺序 |
| 更具体实现 Priority 更低 | 更具体实现仍胜出 |
| 不可比实现 Priority 不同 | 极大候选中的最高 Priority 胜出 |
| 重复组件条件，或把需求从注解改写为组件注入 | 不因计数或书写形式改变具体程度 |
| 父接口与菱形接口 | 各契约指向同一实例，集合不重复 |
| 重复具体类型注册 | 冻结配置失败 |
| 修改原描述符、嵌套数组或资源字典 | 旧 Runtime 的元数据和映射不变 |
| 缺必需服务/资源 | 构造错误，不把行为标成不适用 |
| 可选服务缺失 / 工厂抛异常 | 前者默认值，后者保留原异常 |
| Scoped 服务注入多个 Graph | 遵循同一外部 scope 的身份共享 |
| 两个 transient 字段；移动和再次借用 | 每字段按提供器解析，移动与再次借用不重建 |
| Many 只读视图与数组字段 | 视图不可改；数组修改不影响其他字段和查询缓存 |
| 构造或清理回调重入同一 Runtime | 状态改变前拒绝；正常业务中的嵌套 Borrow 仍合法 |
| Prepare(count=0) | 无服务工厂调用，不宣称服务已验证 |
| 外部 World 的 Archetype 传入高级入口 | 拒绝，不访问另一个世界的组件数组 |
| 预热部分成功后失败 | 所有已创建自有行为清理；无半成品池缓存 |
| Graph 中途注入失败且清理也失败 | 继续清理，保留原始错误并聚合清理错误 |
| Borrow(archetype) 后未绑定 | IsBound=false；调用方先绑定再读 Entity/组件，不承诺主动异常 |
| Lease 生命周期 | 验证正常归还、池复用、同时借用隔离；默认 Dispose 无操作。副本归还后再用违反调用契约 |
| 活动 Lease 时关闭 Runtime | 拒绝关闭，不偷偷归还或取消 |
| 同步关闭遇到 async-only 行为 | 修改状态前拒绝；异步关闭成功 |
| Runtime 正常或异常关闭 | 自有行为各释放一次；provider/World/Resource 不被释放 |
| 抽象模板有私有注入字段，派生层同名字段 | 每层赋值一次，诊断身份不冲突 |
| 跨程序集模板元数据缺失或版本不匹配 | 生成器明确拒绝 |
| 实际打包消费 | runtime-only 包与独立生成器路径均验证新描述符/赋值契约 |

上述验收已映射到实际实现测试与独立包消费者，见 di-migration.zh-CN.md。采用真实 World、生成行为与真实服务提供器，并保留三 TFM 构建和租借安全回归；net6仅构建/打包，net8/net10执行。

## 15. 设计审计

设计时曾对照基线类型、生成器和66项测试的范围检查，并以小型纯解析模型检验第 5 节的固定点与排名规则。模型覆盖 9 个场景的全部 56 种候选顺序，包括缺失级联、合法引用环、Many/Optional/One 歧义、具体程度先于 Priority、不可比候选及歧义排除的反例，全部通过。其检查脚本与结果保存在本地 /tmp/arch-behaviors-di-design/。模型检查已由实际 C# 实现、162项测试及包消费验证补充。

设计提交 98b6a3d 仅修改文档。后续实现已由用户授权；执行阶段按第 13、14 节及实施计划逐项验证。

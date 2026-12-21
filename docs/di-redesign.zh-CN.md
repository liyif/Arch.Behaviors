# Arch.Behaviors DI 重新设计：稳定解析、局部失败与显式恢复

日期：2026-10-16。实现基线：`2358fbc`，0.3.0-alpha4，现有测试 162 项。

**状态：alpha5 已实现并通过验收。** 本文是本轮实现规范；实际验证记录见 [重新设计实施记录](di-redesign-implementation.zh-CN.md)。alpha4 实现和历史验收见 [原策略](di-strategy.zh-CN.md)、[实施计划](di-implementation-plan.zh-CN.md)。本轮根据用户“做吧”的指令实施。

## 1. 要解决的问题和最终选择

目前，一个适用实现的 One/Optional 歧义、必需资源缺失、服务解析异常或构造异常，都可能阻止整个 Graph 创建。在游戏中，一个可选效果实现出错，不应顺带使移动、战斗等独立能力消失。

重新设计保留每 archetype 一个计划、一个池；每个 Graph 装配该计划中的全部可用实现，并发布引用完整的健康子集。故障只沿强依赖传播。Optional 和普通 Many 接受降级；严格查询和启动验收由调用方显式选择。

| 决策 | 约定 |
|---|---|
| 装配范围 | archetype 全量适用实现；不引入 Root、Request、根闭包和按根划分的池 |
| 单值解析 | 在纯计划中选定；本次装配失败后不重新选举、不自动回退 |
| 强依赖 | One；显式 RequireAll 的 Many |
| 弱依赖 | Optional；默认 Many；可空 Service/Resource |
| Graph 发布 | 所有发布对象的强依赖均存在，所有 Behavior 字段均完成最终赋值 |
| 失败隔离 | 实现故障产生不可用节点；只淘汰其强依赖消费者 |
| 池内一致性 | 同一计划、不同 Graph 可以有不同健康集合；报告和借用逻辑必须承认这一点 |
| 重试 | 查询、绑定和归还不重试；新建或显式 Repair 才开启新尝试 |
| 外部 DI | 继续接受 IServiceProvider；调用方选择成熟容器，运行库不创建每 archetype 的 builder |
| 生命周期 | 行为归 Runtime；World、服务提供器、scope、服务及资源归调用方 |

一个 Graph 的 Ready 表示“发布对象已经可安全协作”，Health 则描述 Complete 或 Degraded。Ready 的 Graph 可以降级；不能把这两个概念合成一个成功位。

## 2. 领域含义和基本不变量

Behavior 是有身份、有实现继承、有协作引用的对象；它通过 Binding 访问当前 ECS 位置。Contract 是 IBehavior 派生的业务接口，可以由多个实现提供。抽象 Behavior 模板承载共享状态、组件约束和注入字段，具体 sealed 类型提供可注册实现。

对象协作允许循环引用。构造函数不能读取未完成的 Behavior 引用，不能读取尚未绑定的实体或组件；循环通过“先创建，后连接”解决。Behavior 对象池复用不等于实体对象生命周期：普通实例字段跨实体租借保留，实体状态应存放在组件中。

不变量：

1. Runtime 冻结目录、声明和资源映射；计划不执行用户工厂、服务解析或事件。
2. 一个 archetype 只有一个计划和一个池；一个 Graph 内一个具体实现最多一个实例。
3. 同一实例提供的多个 Contract 和父接口共享身份；不同 Graph 不共享其拥有的 Behavior 实例。
4. 计划中的单值绑定不可因构造成功率、池状态或查询先后改变。
5. 发布集合对所有强边封闭；发布集合之外的实例不会出现在任何已发布 Behavior 字段或查询缓存中。
6. Graph 发布后，健康集合、Behavior 引用、外部依赖和诊断快照保持稳定，直到销毁。
7. 没有消费者的健康实现仍可被公开查询。不能按“是否被引用”清除这些实现。
8. 所有权规则和公开 Entity 入口的身份验证继续有效。2026-10-23 性能契约调整：Lease 不再维护/验证代次；活动 Lease、绑定后访问和归还后不再使用均为调用方前提，见 [检查精简记录](hot-path-contract.zh-CN.md)。

## 3. 四种来源和故障语义

| 字段声明 | 基数/要求 | 没有结果 | 结果失效或解析出错 |
|---|---|---|---|
| FromComponent + ComponentRef<T> | 组件约束 | 实现不适用 | 绑定协议错误属于操作错误 |
| FromBehavior + T | One，强 | 结构分析排除消费者 | 已选提供者不可用：消费者不可用；歧义：消费者静态阻塞 |
| FromBehavior + T? | Optional，弱 | null，正常 | 已选提供者不可用或歧义：null，附诊断 |
| FromBehavior + IReadOnlyList<T>/IEnumerable<T>/T[] | Many，弱 | 非 null 空集合，正常 | 只包含健康提供者；记录缺项原因 |
| FromBehavior(RequireAll = true) + 集合 | Many，强 | 非 null 空集合，正常 | 任一计划提供者不可用：消费者不可用 |
| FromService + 非可空 T | 必需外部依赖 | 消费者不可用 | provider 异常/错误类型：消费者不可用 |
| FromService + 可空 T | 可选外部依赖 | 默认值，正常 | provider 异常/错误类型：默认值，附诊断 |
| FromResource + 非可空 T | 必需资源 | 消费者静态不可用 | 无效资源映射在 Runtime 冻结时拒绝 |
| FromResource + 可空 T | 可选资源 | 默认值，正常 | 无效资源映射在 Runtime 冻结时拒绝 |

RequireAll 是新增的显式选项，只允许用于 FromBehavior 集合，其他形状报生成器诊断。不添加 MinCount、隐式 fallback、每字段重试策略。RequireAll 的范围是经过结构过滤后的计划提供者，表示“这些实现全部可用”，不要求被组件条件排除的实现存在；空集合满足全部条件。业务需要至少一个结果时应声明 One 或显式检查集合。

nullable 外层集合仍为 Many，始终赋非 null 集合。行为集合形状与外部服务集合语义保持分离：FromService 的 IEnumerable<T> 仍按精确 CLR 服务类型交给 provider，运行库不拆解其元素。

可空外部依赖的异常降级是对现有语义的显式修改。缺失是正常情况，抛错是可观测故障；两者都可注入默认值，但报告必须区分。OperationCanceledException、内存耗尽及运行库协议错误不按普通可选故障吞掉。

## 4. 纯计划：先确定意义，再处理运行结果

### 4.1 结构候选集合

从被冻结目录中筛选满足 RequiresComponent/ExcludesComponent 的实现，得到 C。然后反复移除“某个 One 契约没有任何剩余提供者”的实现，直到集合不再变化，得到 V。

这里检查的是提供者存在性，尚不做单值胜出选择。该阶段从 C 只减不增，求出满足正向必需依赖的最大可行集合。无外部缺口的 A One B / B One A 循环合法，两个节点都保留。组件不适用和这种依赖缺失属于结构排除，Explain 中可见，一般不把它们当运行故障。

### 4.2 冻结绑定选择

在 V 上沿用已有的 required/excluded 组件集合支配关系及 frontier priority 规则。每个契约冻结一个单值状态：None、Unique(selected implementation)、Ambiguous(candidate identities)。同时冻结 Many 的完整提供者列表，包含单值竞争中没有胜出的实现。

顺序采用冻结目录的声明顺序；自动目录沿用现有按程序集完整名和类型完整名排序的规则，避免加载顺序改变结果；显式目录保留调用方顺序。Many 不因健康状态重新排序。

One 歧义把消费者标为静态阻塞。Optional 歧义将该字段计划为 null，并记录问题。契约本身存在歧义不自动淘汰其所有提供者；它们可能提供其他契约，也可能被 Many 查询。

### 4.3 冻结强依赖图

对每个 v ∈ V 建立 consumer → provider 的强边 H：

- One 唯一绑定产生一条边。
- RequireAll Many 对列表中的每个提供者产生一条边。
- Optional 和普通 Many 不产生强边。

One 歧义、必需资源缺失等形成初始不可用种子 F_static。即使提供者因这些种子不可用，也不重新执行单值选择。候选身份和不可用原因都保留，供诊断使用。

不需要对所有依赖做 SCC 事务化。强循环天然一起传播故障；弱循环不应被强行捆为一个故障单元。

## 5. 失败不动点和 Behavior 闭包

这里的闭包是 **发布集合对强依赖封闭**，不增加用户可见的根请求模型。

给定某次尝试产生的失败种子 F，包括 F_static 及实际构造/必需外部依赖故障，计算：

```text
U₀     = F
Uₙ₊₁  = Uₙ ∪ { v ∈ V | 存在 (v → u) ∈ H，且 u ∈ Uₙ }
Ready  = V \ U*
```

U 只增不减，最多新增 |V| 个节点，因此一定终止。它是包含 F 的最小强依赖反向闭包；Ready 是避开 F 的最大强依赖封闭子集。同一 H 和 F 下结果唯一，不依赖队列处理顺序。实现使用反向邻接表加工作队列，时间 O(|V| + |H|)，不反复扫描全部对象。

保证针对固定失败种子成立。用户工厂和服务的外部副作用可能改变后续尝试的失败种子，运行库不承诺这些用户代码任意重排都等价。实际执行采用固定描述符/字段顺序。

可空字段是否为 null、Many 的长度以及业务回调的判断，不反向参与可用性求解。本轮不允许“缺少某 Behavior 时启用另一个 Behavior”这类负依赖规则。组件排除条件可保留，因为 archetype 的组件签名在计划中固定。

### 5.1 典型结果

| 声明和故障 | 最终结果 |
|---|---|
| A Many B，B 构造失败 | A 存活，其集合不含 B |
| A Many B，B One A；B 失败 | A 存活；弱环不会把 A 拖下去 |
| A Many B，B One A；A 失败 | B 随强依赖失效 |
| A Optional B，B 失败 | A 存活，字段为 null |
| A One B，B One A；无故障 | 二者存活，并在创建完成后互相引用 |
| A One B，B One A；任一失败 | 二者不可用；独立节点继续存活 |
| A RequireAll Many B/C，C 失败 | A 不可用，B 可以独立存活 |
| B 单值胜出但失败，较低优先级 C 健康 | 单值 Unavailable；Many 仍可包含 C，不把 C 提升为胜出者 |
| 某消费者失败，其健康依赖无人再使用 | 健康依赖继续提供公开查询 |

### 5.2 歧义循环不会反复复活

设 A 提供 IA 并 One IB，B 提供 IB 并 One IA，另有 X 提供 IA、Y 提供 IB，且每个单值选择均为平局。A/B 的 One 存在歧义，因此二者静态阻塞；X/Y 可以健康存在。

此时 GetBehaviors<IA>() 可返回 X，但 GetBehavior<IA>() 仍是 Ambiguous。移除 A 后不重新把 X 判为唯一，再复活 B，再恢复 A。用户需通过组件约束、优先级或契约设计消除这种歧义。

## 6. 装配流程：完整引用发布，局部失败隔离

### 6.1 与原有实现对照

这里必须区分**依赖计划解析**、**外部对象解析**和**Behavior 引用连接**。依赖计划一定先于实例创建，不能把整个过程说成“先创建实例再解析依赖”。

当前源码的实际顺序：

1. BehaviorPlanCompiler.Compile 先按组件条件过滤，再用 One 提供者存在性求不动点，最后产生 Sparse/SparseUnique/SparseList 与报告。
2. ArchetypeBehaviorPool 在任何 Graph 工厂之前拒绝 CanInstantiate=false，并校验必需资源。
3. BehaviorGraph.Construct 调用所有存活 descriptor.Factory(Binding)，验证并接管实例。
4. BuildCollections 创建集合，然后 InjectDependencies 执行字段赋值。
5. 生成的 InjectDependencies 在每个声明层依次处理 Behavior、Service、Resource，模板基类先执行。

完整 DI 改造前的 d293f27 也是先由池确定 Survivors/Sparse，再在 Graph 中批量 Factory，最后批量 InjectDependencies。新设计沿用原有“计划先行、对象后建、引用后连”的骨架。

需要修改的是：池的全局不可构造门禁、构造失败的全图回滚粒度，以及混在同一生成方法中的外部解析和引用连接。原有结构并不缺少先期解析，不能为了重设计重复发明这一层。

生成构造函数目前仅为 `Behavior(BehaviorBindingContext ctx) : base(ctx) { }`，不提供用户的服务构造函数注入。因此 Service/Resource 在实例创建之后赋字段，是现有字段注入协议的选择。只有循环 Behavior 引用需要等目标对象创建后才能连接；外部服务本身没有必须后置的约束。

本轮继续使用字段注入，保留外部解析在构造后的顺序，避免另引入一套外部依赖暂存包和构造参数协议；必需资源仍提前静态检查。将来若明确支持服务构造函数注入，应设计“外部依赖先取值 → 构造对象 → 连接循环 Behavior 引用”的独立迁移，不能在本提案中含糊承诺。

### 6.2 拟议阶段

| 阶段 | 执行内容 | 可执行用户代码 |
|---|---|---|
| 0. Preflight | 读取计划、静态资源结果，传播 F_static；检查同步/异步能力 | 无 |
| 1. Construct | 按冻结顺序创建静态可用实现，验证类型、Binding、实例所有权；收集种子后传播 | 工厂/构造函数 |
| 2. ResolveExternal | 对仍可用的已创建对象解析 Service、赋 Resource；收集种子后传播 | IServiceProvider |
| 3. Stabilize | 得到最终 Ready；逆创建顺序清理已拥有但不可用对象 | Dispose/DisposeAsync |
| 4. Connect | 创建健康集合缓存，赋 One/Optional/Many，执行生成的模板链 | 仅生成的直接字段赋值 |
| 5. Publish | 冻结健康状态与报告，将 Graph 加入可借用池 | 发布后通知观察者 |
| 6. Bind/Use | Lease 绑定组件位置，执行业务方法 | 业务代码 |

每个阶段结束后才传播本阶段收集的故障。静态不可用对象不调用工厂；阶段 1 中其他工厂继续尝试，不因前一个工厂失败跳过独立对象。阶段 2 不再解析已经因强依赖失败而淘汰的对象。每个外部字段每次尝试最多解析一次；某对象的必需外部字段失败后，可停止该对象剩余外部字段的解析。

阶段 4 不能调用用户属性 setter 或任意 OnReady 回调，也不能再次调用 provider。字段的最终内容从 Ready 和冻结绑定直接计算，循环只需要对象引用已经创建，无需按依赖拓扑构造。

生成器将现有 InjectDependencies 拆为 ResolveExternalDependencies 和 ConnectBehaviors；构造、BindComponents 继续独立。每个抽象模板的各阶段调用其直接基类一次，私有继承字段仍由所在声明层赋值。具体方法名属实现细节，不增加公共可替换容器接口。

如果阶段 4 出现缓存类型错配、生成协议不兼容等错误，应撤销本次 Graph，清理全部已拥有对象。不能发布字段只连接了一半的对象。这类内部故障与“某个可选服务工厂失败”有不同的处理层级。

## 7. 所有权与清理

工厂返回值只有通过精确具体类型、当前 Binding 和未被其他 Graph 拥有的实例检查，才被 Runtime 接管。null、错误类型和重复实例形成该实现的构造故障；未接管对象仍归工厂负责，不能擅自 Dispose 可能属于另一个 Graph 的实例。

已接管的每个对象在每次生命周期中最多执行一次清理尝试。失败后释放运行库持有的所有权记录和引用；继续清理其他对象。清理异常记入报告，不让一个被隔离实现的 Dispose 异常阻止健康子集发布，但这不保证其外部资源已经释放。

行为的清理方法必须容忍部分初始化：构造成功并不代表所有外部字段或 Behavior 字段已经赋值。生成文档与样例明确这项作者契约，不引入失败后再执行业务初始化的补救钩子。

取消或基础设施故障导致整个新 Graph 撤销时，原始错误和清理错误均保留；原始取消语义不能被清理异常覆盖。池内已存在 Graph 不受本次失败影响。

同步操作在工厂执行前检查静态可用计划是否可能拥有仅支持异步清理的类型；需要时返回 AsyncPreparationRequired，由 PrepareAsync 创建。不能先创建对象再发现同步路径无法安全撤销，也不把异步能力要求当作某个插件故障来降级。完成预热的 Graph 可以同步借还。

Runtime 关闭仍拒绝活动 Lease；同步关闭拒绝实际拥有的 async-only Graph。异步清理优先 IAsyncDisposable。World、资源、服务及 provider/scope 始终由调用方释放。

## 8. 查询：计划身份与实例健康分开

新增统一状态 BehaviorAvailability：

| 计划状态 | 本 Graph 状态 | 查询状态 |
|---|---|---|
| None | 无对象 | Missing |
| Ambiguous | 任意健康提供者数量 | Ambiguous |
| Unique | 已选对象不在 Ready | Unavailable |
| Unique | 已选对象在 Ready | Ready |

Missing 表示没有结构适用候选；Unavailable 表示候选已确定，但它或它的强依赖失败。Ambiguous 不会因为只剩一个健康实现变成 Ready。

公开入口集中于现有 Runtime/Lease 和只读结果：

```csharp
lease.GetBehaviorStatus<IMovement>();       // 不解析服务，不构造对象
lease.TryGetBehavior<IMovement>(out var m); // 仅 Ready 为 true
lease.GetBehavior<IMovement>();             // 非 Ready 给出具体领域错误
lease.GetBehaviors<IEffect>();              // 全部健康提供者，稳定顺序
lease.Report;                              // 本 Graph 的不可变装配报告
```

上面接口已在 alpha5 实现。TryGetBehavior 对 Missing/Ambiguous/Unavailable 都返回 false/null，这是显式破坏性修改；需要区分原因时查询状态或报告。失效 Lease、错误 World、已关闭 Runtime 仍抛程序使用错误。原始整数 ID 查询保留现有 unsigned 范围检查，负数/未知 ID 视为 Missing；元数据中的非法 ID 则在配置冻结时拒绝。

GetBehaviors 返回按计划顺序过滤后的只读缓存，不能为空引用。每个数组字段取得独立快照；不同字段不能通过数组修改影响缓存或其他对象。Graph.Behaviors 只暴露 Ready 实例，不泄露内部含空槽的创建数组。

Graph/Lease 的 HasUniqueBehavior 改为“唯一绑定且对象 Ready”。池只掌握候选计划时使用 HasUniqueCandidate，避免把静态唯一性误称为实例可用性。任何查询、MoveTo、租借归还都不触发 provider 或健康状态重算。

## 9. 池和游戏遍历

### 9.1 普通借用与能力借用

Borrow(entity/archetype) 借出一个已发布 Graph，允许 Degraded；调用方通过 TryGetBehavior 或 Many 使用其中的能力。池为空时，保留同步可清理计划的按需扩容；异步计划必须预热。

增加 Borrow<TContract>/TryBorrow<TContract>，含义是借出的 Graph 必须已经有该单值 Ready。仍装配同一个全量计划、使用同一个池；TContract 不改变候选集合和池身份。TryBorrow 用 out BehaviorLease 返回结果，失败时 Lease 为 default，另提供精简的失败原因。

池查找具有该能力的空闲 Graph，必要时扫描空闲队列，不分裂为按能力的对象池。没有匹配项时区分：结构缺失、歧义、观察到的不可用、匹配实例正在借用、需要异步预热。不可根据某一个失败 Graph 推断整个契约永远不可用。

若尚有空闲 Graph 但均无该能力，不在每次 TryBorrow 中重新构造；返回本次不可借原因，调用方在维护时显式 Prepare/Repair。全部实例已被租出时按正常容量扩容规则处理。这避免“坏插件每帧自动重试”，也明确了有空闲降级 Graph 时能力借用不会隐式扩容。

### 9.2 ForEach<TContract>

ForEach 为每个相关 archetype 选择具有 TContract Ready 的空闲 Graph，再绑定和遍历实体；没有可用实例的 archetype 跳过。返回遍历报告，包含已处理实体数、跳过的 archetype 和原因。Missing 一般是正常不参与，Ambiguous/Unavailable 应可观测。

不再用池的静态唯一位或全 Graph 的 CanInstantiate 预先拒绝整个批次，也不能因为该 Graph 中另一个无关契约失败而跳过 TContract。

用户回调抛异常时仍默认传播，并可靠归还 Lease。是否逐实体捕获并继续，由游戏的执行调度层显式负责；该层应记录实体、操作和异常。业务异常不会永久淘汰池内 Behavior，也不触发 DI 重试。

### 9.3 不同 Graph 健康不同的含义

外部 transient 服务、工厂和环境状态可能使同池 G1 有 ICombat，G2 没有。Runtime 不承诺池内能力完全一致。能力借用保证当前 Lease；普通借用只保证所借 Graph 的引用完整性。确定性游戏应在启动时准备实例、显式验收所需能力，并使用稳定外部配置。

初始池大小继续是预热数量而非上限。报告和缓存按 Graph 保存；池可维护可用能力计数加速查找，但不得用一个池级别的故障位污染全部实例。暂不添加线程安全、每实体容器 scope 或 per-Behavior lifetime。

## 10. Prepare、验收和恢复

### 10.1 Prepare / PrepareAsync

Prepare(count) 继续按空闲数量补足池；返回 PreparationReport，描述本次创建 Graph、所观察的空闲 Graph 健康、静态问题和清理错误。普通实现失败形成可发布的 Degraded Graph，不撤销其他成功装配。

新 Graph 在整个准备批次完成前暂存；基础设施故障或取消导致本批新增对象全部撤销，原池不变。可以降级的节点故障不属于批次撤销条件。同步路径是否允许执行先由异步能力 preflight 决定。

Prepare(0) 不调用工厂/provider，完成计划和资源静态预检。报告明确区分静态结论、已有实例观察和本次实际构造；没有实例时不能宣称外部服务已验证。

严格启动验收是报告上的显式操作，例如要求所观察的每个空闲 Graph 都具有 IMovement，或要求没有装配故障。验收零个 Graph 时必须返回“未观察”，不能空集通过就宣称能力可用。验收发生在准备之后，失败不会暗中销毁已经发布的健康对象；关闭由应用决定。

### 10.2 RepairAsync(archetype)

新增显式维护操作，只在 Runtime 没有活动 Lease 时允许执行，并阻止同 Runtime 的重入。首版仅提供异步入口，覆盖所有清理能力，减少恢复接口和退休队列复杂度。

操作步骤：

1. 选取有动态可重试问题的空闲 Graph；健康 Graph 不动，纯静态歧义/资源缺失不盲目重试。
2. 为每个待修复 Graph 使用相同计划独立创建完整候选 Graph，旧对象保持可用。
3. 比较候选和旧对象。只有不削弱已可用实现/可选外部字段、且确有改善时接受替换。
4. 全部候选处理完成后，在同一个池中提交替换；未改善候选清理，未替换旧 Graph 保留。
5. 清理已被替换的旧 Graph，返回替换、保留、失败和清理报告。

提交前的取消/基础设施故障清理候选并保留全部旧 Graph。提交后清理失败仅报告，不能回滚到已执行 Dispose 的旧对象；报告标明是否已经提交。

形式化的接受条件：

```text
Ready(old) ⊆ Ready(candidate)
ResolvedOptionalExternalFields(old) ⊆ ResolvedOptionalExternalFields(candidate)
且以上至少一项为真包含
```

可选字段成功位按实现身份及字段声明身份记录；是否已提供由解析结果及类型检查决定，不能凭值类型的 default 值判断缺失。Provider 返回合法的 0/false 仍为成功。可选字段从异常变为正常缺失，可以作为诊断改善记入报告，但单独这点不触发对象替换。

该条件允许部分恢复，又不以“错误数量减少”代替能力判断。候选无需 Complete 才能接受；旧 Graph 缺 A/B、新 Graph 补回 A 且没有丢失原有能力，可以替换。相同集合但完全不同的外部对象不保证业务质量更好，因此不自动替换。

整个 Graph 被替换，普通 Behavior 实例状态随之重置。持久状态应在 ECS/外部服务中；即使候选满足集合条件，用户代码的外部副作用也无法回滚。冻结资源缺失、静态歧义或配置改变需要新建 Runtime，不提供悄悄修改旧计划的热更新。

## 11. 报告、错误和观察

### 11.1 两类主报告

Explain(archetype) 返回纯解析报告：组件过滤、结构依赖排除、候选选择、歧义、强边和静态阻塞。它不创建池和对象，不保证服务可解析。

Graph 装配报告记录本次尝试：实现状态、字段降级、根故障、直接阻塞关系、阶段、原始异常、清理问题和最终契约状态。失败链使用节点/边引用表示，不复制所有传播路径，避免循环和指数级文本。详细文本按需格式化。

Preparation/Repair/Iteration 报告汇总实际操作，不把“没尝试过”显示为“成功”。报告不可变，不保留可操作的 Behavior 实例；异常本身可能持有用户对象，调用方应按需保留报告。

Complete 表示没有装配故障、静态阻塞或字段降级；正常结构排除、可选缺失、空 Many 不降低健康。Degraded 包括故障、歧义导致的字段降级、受故障影响的缺项及清理异常。全体候选失败可发布空 Degraded Graph；原本无适用候选则为空 Complete Graph。

### 11.2 故障分层

| 故障 | 默认处理 |
|---|---|
| 目录 ID 冲突、重复实现、不兼容元数据、错误资源映射 | Runtime 配置冻结失败 |
| One 歧义 | 局部静态阻塞，沿强边传播 |
| 工厂异常/无效返回、必需服务失败、必需资源缺失 | 局部不可用，沿强边传播 |
| Optional 歧义/提供者失败、普通 Many 缺项、可选服务异常 | 字段降级，消费者保留 |
| 被淘汰对象清理失败 | 继续清理，记录问题，允许健康子集发布 |
| 生成连接协议损坏、缓存类型错误 | 撤销本次新 Graph/准备批次 |
| 取消、进程资源耗尽 | 操作级传播，尽力清理；不伪装为插件缺失 |
| 用户 Apply/Tick/遍历回调异常 | 业务执行层处理，DI 健康不自动变化 |
| 错误 World、失效 Lease、非法元数据 ID、重入 | 立即报使用错误 |

保留原始异常和实现/字段上下文，不把所有错误改成一句“Graph 不可构造”。插件目录本身损坏若需隔离，应由应用加载器在交给 Runtime 前验证并排除；DI 不应容忍冲突身份。

通知应基于装配/修复结果发出，不在每次 TryGet 中重复记录。诊断观察者的普通异常隔离并计入操作通知错误，不撤销已发布 Graph；取消等操作级信号仍有明确处理。观察回调不能在尚未发布的对象上执行，也不能重入装配。原 PoolExhausted/歧义事件需要迁移到这套发布后通知规则。

## 12. 实现组织与版本迁移

内部保持三个主要职责：BehaviorPlanCompiler 产生不可变计划；Graph 装配器执行阶段和故障传播；Runtime/ArchetypeBehaviorPool 管理发布、借还及维护。反向边、失败位图、字段成功位和装配暂存对象均为内部结构，不导出公共 Resolver、ContainerBackend、ClosureBuilder 等扩展接口。

外部 provider 是已有的真实可替换入口。Microsoft DI、Autofac 或其他容器由调用方在应用组合入口构建一次，传入 IServiceProvider；高级 scope 生命周期也由调用方管理。Arch.Behaviors 负责 ECS 适用性、循环行为引用和池化，不让容器接管这些职责。

| 现状 | 新设计 |
|---|---|
| One/Optional 歧义导致全局 CanInstantiate=false | One 局部阻塞，Optional 降级；契约状态保留歧义 |
| 任一构造/必需外部依赖失败，整个 Graph 撤销 | 实现故障传播，健康子集发布 |
| InjectDependencies 混合 Behavior 与外部注入 | 分离外部解析和最终 Behavior 连接 |
| Resource 缺失在全计划前置抛错 | 每实现静态阻塞并传播 |
| nullable service provider 异常仍传播 | 默认值加故障报告 |
| TryGet 在歧义时抛错 | 对领域非 Ready 返回 false；状态入口给出原因 |
| Many 是全部存活计划提供者 | 是本 Graph 的健康计划提供者 |
| 池、Graph、Lease 共用静态唯一性 | 候选唯一性和实例 Ready 分开 |
| ForEach 全局严格预检 | 能力借用、局部跳过、返回报告 |
| Prepare 只成功或抛错 | 返回准备报告，支持显式严格验收 |
| 没有显式恢复 | 无活动 Lease 的 RepairAsync，整 Graph 替换 |

构造期间的 Binding 服务/资源解析方法收束为生成装配协议可调用的入口；业务方法不再通过它偷偷重新解析依赖。业务需要动态服务时应显式注入其业务工厂/访问器，动态结果不计入 DI 的构造保证。这是拟议破坏性修改，需要检查手写 descriptor 用户并给出迁移说明。

生成协议需升级：拟使用 descriptor schema 5、template schema 2，发布时确认未被其他变更占用。旧生成物必须清晰报版本不兼容，不能混用新阶段与旧 InjectDependencies。跨程序集模板、手写 descriptor、包消费者和 analyzer 全部重建。包版本进入下一预发布版本，不把语义改变伪装成兼容补丁。

AGENTS、原策略、集成说明、迁移指南、示例和原有严格测试，在实现相应切片时同步更新。历史文件保留 alpha4 验收并明确标注；当前规则写入 README、AGENTS 和迁移指南。

## 13. 验收矩阵

| 场景 | 必须证明 |
|---|---|
| 一个 Many 元素的构造失败 | 消费者及其他元素仍可用；顺序不变；报告定位故障 |
| One 链、强环、自依赖、RequireAll | 正确传播且无悬空引用；无故障环可创建 |
| 弱环/混合环 | 不把软边加入失效闭包 |
| 单值胜出者失败 | 不提升落选者；TryGet=false；Many 保留健康落选者 |
| 歧义环 | 不重排、不复活；纯 Explain 不调用工厂 |
| 健康孤立实现 | 消费者失败后依然可公开查询 |
| 可选服务缺失/抛错/错误类型/合法默认值 | 缺失正常，异常可诊断，成功位不靠值是否等于 default |
| 必需资源缺失 | 不调用被静态阻塞对象的工厂，不影响独立实现 |
| 模板继承/跨程序集私有字段 | 每阶段各声明层一次；不因拆阶段漏注入或重复 provider 调用 |
| 部分初始化/Dispose 异常/重复实例返回 | 所有权正确、清理至多尝试一次、独立对象可发布 |
| 池内 G1 Ready / G2 不可用 | 能力借用选 G1；普通借用报告真实健康；忙与失败区分 |
| 多 archetype ForEach | 无关故障不阻止健康回调；业务异常可靠归还 Lease |
| Prepare(0)/零实例验收 | 不调用用户代码，不把未观察服务视为已验证 |
| 批次基础设施失败/取消 | 新增 Graph 回滚，原池保持，原始错误不丢失 |
| Repair 部分改善/能力退化 | 前者可替换，后者保留旧对象；活动 Lease 时拒绝维护 |
| Repair 提交后清理失败 | 新 Graph 仍可借，不尝试复活已清理旧对象 |
| async-only 类型 | 同步路径提前拒绝，异步失败能完整清理 |
| 查询/移动/归还 | 无工厂/provider 调用，无引用重连接，无隐式恢复 |
| 包与目标框架 | net6/net8/net10 运行库、netstandard2 生成器及真实 PackageReference 消费者 |

## 14. 实施切片

1. **计划与不动点。** 引入冻结绑定、强边和静态阻塞；以公开 Explain/查询场景验证强弱环、歧义和顺序。保持工厂零执行。
2. **生成协议。** 增加 RequireAll 诊断、分离外部解析/行为连接、升级两类 schema，先贯通模板继承与包消费者。
3. **局部装配。** 实现节点失败、外部依赖成功位、最终缓存和报告；验证所有权、部分初始化和清理。
4. **查询与池。** 接通 Ready 状态、TryGet、能力借用、池内差异、ForEach 局部跳过；删除旧全局 CanInstantiate 门禁。
5. **准备与恢复。** 报告式 Prepare、显式严格验收、事务式 RepairAsync；验证取消和提交后的清理。
6. **迁移和游戏示例。** 演示故障效果插件不影响移动、显式恢复、业务调度异常处理；更新文档，完成全套构建/测试/示例/打包/独立消费验收。

每个切片保留可运行的纵向路径，不先堆叠未使用的公共抽象。新行为对应新的验收场景；现有 162 项测试是基线，不能被当作新语义已经验证的证据。

## 15. 设计验证范围

本提案另以有限图模型验证两阶段固定点、强边失败传播、处理顺序无关、失败种子单调性、健康集合封闭性，以及冻结选择和恢复接受条件。2026-10-16 验证通过 102,902 条断言，覆盖不超过三个节点的全部 530 张有向强依赖图（包含自环）、4,164 个失败种子场景、24,708 个队列处理顺序场景和 5,832 个结构候选场景。

这些是设计模型验证，不是新增运行库测试；不能替代生成器、对象生命周期或 .NET 集成测试。原实现核对范围包括当前 PlanCompiler、Graph、Pool、Lifetime、生成构造函数及 DependencyInjectionEmitter，并对照 d293f27 的 Graph。

完整设计的关键保证是：适用性和单值意义先固定，故障只沿强边扩散，发布前一次性完成引用连接，恢复在下一次明确尝试中进行。业务调用因此能看到稳定、可诊断的健康子集。

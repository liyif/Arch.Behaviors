# 行为解析、局部失败与显式恢复

本文的 One 和 Optional 表格以普通接口字段为例。泛型字段的类型约束与缺失值规则见[struct Behavior 与泛型依赖特化](generic-behaviors.zh-CN.md)。每个 Runtime 独立管理自己的目录快照、计划和池。注册方式和服务作用域见[分组与 DI](di-groups.zh-CN.md)。

## 1. 装配与失败隔离

每个 Archetype 对应一个计划和一个池。每个 Graph 按计划装配全部可用实现。某个效果构造失败时，依赖它的必需消费者也会失效，独立的移动和战斗能力仍可用。

| 决策 | 约定 |
|---|---|
| 装配范围 | archetype 全量适用实现；不引入 Root、Request、根闭包和按根划分的池 |
| 单值解析 | 在纯计划中选定；本次装配失败后不重新选举、不自动回退 |
| 强依赖 | One、显式 RequireAll 的 Many、闭合为不可空值的泛型 Optional |
| 弱依赖 | 可表示缺失的 Optional、默认 Many、可空 Service/Resource |
| Graph 发布 | 所有发布对象的强依赖均存在，所有 Behavior 字段均完成最终赋值 |
| 失败隔离 | 实现故障产生不可用节点；只淘汰其强依赖消费者 |
| 池内一致性 | 同一计划、不同 Graph 可以有不同健康集合；报告和借用逻辑必须承认这一点 |
| 重试 | 查询、绑定和归还不重试；新建或显式 Repair 才开启新尝试 |
| 外部 DI | 继续接受 IServiceProvider；调用方选择成熟容器，运行库不创建每 archetype 的 builder |
| 生命周期 | 行为归 Runtime；World、服务提供器、scope、服务及资源归调用方 |

一个 Graph 的 Ready 表示“发布对象已经可安全协作”，Health 则描述 Complete 或 Degraded。Ready 的 Graph 可以降级；不能把这两个概念合成一个成功位。

## 2. 领域含义和基本不变量

Behavior 通过 Binding 访问当前 ECS 位置。class 支持模板继承，struct 允许按值复制。Contract 是 IBehavior 派生的业务接口，可以由多个实现提供。抽象 Behavior 模板承载共享状态、组件约束和注入字段，具体 sealed 类型提供可注册实现。

对象协作允许循环引用。构造函数不能读取未完成的 Behavior 引用，不能读取尚未绑定的实体或组件；循环通过“先创建，后连接”解决。Behavior 对象池复用不等于实体对象生命周期：普通实例字段跨实体租借保留，实体状态应存放在组件中。

不变量：

1. Runtime 冻结目录、声明和资源映射；计划不执行用户工厂、服务解析或事件。
2. 一个 archetype 只有一个计划和一个池；一个 Graph 内一个具体实现最多一个实例。
3. 同一实例提供的多个 Contract 和父接口共享身份；不同 Graph 不共享其拥有的 Behavior 实例。
4. 计划中的单值绑定不可因构造成功率、池状态或查询先后改变。
5. 发布集合对所有强边封闭；发布集合之外的实例不会出现在任何已发布 Behavior 字段或查询缓存中。
6. Graph 发布后，健康集合、Behavior 引用、外部依赖和诊断快照保持稳定，直到销毁。
7. 没有消费者的健康实现仍可被公开查询。不能按“是否被引用”清除这些实现。
8. 每次借用只归还一次。Lease 的副本共享同一次借用。归还后所有副本失效，运行库不做代际检查。访问组件前必须完成绑定，详见[借用规则](../README.md#lifetime-and-access-rules)。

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

缺失是正常情况，抛错是可观测故障；两者都可注入默认值，但报告必须区分。OperationCanceledException、内存耗尽及运行库协议错误不按普通可选故障吞掉。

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
- 能存储 null 的 Optional 和普通 Many 不产生强边。仅有接口约束的泛型 Optional 闭合为 struct 时产生强边。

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

可空字段是否为 null、Many 的长度以及业务回调的判断，不反向参与可用性求解。不支持“缺少某 Behavior 时启用另一个 Behavior”这类负依赖规则。组件排除条件可保留，因为 archetype 的组件签名在计划中固定。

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

## 6. Graph 装配顺序

生成的构造函数只接收 BehaviorBindingContext。构造后先解析外部字段，再连接行为引用。先创建对象再连接引用，允许行为之间存在循环依赖。

| 阶段 | 执行内容 | 可执行用户代码 |
|---|---|---|
| 0. Preflight | 读取计划、静态资源结果，传播 F_static；检查同步/异步能力 | 无 |
| 1. Construct | 按冻结顺序创建静态可用实现，验证类型、Binding、实例所有权；收集种子后传播 | 工厂/构造函数 |
| 2. ResolveExternal | 对仍可用的已创建对象解析 Service、赋 Resource；收集种子后传播 | IServiceProvider |
| 3. Stabilize | 得到最终 Ready；逆创建顺序清理已拥有但不可用对象 | Dispose/DisposeAsync |
| 4. Connect | 创建健康集合缓存，先连引用和集合，再按依赖顺序复制已连接的值 | 仅生成的直接字段赋值 |
| 5. Publish | 冻结健康状态与报告，将 Graph 加入可借用池 | 发布后通知观察者 |
| 6. Bind/Use | Lease 绑定组件位置，执行业务方法 | 业务代码 |

每个阶段结束后才传播本阶段收集的故障。静态不可用对象不调用工厂；阶段 1 中其他工厂继续尝试，不因前一个工厂失败跳过独立对象。阶段 2 不再解析已经因强依赖失败而淘汰的对象。每个外部字段每次尝试最多解析一次；某对象的必需外部字段失败后，可停止该对象剩余外部字段的解析。

阶段 4 不能调用用户属性 setter 或任意 OnReady 回调，也不能再次调用 provider。字段的最终内容从 Ready 和冻结绑定直接计算，循环只需要对象引用已经创建，无需按依赖拓扑构造。

生成器分别生成 ResolveExternalDependencies、ConnectBehaviors 和 BindComponents。每个抽象模板的各阶段调用其直接基类一次，私有继承字段仍由所在声明层赋值。具体方法名属实现细节，不增加公共可替换容器接口。

如果阶段 4 出现缓存类型错配、生成协议不兼容等错误，应撤销本次 Graph，清理全部已拥有对象。不能发布字段只连接了一半的对象。这类内部故障与“某个可选服务工厂失败”有不同的处理层级。

## 7. 所有权与清理

工厂返回值只有通过精确具体类型、当前 Binding 和未被其他 Graph 拥有的实例检查，才被 Runtime 接管。null、错误类型和重复实例形成该实现的构造故障；未接管对象仍归工厂负责，不能擅自 Dispose 可能属于另一个 Graph 的实例。

已接管的每个对象在每次生命周期中最多执行一次清理尝试。失败后释放运行库持有的所有权记录和引用；继续清理其他对象。清理异常记入报告，不让一个被隔离实现的 Dispose 异常阻止健康子集发布，但这不保证其外部资源已经释放。

行为的清理方法必须容忍部分初始化：构造成功并不代表所有外部字段或 Behavior 字段已经赋值。生成文档与样例明确这项作者契约，不引入失败后再执行业务初始化的补救钩子。

取消或基础设施故障导致整个新 Graph 撤销时，原始错误和清理错误均保留；原始取消语义不能被清理异常覆盖。池内已存在 Graph 不受本次失败影响。

同步操作在工厂执行前检查静态可用计划是否可能拥有仅支持异步清理的类型；需要时返回 AsyncPreparationRequired，由 PrepareAsync 创建。不能先创建对象再发现同步路径无法安全撤销，也不把异步能力要求当作某个插件故障来降级。完成预热的 Graph 可以同步借还。

Runtime 关闭仍拒绝活动 Lease；同步关闭拒绝实际拥有的 async-only Graph。异步清理优先 IAsyncDisposable。World、资源、服务及 provider/scope 始终由调用方释放。

## 8. 查询：计划身份与实例健康分开

BehaviorAvailability 由计划与当前 Graph 共同决定。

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
var report = lease.Report;                              // 本 Graph 的不可变装配报告
```

TryGetBehavior 对 Missing、Ambiguous、Unavailable 返回 false 或 null。需要区分原因时查询状态或报告。原始整数 ID 查询将负数和未知 ID 视为 Missing，配置冻结时会拒绝元数据中的非法 ID。


GetBehaviors 返回按计划顺序过滤后的只读缓存，不能为空引用。每个数组字段取得独立快照；不同字段不能通过数组修改影响缓存或其他对象。Graph.Behaviors 只暴露 Ready 实例，不泄露内部含空槽的创建数组。

Graph/Lease 的 HasUniqueBehavior 改为“唯一绑定且对象 Ready”。池只掌握候选计划时使用 HasUniqueCandidate，避免把静态唯一性误称为实例可用性。复用现有 Graph 时，查询、移动和归还均不重新解析服务。

## 9. 池和游戏遍历

### 9.1 普通借用与能力借用

Borrow(entity/archetype) 借出一个已发布 Graph，允许 Degraded；调用方通过 TryGetBehavior 或 Many 使用其中的能力。池为空时，保留同步可清理计划的按需扩容；异步计划必须预热。

Borrow<TContract> 和 TryBorrow<TContract> 要求借出的 Graph 必须已经有该单值 Ready。仍装配同一个全量计划、使用同一个池；TContract 不改变候选集合和池身份。TryBorrow 用 out BehaviorLease 返回结果，失败时 Lease 为 default，另提供精简的失败原因。

池查找具有该能力的空闲 Graph，必要时扫描空闲队列，不分裂为按能力的对象池。没有匹配项时区分：结构缺失、歧义、观察到的不可用、匹配实例正在借用、需要异步预热。不可根据某一个失败 Graph 推断整个契约永远不可用。

若尚有空闲 Graph 但均无该能力，不在每次 TryBorrow 中重新构造；返回本次不可借原因，调用方在维护时显式 Prepare/Repair。全部实例已被租出时按正常容量扩容规则处理。这避免“坏插件每帧自动重试”，也明确了有空闲降级 Graph 时能力借用不会隐式扩容。

### 9.2 ForEach<TContract>

ForEach 为每个相关 archetype 选择具有 TContract Ready 的空闲 Graph，再绑定和遍历实体；没有可用实例的 archetype 跳过。返回遍历报告，包含已处理实体数、跳过的 archetype 和原因。Missing 一般是正常不参与，Ambiguous/Unavailable 应可观测。

不再用池的静态唯一位或全 Graph 的 CanInstantiate 预先拒绝整个批次，也不能因为该 Graph 中另一个无关契约失败而跳过 TContract。

用户回调抛异常时仍默认传播，并可靠归还 Lease。是否逐实体捕获并继续，由游戏的执行调度层显式负责；该层应记录实体、操作和异常。业务异常不会永久淘汰池内 Behavior，也不触发 DI 重试。

### 9.3 不同 Graph 健康不同的含义

外部 transient 服务、工厂和环境状态可能使同池 G1 有 ICombat，G2 没有。Runtime 不承诺池内能力完全一致。能力借用保证当前 Lease；普通借用只保证所借 Graph 的引用完整性。确定性游戏应在启动时准备实例、显式验收所需能力，并使用稳定外部配置。

同步池首次使用默认预填 1 个 Graph。嵌套借用耗尽空闲实例时，池可按需扩容。仅支持异步清理的实现需要提前调用 PrepareAsync。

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
| 错误 World、非法元数据 ID、装配期间重入 | 立即报使用错误 |

保留原始异常和实现/字段上下文，不把所有错误改成一句“Graph 不可构造”。插件目录本身损坏若需隔离，应由应用加载器在交给 Runtime 前验证并排除；DI 不应容忍冲突身份。

装配和修复通知在发布后发出。观察者的普通异常记录在操作报告或 LastNotificationErrors 中，已发布的 Graph 仍然有效。观察回调不能重入同一 Runtime 的装配流程。

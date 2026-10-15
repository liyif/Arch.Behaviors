# Arch.Bean → Arch.Behaviors：完整命名重设计方案

日期：2026-10-15；实施更新：2026-10-16。状态：代码与项目身份迁移完成，完整验证通过。基于当前工作区，包含未提交的 Sample 迁移。

## 1. 确定方案与范围

项目名确定为 **Arch.Behaviors**，核心概念 **Behavior（行为对象）**：通过业务接口表达行为契约，通过依赖注入组合其他行为对象，并根据实体的 archetype 选择适用实现。统一使用美式拼写 Behavior / Behaviors。

Behavior 的数据访问依赖当前实体绑定，对象实例会复用。命名重点是行为契约、多态和组合；借用生命周期由 BehaviorLease、BehaviorGraph 和 BehaviorBindingContext 表达。实体自身的持久状态存放在 ECS 组件中。

本方案覆盖命名迁移基线源码中的 **113 个类型与委托声明**：运行库 24、生成器 20、测试 47、示例 22。计划重命名 105 个，保留 8 个。覆盖项目、程序集、命名空间、文件、包、生成代码身份和必要的配套成员命名。外部 Arch/.NET/Roslyn 类型和生成依赖的 PolySharp 类型不在重命名范围内。

实施位置为 SomeConcepts 下的真实 Arch.Behaviors 目录；该目录独立保留原仓库历史。原 Arch.Bean 软链接及其指向的项目保持不变。遵循仓库不恢复旧代理脚手架的约定，将术语及决策集中在本文件，不新增 CONTEXT.md 或 tracker。

## 2. 选择依据与继承范围

Behavior 能直接表达“具有方法、实现业务契约、可组合其他行为的对象”。项目名称采用复数 `Arch.Behaviors`；单个对象、基类、注解及其他类型采用单数 `Behavior`。保持 Contract、Descriptor、Graph、Lease 等职责词汇，不把所有类型都命名成 Behavior。

业务接口以能力命名，例如 `IPosition`、`IDamageable`、`IRenderable`，共同继承 `IBehavior`；具体实现类采用 `GridPositionBehavior`、`HealthDamageableBehavior` 等名称，共同基类使用 `BehaviorBase`。

保留 `BehaviorBase` 后缀，避免基类命名成 `Behavior` 后，与注解 `[Behavior]` 的短名称发生查找冲突。

继承与组合需要区分命名目标及当前支持：

- 通过 FromBehavior 注入其他行为对象，表达现有的对象组合能力。
- 业务接口可以声明继承；当前生成器使用 type.Interfaces，尚未完整登记继承链上的所有契约。
- 示例与测试的具体实现目前采用 sealed partial；生成器只扫描当前类字段，尚未建立完整的实现类继承、父类绑定与父类依赖注入机制。
- 此次命名迁移不改变这些行为。后续若开放实现继承，需要单独设计继承字段收集、构造链、绑定与注入调用链、描述符合并及抽象基类规则。

新 NuGet 包名、仓库名及品牌是否可注册，在发布前核验。

## 3. 统一术语

| 术语 | 定义与命名规则 |
|---|---|
| Behavior | 实现业务契约、组合其他行为并通过当前绑定访问 ECS 数据的对象。具体实现类使用 `...Behavior` 后缀。 |
| Contract | 实现提供的业务接口，例如 `IPosition`、`IDamageable`。业务接口不强制附加 Behavior 后缀。 |
| Implementation | 一个具体的 Behavior 类。正文使用完整单词，避免公共名称中的 Impl 缩写。 |
| Descriptor | 一个实现的筛选条件、依赖、契约和构造工厂描述。不是已经编译好的解析结果。 |
| Runtime | 管理一个 Arch World 的 Behavior 访问、解析和池。 |
| Lease | 对一个可复用 BehaviorGraph 的一次借用；允许移动访问位置，需要归还。不是实体的拥有者。 |
| Graph | 一组已构造并相互注入依赖的 Behavior 对象。 |
| Binding context | 当前对象图所绑定的 World、archetype、chunk 和实体位置。可随访问移动。 |
| Catalog | 可注册的实现描述符目录。这个名字不承诺已经冻结或线程安全。 |
| ComponentRef | 通过当前绑定位置访问组件的引用包装。 |
| Resource | 从 Runtime 配置取得的外部对象。实际对象的所有权和共享范围仍由调用方决定。 |

关键区分：Contract ≠ Implementation；Descriptor ≠ 解析计划；Lease ≠ 绑定到固定实体的对象；Component ≠ Behavior；Resource ≠ Behavior。

命名保留真实语义，不用 `EntityBehavior` 暗示每实体一个实例，不用 `ImmutableDescriptor` 暗示当前并不存在的不可变性，不用 `BehaviorSystem` 暗示调度能力。

## 4. 项目与命名空间

| 当前 | 建议 |
|---|---|
| Arch.Bean.sln | Arch.Behaviors.sln |
| Arch.Bean/Arch.Bean.csproj | Arch.Behaviors/Arch.Behaviors.csproj |
| Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators.csproj | Arch.Behaviors.SourceGenerators/Arch.Behaviors.SourceGenerators.csproj |
| Arch.Bean.Tests/Arch.Bean.Tests.csproj | Arch.Behaviors.Tests/Arch.Behaviors.Tests.csproj |
| Arch.Bean.Sample/Arch.Bean.Sample.csproj | Arch.Behaviors.Sample/Arch.Behaviors.Sample.csproj |
| Arch.Bean | Arch.Behaviors |
| Arch.Bean.Attributes | Arch.Behaviors.Attributes |
| Arch.Bean.SourceGenerators | Arch.Behaviors.SourceGenerators |
| Arch.Bean.SourceGenerators.Arch.Bean.Generator | Arch.Behaviors.SourceGenerators |
| Arch.Bean.Tests.Runtime | Arch.Behaviors.Tests.Runtime |
| Arch.Bean.Tests.Generator | Arch.Behaviors.Tests.Generator |
| Arch.Bean.Tests.TestBeans | Arch.Behaviors.Tests.Fixtures |
| Arch.Bean.Sample | Arch.Behaviors.Sample |
| NuGet Arch.Bean | NuGet Arch.Behaviors |
| NuGet Arch.Bean.SourceGenerators | NuGet Arch.Behaviors.SourceGenerators |

程序集名、RootNamespace 和 PackageId 同步。生成器顺带去掉重复的项目目录层级，不引入其他分层或新项目。仓库真实根目录、工作区中的 Arch.Bean 符号链接和 IDE 保存路径属于外部工作区入口：在代码和配置迁移完成后单独处理，不能只移动链接后假设实际项目已改名。

保留 runtime / generator / tests / sample 四项目分工和现有目标框架，不在命名迁移中改变依赖架构。

## 5. 逐类型完整映射

表中的旧名按所在项目解释；`CardinalityEnum` 的旧所有者为 `BeanDependency`。表内泛型参数名的变化也应同步到 XML 文档。

### 运行库：24 个声明

| 当前类型 | 建议类型 | 理由 |
|---|---|---|
| `AutowiredAttribute` | `FromBehaviorAttribute` | 来源是另一个 Behavior，覆盖单个、可选和集合三种形状。 |
| `BeanAttribute` | `BehaviorAttribute` | 声明一个 Behavior 实现。 |
| `ComponentAttribute` | `FromComponentAttribute` | 字段从 ECS 组件取得数据；与组件类型本身区分。 |
| `ExceptAttribute` | `ExcludesComponentAttribute` | 明确排除条件作用于组件。 |
| `PriorityAttribute` | `BehaviorPriorityAttribute` | 明确这是 Behavior 实现选择的优先级。 |
| `RequireAttribute` | `RequiresComponentAttribute` | 明确必要条件作用于组件。 |
| `ResourceAttribute` | `FromResourceAttribute` | 与 FromBehavior、FromComponent 构成统一的来源词汇。 |
| `BeanRegistry` | `BehaviorCatalog` | 进程级实现描述符目录，承担注册职责。 |
| `BeanRegistry<TI>` | `BehaviorContract<TContract>` | 保存契约的进程内 ID；这个类型不承担实现注册。 |
| `BeanContext` | `BehaviorBindingContext` | 随游标位置改变的绑定上下文。 |
| `BeanCursor` | `BehaviorLease` | 持有租借的对象图，也允许移动当前访问位置。 |
| `BeanGraph` | `BehaviorGraph` | 相互注入的一组可复用 Behavior 实例，确实存在图关系。 |
| `BeanImplMetadata` | `BehaviorDescriptor` | 描述一个具体实现的条件、依赖和工厂。 |
| `TypeId` | `RegisteredType` | 包含 CLR Type 和注册 ID；不承诺统一 ID 空间。 |
| `BeanDependency` | `BehaviorDependency` | 一个针对 Behavior 契约的依赖。 |
| `CardinalityEnum` | `DependencyCardinality` | 原全名是 BeanDependency.CardinalityEnum；改为顶层枚举，值与数值保持。 |
| `BeanComponentDependency` | `ComponentDependency` | 组件字段带来的组件依赖；与 BehaviorDependency 区分。 |
| `BeanPool` | `ArchetypeBehaviorPool` | 一个 archetype 专属的对象图池。 |
| `Beans` | `BehaviorRuntime` | 一个 World 对应的解析、池管理和访问入口。 |
| `BeanPoolOverflowDelegate` | `BehaviorPoolExhaustedHandler` | 队列耗尽时触发；当前实现会额外创建对象图，并非硬容量溢出。 |
| `BeanImplAmbiguityDelegate` | `BehaviorAmbiguityHandler` | 报告某个契约的实现选择歧义。 |
| `IBean` | `IBehavior` | 所有行为对象契约的共同约束。 |
| `BeanBase` | `BehaviorBase` | 生成式实现的公共基类。 |
| `Ref<T>` | `ComponentRef<TComponent>` | 明确其引用的是当前位置的 ECS 组件。 |

### 源码生成器：20 个声明

| 当前类型 | 建议类型 | 理由 |
|---|---|---|
| `BeanGenerator` | `BehaviorGenerator` | Roslyn 生成器入口。 |
| `Cardinality` | `DependencyCardinalityModel` | 生成器侧的基数模型；与运行时枚举保持独立。 |
| `BeanModel` | `BehaviorDeclarationModel` | 对用户声明进行语义分析后的值等价模型。 |
| `ComponentField` | `ComponentFieldModel` | 组件绑定字段模型。 |
| `AutowiredField` | `BehaviorInjectionFieldModel` | Behavior 注入字段模型。 |
| `ResourceField` | `ResourceInjectionFieldModel` | 资源注入字段模型。 |
| `LocationInfo` | `SourceLocationModel` | 可参与增量缓存的源码位置模型。 |
| `BeanExtraction` | `BehaviorExtractionResult` | 模型提取结果及诊断。 |
| `DiagnosticInfo` | `DiagnosticModel` | 可参与增量缓存的诊断数据。 |
| `BindEmitter` | `ComponentBindingEmitter` | 生成组件绑定方法。 |
| `Diagnostics` | `BehaviorDiagnostics` | Behavior 声明的诊断描述符目录。 |
| `EquatableArray<T>` | `EquatableArray<T>` | 保留：结构相等的数组包装，名称准确。 |
| `EquatableArrayExtensions` | `EquatableArrayExtensions` | 保留：与被扩展类型一致。 |
| `FileEmitter` | `BehaviorSourceEmitter` | 生成完整的 Behavior 源文件。 |
| `KnownTypes` | `WellKnownSymbols` | 保存 Roslyn 类型符号，名称体现数据性质。 |
| `MetadataEmitter` | `BehaviorDescriptorEmitter` | 生成实现描述符。 |
| `ModelExtractor` | `BehaviorModelExtractor` | 从语义模型提取 Behavior 声明。 |
| `ModuleInitializerEmitter` | `BehaviorRegistrationEmitter` | 按生成目的命名；当前通过模块初始化器实现。 |
| `TypeNames` | `GeneratedTypeNames` | 供发射器使用的全限定类型名称。 |
| `WireEmitter` | `DependencyInjectionEmitter` | 生成 Behavior 与资源依赖注入。 |

### 测试：47 个声明

| 当前类型 | 建议类型 | 理由 |
|---|---|---|
| `GeneratorShapeTests` | `BehaviorGenerationTests` | 生成与注册的端到端行为。 |
| `BeanPoolBuildTests` | `BehaviorResolutionTests` | 筛选、依赖级联与实现选择。 |
| `BeanGraphTests` | `BehaviorBindingTests` | 组件绑定与当前位置访问。 |
| `BeanPoolRentTests` | `BehaviorPoolLeaseTests` | 租借、耗尽与归还。 |
| `BeanRegistryTests` | `BehaviorRegistrationTests` | 自动注册行为。 |
| `BeanContextResourceTests` | `BehaviorResourceTests` | 资源取得行为。 |
| `BeansGetPoolTests` | `BehaviorPoolCachingTests` | 同一 archetype 的池复用。 |
| `CompA` | `ComponentA` | 完整拼写；A/B/C/D 是测试中有意保留的独立组件标识。 |
| `CompB` | `ComponentB` | 同上。 |
| `CompC` | `ComponentC` | 同上。 |
| `CompD` | `ComponentD` | 同上。 |
| `IBeanA` | `ITestBehaviorA` | 独立测试契约。 |
| `IBeanB` | `ITestBehaviorB` | 独立测试契约。 |
| `IBeanC` | `ITestBehaviorC` | 独立测试契约。 |
| `ICompABean` | `IComponentValue` | 暴露绑定组件数值的契约。 |
| `IAmb` | `IAmbiguousBehavior` | 明确歧义场景。 |
| `AmbSiblingOne` | `FirstAmbiguousBehavior` | 两个同等候选之一。 |
| `AmbSiblingTwo` | `SecondAmbiguousBehavior` | 两个同等候选之二。 |
| `CascadeA` | `CascadeDependentBehavior` | 级联场景的依赖方。 |
| `CascadeB` | `CascadeProviderBehavior` | 级联场景的提供方。 |
| `IAbs` | `IUnprovidedBehavior` | 没有注册提供者的测试契约。 |
| `HasOptional` | `OptionalConsumerBehavior` | 消费可选依赖。 |
| `HasMany` | `CollectionConsumerBehavior` | 消费集合依赖。 |
| `SpecificC` | `ComponentSpecificBehavior` | 具有组件筛选条件的候选。 |
| `GenericC` | `UnconstrainedBehavior` | 无组件筛选条件的候选；避免 Generic 暗示泛型。 |
| `IPrioBean` | `IPrioritizedBehavior` | 优先级场景契约。 |
| `PrioLow` | `LowPriorityBehavior` | 低优先级候选。 |
| `PrioHigh` | `HighPriorityBehavior` | 高优先级候选。 |
| `RequireAggregator` | `MultipleRequirementsBehavior` | 同时声明多个组件要求。 |
| `CompABean` | `ComponentValueBehavior` | 读取绑定组件的数值。 |
| `Tile` | `TestTile` | 生成形状测试使用的组件。 |
| `Discard` | `ExcludedComponent` | 用于验证排除条件的组件。 |
| `R` | `TestResource` | 具名的资源测试对象。 |
| `IPlain` | `IPlainBehavior` | 最简单的测试契约。 |
| `IComponentShape` | `IComponentBindingShape` | 组件绑定声明形状。 |
| `IOneShape` | `ISingleInjectionShape` | 单值依赖声明形状，含必需和可选。 |
| `IManyShape` | `ICollectionInjectionShape` | 集合依赖声明形状。 |
| `IResourceShape` | `IResourceInjectionShape` | 资源注入声明形状。 |
| `PlainBean` | `PlainBehavior` | 最简单的生成式实现。 |
| `ComponentBean` | `ComponentBoundBehavior` | 带组件绑定的实现。 |
| `AutowiredOneBean` | `RequiredDependencyBehavior` | 必需单值依赖。 |
| `AutowiredOptionalBean` | `OptionalDependencyBehavior` | 可选单值依赖。 |
| `AutowiredManyListBean` | `ListDependencyBehavior` | 只读列表形状。 |
| `AutowiredManyArrayBean` | `ArrayDependencyBehavior` | 数组形状。 |
| `AutowiredManyNullableListBean` | `NullableListDependencyBehavior` | 保留可空列表声明形状测试；不引入 Optional-Many。 |
| `AutowiredManyNullableArrayBean` | `NullableArrayDependencyBehavior` | 保留可空数组声明形状测试。 |
| `ResourceBean` | `ResourceInjectedBehavior` | 资源注入实现。 |

### 示例：22 个声明

| 当前类型 | 建议类型 | 理由 |
|---|---|---|
| `Position` | `GridPosition` | 与 FloatingPosition 对称，明确整数网格坐标。 |
| `FloatingPosition` | `FloatingPosition` | 保留：数据含义准确。 |
| `Health` | `Health` | 保留：领域数据名称准确。 |
| `Shield` | `Shield` | 保留：领域数据名称准确。 |
| `Poisoned` | `Poisoned` | 保留：表示中毒状态的组件。 |
| `Frozen` | `Frozen` | 保留：表示冻结状态的组件。 |
| `IPositionBean` | `IPosition` | 业务契约用能力名称，基础接口已表明它是 Behavior。 |
| `IDamageableBean` | `IDamageable` | 表示承受伤害的能力。 |
| `IStatusBean` | `IStatusAction` | 具有名称并可 Apply 的状态动作；不把所有实现都称为状态数据。 |
| `IDamageSystemBean` | `IDamageDispatcher` | 向全部可受伤害层分发伤害；避免 System 与 ECS System 混淆。 |
| `IRenderBean` | `IRenderable` | 可执行渲染的能力。 |
| `GridPositionBean` | `GridPositionBehavior` | 网格坐标行为视图。 |
| `FloatingPositionBean` | `FloatingPositionBehavior` | 浮点坐标行为视图。 |
| `HealthDamageableBean` | `HealthDamageableBehavior` | 基于 Health 的可受伤害实现。 |
| `ShieldDamageableBean` | `ShieldDamageableBehavior` | 基于 Shield 的可受伤害实现。 |
| `DamageSystemBean` | `DamageDispatcherBehavior` | 分发到全部伤害层的实现。 |
| `PoisonStatusBean` | `PoisonStatusBehavior` | 中毒状态行为。 |
| `FrozenStatusBean` | `FrozenStatusBehavior` | 冻结状态行为。 |
| `AmbientRenderBean` | `AmbientRenderBehavior` | 基础渲染实现。 |
| `DetailedRenderBean` | `DetailedRenderBehavior` | 详细渲染实现。 |
| `FloatingRenderBean` | `FloatingRenderBehavior` | 浮点位置渲染实现。 |
| `Program` | `Program` | 保留：标准控制台入口，无需领域前缀。 |

## 6. 配套成员与生成成员

类型重命名同时清理直接携带旧概念的成员；其余算法、字段布局、访问级别、枚举值和运行行为保持。

| 当前 | 建议 | 说明 |
|---|---|---|
| Beans.Peek(Entity) | BehaviorRuntime.Borrow(Entity) | 表明租借并需要归还，避免 Peek 暗示只观察、不取得资源。 |
| Beans.GetCursor(Archetype) | BehaviorRuntime.Borrow(Archetype) | 与按实体借用形成重载。 |
| Beans.GetPool | BehaviorRuntime.GetPool | 保留动作，返回类型变为 ArchetypeBehaviorPool。 |
| BeanPool.Rent | ArchetypeBehaviorPool.Rent | 保留对象池惯用动词。 |
| GetBean / TryGetBean / GetBeanList | GetBehavior / TryGetBehavior / GetBehaviors | 泛型与非泛型入口同步。未在 Lease 上存在的 Try 方法不借重命名新增。 |
| HasUniqueBeanImpl | HasUniqueBehavior | 表达唯一解析结果；保留实现问题给单独修复。 |
| BeanBase.Context、IBean.Context | BehaviorBase.Binding、IBehavior.Binding | 明确这是当前绑定信息。 |
| BeanBase.Bind / Wire | BehaviorBase.BindComponents / InjectDependencies | 把运行阶段写进名称；所有生成 override 一起更新。 |
| BeanGraph.Bind / Relocate / Locate | BehaviorGraph.BindChunk / MoveToIndex / MoveTo | 分别体现 chunk 绑定、索引移动和实体定位。Lease 的转发方法同步。 |
| Impl.Metadata（生成属性） | Impl.Descriptor | 与 BehaviorDescriptor 一致。 |
| BeanRegistry.ImplMetadata | BehaviorCatalog.Descriptors | 表示实现描述符集合。 |
| BeanRegistry.RegisterBeanImpl | BehaviorCatalog.Register | 类型已经明确目录职责，方法使用简单动作。 |
| BeanRegistry<TI>.Id | BehaviorContract<TContract>.Id | 保留 Id 成员，避免引入强类型 ID 等结构性变化。 |
| BeanRegistry.NextId | BehaviorCatalog.NextContractId | 明确分配的是契约 ID。 |
| Beans.BeanImpls / BeanPool.ImplMetadata | BehaviorRuntime.Descriptors / ArchetypeBehaviorPool.Descriptors | 同一概念统一名称。 |
| BeanPool.DenseImplMetadata | ArchetypeBehaviorPool.SurvivingDescriptors | 当前含所有存活实现，包括供 Many 使用的候选。 |
| BeanGraph.Beans | BehaviorGraph.Behaviors | 已构造的实现对象。 |
| BeanContext.Beans | BehaviorBindingContext.Runtime | 明确引用运行入口。 |
| Beans.BufferSize | BehaviorRuntime.InitialPoolSize | 当前值用于初始预热数量，并非硬容量上限。构造参数 bufferSize 同步为 initialPoolSize。 |
| Beans.OnPoolOverflow / InvokeOnPoolOverflow | BehaviorRuntime.PoolExhausted / RaisePoolExhausted | 公共事件去掉 On 前缀，触发方法使用 Raise。 |
| Beans.OnImplAmbiguity / InvokeOnImplAmbiguity | BehaviorRuntime.ResolutionAmbiguity / RaiseResolutionAmbiguity | 明确歧义发生在实现选择阶段。 |
| BeanImplMetadata.ImplementedInterfaces | BehaviorDescriptor.Contracts | 业务上表示提供的契约。 |
| BeanImplMetadata.Dependencies | BehaviorDescriptor.BehaviorDependencies | 与 ComponentDependencies 区分。 |
| BeanImplMetadata.Require / Except | BehaviorDescriptor.RequiredComponents / ExcludedComponents | 明确集合中的类型所属领域。 |
| BeanDependency.Key / BeanComponentDependency.Key | BehaviorDependency.FieldName / ComponentDependency.FieldName | 当前生成值和用途都是字段名；不暗示具名服务选择功能。 |
| TypeId.FromBean / FromComponent | RegisteredType.FromContract / FromComponent | 契约 ID 与组件 ID 的来源明确。 |
| InitializeArchBeanMetadata（生成方法） | RegisterBehaviorDescriptor | 模块初始化器注册实现描述符。 |
| ToEquatableArray | ToEquatableArray | 保留技术工具名称。 |

`DependencyCardinality.One / Optional / Many` 保留原名称及数值；生成器侧 `DependencyCardinalityModel` 同步保留。此次不把 One 改成 GuaranteedUnique 等暗示更强保证的名称。无提供者、优先级选胜者、并列歧义之间的行为规则另行确定。

生成器模型中的字段名称同步：`ImplementedInterfaces → Contracts`、`Autowired → BehaviorInjections`、`Components → ComponentBindings`、`Resources → ResourceInjections`、`RequireComponents → RequiredComponents`、`ExceptComponents → ExcludedComponents`、`SameAssemblyAsBeanBase → SameAssemblyAsBehaviorBase`、`InterfaceFq → ContractTypeName`、`ComponentTypeFq → ComponentTypeName`、`ResourceTypeFq → ResourceTypeName`。其他通用字段保持。

类型参数按角色使用 `TContract`、`TComponent`；集合工具中的通用 `T` 保留。示例变量 `beans → behaviors`、`cursor → lease`；测试中的 `_dep`、`_opt` 等字段可按各自场景改为 `_dependency`、`_optionalDependency`。字段改名必须更新描述符 FieldName 断言。

## 7. 使用体验预览

下面展示迁移后的调用与声明形态，未引入额外功能。

```csharp
using Arch.Core;
using Arch.Behaviors;
using Arch.Behaviors.Attributes;

public struct GridPosition { public int X, Y; }

public interface IPosition : IBehavior {
    int X { get; set; }
}

[Behavior]
[RequiresComponent(typeof(GridPosition))]
public sealed partial class GridPositionBehavior : BehaviorBase, IPosition {
    [FromComponent] private ComponentRef<GridPosition> _position;

    public int X {
        get => _position.Value.X;
        set => _position.Value.X = value;
    }
}

[Behavior]
public sealed partial class MovementBehavior : BehaviorBase, IMovement {
    [FromBehavior] private IPosition _position;
    public void MoveRight() => _position.X++;
}

public interface IMovement : IBehavior {
    void MoveRight();
}

public static class Demo {
    public static void Run() {
        using var world = World.Create();
        var behaviors = new BehaviorRuntime(world);
        var entity = world.Create(new GridPosition { X = 1, Y = 2 });
        using var lease = behaviors.Borrow(entity);
        lease.GetBehavior<IMovement>().MoveRight();
    }
}
```

作者看到的是业务契约与字段来源；调用者看到的是 Runtime、Borrow、Lease。借用结束或位置改变后，不应继续把已取得的 Behavior 当作固定实体的持久对象。命名能提醒约束，不能阻止引用逃逸。

`FromComponent`、`FromBehavior`、`FromResource` 只统一字段来源的语言；它们仍分别在现有的组件绑定与依赖注入阶段执行。

## 8. 隐藏身份与配置迁移清单

不能仅用 IDE 改 C# 符号；以下位置不一定能被符号重命名覆盖：

- `ForAttributeWithMetadataName` 与 `GetTypeByMetadataName` 中的完整名称。
- GeneratedTypeNames 中手写的 `global::` 类型路径、泛型元数据名和顶层枚举路径。
- 生成的构造参数类型、BindComponents/InjectDependencies override、Descriptor、RegisterBehaviorDescriptor 和 Catalog.Register 调用。
- `.g.cs` hint 名以及文档中生成源码所在目录；旧 obj/bin 删除后重新生成，不能手改生成文件。
- `.csproj` 的 AssemblyName、RootNamespace、PackageId、Description、PackageTags、ProjectReference、InternalsVisibleTo。
- `.sln` 的项目名和相对路径；保留现有项目 GUID。
- `build/Arch.Bean.props → build/Arch.Behaviors.props`、文件内 DLL 路径、打包目标中的 DLL 与 props 引用。
- MSBuild 配置 `ArchBeanSkipGenerator → ArchBehaviorsSkipGenerator`；名称与作用应在独立包消费验证中核对，不能只检查项目引用消费。
- 打包目标 `PackGeneratorAssemblies`、`PackAnalyzerAssemblies` 属于准确的通用技术名称，可保留。
- 诊断 ID `ARCHBEAN001–007 → ARCHBEHAVIOR001–007`。这是公开工具身份变化，必须发布一一对应表；同步 severity 配置示例、抑制方式和 release tracking。历史 Shipped 记录保留，新增身份在本次新包发布记录中登记，不改写历史。
- 所有单测名称、字段名断言、typeof、生成属性引用、资源断言和注册数量断言。
- README、AGENTS.md、testing-targets.md、源码注释与 XML 文档、示例输出。历史问题叙述可保留旧名，但明确标为历史。
- 仓库重命名、远端 URL、项目外部消费者、IDE 项目入口、符号链接和本地 NuGet 缓存不通过源码替换自动完成。仅在相应入口确实存在时迁移。

命名方案本文件、迁移说明、历史发布记录中有意保留旧名；旧名清零扫描必须排除这些历史映射，不应要求全文搜索绝对无 Bean 字样。

## 9. 执行顺序与可验证切片

1. **固定起点。** 记录现有用户改动、完整类型清单和当前验证结果。当前基线为 33 个既有测试通过、示例可运行、三 TFM 编译与本地 NuGet 消费成功。先保存新增 Sample 的工作区内容，避免只按 Git 已跟踪文件迁移。
2. **改技术内部名称。** 在原项目身份下先改生成器模型、发射器与测试辅助类型；保持旧运行时元数据字符串与类型仍一致。完成后编译和运行现有测试。
3. **一次提交核心语言。** 原命名空间下协调改运行库类型、注解、配套成员及生成器契约字符串，更新所有测试和示例。运行时与生成器必须原子迁移，不能暂留两套注册路径。
4. **迁移项目身份。** 改项目目录、程序集、命名空间、包、props、ProjectReference、IVT 和诊断身份，移除重复生成器目录层级，清理陈旧生成产物。重新恢复、构建和测试。
5. **校对使用体验。** 同步示例与文档，核对每个旧类型都有确定结果、每个新名称在正确命名空间唯一、公共名称未残留旧词汇。对示例能力接口、初始化器自动注册和资源注入做行为对照。
6. **验证发布路径。** Release 打包，检查三份 lib、单份 analyzer DLL、props 和包依赖；独立项目只引用新包，三 TFM 编译、可用运行时执行示例。核对生成器 opt-out 与自动注册各执行一次。
7. **最后处理外部入口。** 只有实际需要时再迁移仓库目录、符号链接、IDE 入口及远端仓库品牌；确认新包 ID 可用后安排发布。

这是一个破坏性命名版本。建议以 `0.2.0-alpha1` 作为新名称下的首次版本。若没有确认存在外部消费者，采用干净迁移，不默认在运行库长期保留 Bean 别名。若确认已有消费者，再单独设计兼容包或迁移工具；类型改了全名不能假设仅靠 TypeForwardedTo 就能兼容。

## 10. 验收标准与行为改造隔离

- 本清单 113 个声明全部有结果：105 个改名，8 个保留；新增声明必须补清单。
- 33 个既有测试仍通过；数值、筛选规则、初始化时机和示例业务结果保持。保留类型名字符串类断言所需要的显式更新，不删除断言以换取通过。
- 新包消费验证不复用旧包 ID，避免同版本旧缓存掩盖问题；验证路径覆盖普通 ProjectReference 与真实 PackageReference 的差异。
- 原用户未提交改动在迁移后的文件中完整保留，不复活已删除的手写示例文件。
- 不顺便改变字段可变性、池策略、线程模型、接口继承注册、资源缺失行为、循环依赖策略、Optional-Many、archetype 选择规则或依赖解析算法。
- 已复现的歧义判断缺陷、借用重复归还与引用逃逸风险、注册快照、绑定期间结构性修改等问题，分别建立后续修复。名称调整本身不声称它们已被解决。
- 不因为前面两项补充复现测试会失败，就把“既有 33 项通过”表述成“所有行为均正确”。

最终判断标准：读者只看 `BehaviorRuntime → Borrow → BehaviorLease → GetBehavior<TContract>`，就能理解访问路径；只看 `[Behavior]` 与三种 `[From...]`，就能理解作者契约；内部名称能区分声明模型、实现描述符、实例对象图和绑定位置。

## 11. 实施与验证结果（2026-10-16）

实际开发目录为 `/home/liyif/项目/SomeConcepts/Arch.Behaviors`，是独立真实目录及 Git 仓库，分支 `refactor/behavior-naming`。以示例提交 `f7ca999` 为迁移起点；原 Arch.Bean 软链接、其指向的仓库及未提交方案保持原样。

113 个类型与委托已逐项目核对，105 个改名、8 个保留。全部配套成员、生成器类型路径、项目/程序集/包身份、注解及诊断身份已同步。完整构建、33 项既有测试、示例、两个包的三 TFM 消费编译和 net8/net10 执行均通过。7 个新诊断 ID 均在实际编译中观测。

独立消费验证复现了既有生成器开关失效，已用单独配置修复：NuGet 自动发现分析器，props 在 CoreCompile 前移除本生成器，并通过 CompilerVisibleProperty 让开关值变化触发增量重编译。已验证同一项目 true → false → true，无需清理，其他 SDK 分析器保留。独立生成器包已去除不应传递给消费者的 Roslyn 依赖，并实际包含 portable PDB 以生成有效符号包。

规范轴与方案轴审查均已完成；文案残留已修复，剩余发现均为 0。运行时已知缺陷与继承支持不在本轮更改范围内。详细证据与命令见 `docs/migration-validation.md`。

后续运行时正确性修复与当前约定见 `docs/runtime-correctness.md`；本文件的实施记录保留命名迁移时的历史状态。

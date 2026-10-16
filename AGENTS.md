# AGENTS.md

## Build and verification

- Use a .NET 10 SDK. Run `dotnet build Arch.Behaviors.sln`, `dotnet test Arch.Behaviors.sln`, and `dotnet run --project Arch.Behaviors.Sample/Arch.Behaviors.Sample.csproj` from this repository root.
- Runtime targets `net6.0;net8.0;net10.0`; generator targets `netstandard2.0`; tests and sample target `net10.0`; the independent template test library targets net8/net10. PolySharp supplies required-member attributes on net6.0 and generator models on netstandard2.0.
- The existing xUnit + FluentAssertions suite contains 162 tests, including strict resolution and Roslyn diagnostics. TestTile.X can emit CS0649; generated constructors suppress the known CS8618 pattern locally. No separate lint/format configuration.
- Sample references the generator as an analyzer. Tests also reference it through GeneratorAssembly alias for direct Roslyn diagnostic tests (avoids polyfill name collisions). Runtime references it only to establish build order for packaging, without loading it as an analyzer.
- Runtime and generator each declare InternalsVisibleTo Arch.Behaviors.Tests. Generated consumer overrides use protected; same-assembly overrides use protected internal. The emitter bases this choice on the containing assembly.
- Tests/sample materialize generated files under obj/Debug/net10.0/generated/Arch.Behaviors.SourceGenerators/Arch.Behaviors.SourceGenerators.BehaviorGenerator/. Never edit generated or ignored build output.
- Verify both packages with `dotnet pack` in Release. Runtime bundles the generator under analyzers/dotnet/cs/. Check a separate PackageReference consumer, not only the in-tree ProjectReferences.

## Layout and naming

- Arch.Behaviors/: runtime; Arch.Behaviors.SourceGenerators/: generator; Arch.Behaviors.Tests/: tests; Arch.Behaviors.Sample/: runnable demo. There is no duplicate nested generator project directory.
- Behavior means a composable behavior object backed by the current ECS binding. Contracts are IBehavior-derived business interfaces; implementation classes typically end in Behavior.
- BehaviorRuntime owns access and pools for a World. BehaviorLease borrows a movable BehaviorGraph. BehaviorBindingContext holds its current location. BehaviorDescriptor describes one concrete implementation. BehaviorCatalog registers descriptors; BehaviorContract<TContract> holds the contract ID.
- docs/naming-strategy.zh-CN.md is the complete old-to-new migration reference. Old names occur there and in historical analyzer releases intentionally. Current code, generator strings, package identities and examples use Arch.Behaviors.
- Use full names rather than new Bean, Autowired, Impl or CardinalityEnum vocabulary. Preserve accurate generic utilities such as EquatableArray<T>.

## Generator authoring contract

- Declare a top-level, non-generic [Behavior] partial class. Concrete implementations must be sealed and have an IBehavior-derived business contract (possibly inherited). Abstract templates need no contract and never register or create a factory.
- Attributes: Behavior; FromComponent on ComponentRef<TComponent> fields; FromBehavior on collaborator fields; FromResource on external resource fields; FromService on container-managed services; RequiresComponent and ExcludesComponent (both allow multiple); BehaviorPriority for tiebreaks.
- FromBehavior shapes: TI -> One, TI? -> Optional, IReadOnlyList<TI>/IEnumerable<TI>/TI[] -> Many. A nullable collection is still Many and is assigned a non-null empty/result collection. Preserve this pinned behavior unless a paired runtime change is explicitly requested.
- Component conditions accept component types; behavior types trigger ARCHBEHAVIOR007. Diagnostics ARCHBEHAVIOR001–014 also validate field mutability, exclusive sources, supported declarations, external behavior targets, reserved constructors and conflicting conditions.
- BehaviorModelExtractor produces value-equatable models. BehaviorSourceEmitter emits a constructor, BindComponents, InjectDependencies, static Descriptor and a module initializer named RegisterBehaviorDescriptor, which calls BehaviorCatalog.Register.
- Generated descriptors use metadata schema 4; legacy/mismatched schemas fail at Runtime construction. AutoRegister=false disables the module initializer while keeping a complete Descriptor.
- Keep WellKnownSymbols and GeneratedTypeNames hardcoded metadata names aligned with runtime types, including generic arities and the top-level DependencyCardinality enum. The generator has no runtime assembly reference.
- Interface extraction starts from directly declared contracts and includes their transitive parent interfaces, excluding IBehavior and deduplicating diamond paths. Generated abstract templates export immutable Template metadata (schema 1). Concrete Descriptor composes its immediate base template, including inherited contracts and declaration identities; generated methods call the base once before local fields. Cross-assembly templates require compatible metadata, accessible constructor/methods and matching schema. Metadata attributes export local conditions only, so downstream templates never need to name private ancestor components.

## Runtime invariants and known behavior

- Pools and pure resolution plans are per archetype, memoized by BehaviorRuntime. BehaviorPlanCompiler applies component conditions, then fixed-point mandatory dependency availability, then normalized required/excluded set dominance and frontier priority selection.
- Explain validates archetype ownership and returns immutable component, dependency, exclusion and contract reports without creating a pool or invoking factories/events. Pools consume the same cached plan; ambiguity events remain pool-construction events.
- SurvivingDescriptors contains all survivors, not just single-value winners. Sparse/SparseList indices refer to this dense survivor order. BehaviorGraph must construct only these descriptors; dropped implementations must never run InjectDependencies.
- Construct every behavior first, validate exact type/binding/ownership, build collection caches, then inject dependencies. Only complete graphs are published. Failure cleans adopted behaviors in reverse creation order and aggregates cleanup errors. InitialPoolSize is a prewarm count (default 8), not a maximum. Empty sync-cleanable queues raise PoolExhausted and allocate another graph; Lease.Dispose only returns it to the queue. Async-only behavior graphs require PrepareAsync and do not expand synchronously.
- Public GetBehavior throws on absence or ambiguity. TryGetBehavior returns null/false only on absence and throws on ambiguity. Many returns all survivors. One/Optional ambiguity makes the plan non-instantiable before factories run.
- GetBehaviors returns cached read-only views per Graph/contract. Generated FromContract metadata carries a strongly typed collection factory. Each array injection receives a separate snapshot. Public Behaviors is read-only.
- Pool, graph and lease uniqueness queries all use SparseUnique; ForEach preflights relevant archetypes and rejects ties before callbacks. Checked queries use unsigned bounds checks for negative/out-of-range IDs.
- BehaviorLease is a copyable ref struct whose copies share a graph lease generation. Dispose ends that generation once; repeated/stale/default disposal is a no-op. Every lease access/move checks active generation and throws ObjectDisposedException otherwise. Escaped behavior/raw graph references are not protected. Ordinary instance fields are reused across entities.
- Borrow(Entity) and graph MoveTo(Entity) validate world ownership and liveness. MoveTo requires the pool archetype and validates before changing bindings. A failed Borrow returns its rented graph, including when a callback changes the target entity before binding. BindChunk/MoveToIndex remain low-level operations whose valid indices and structural-change discipline are the caller’s responsibility.
- Entity and ComponentRef reads require an explicit bound state; return and rent clear it. Resource fields are injected once per graph construction, through Binding.GetResource<T>() / GetRequiredResource<T>(). Exact CLR type lookup, no assignability search. Non-nullable fields require presence/non-null and are statically checked before factories. Nullable fields allow absence/null. Runtime copies and validates the map; objects remain caller-owned.
- FromService fields resolve through the caller-supplied IServiceProvider once per graph. Non-nullable fields require registration; nullable fields allow absence. Provider exceptions are retained inside BehaviorInjectionException and GraphConstruction context. The runtime owns no provider/scope and adds no DI package dependency. Scope lifetimes must cover all runtime use; transient fields are retained across rentals. Collections and nullable value types use the provider's exact requested-type semantics, not FromBehavior cardinality rules.
- Registration is process-global and mutable; each Runtime deep-freezes metadata from either supplied descriptors or the catalog, rejecting duplicate concrete implementations and inconsistent type/ID identities. Public Descriptors exports detached declaration copies. Late registrations affect only new runtimes; concurrent catalog mutation/runtime creation is not supported. Resource lifetime/disposal remains caller-owned.

## Style and scope

- Runtime usings are wrapped in #region / #endregion, followed by file-scoped namespace Arch.Behaviors;. Preserve this style in renamed/new runtime files.
- Nullable annotations are enabled; generated source uses #nullable enable and global-qualified names.
- Full DI implementation progress is tracked in docs/di-implementation-plan.zh-CN.md. P1/P2 freeze metadata, add factory-free Explain and strict resolution/query semantics; abstract templates are implemented; strict resources, Graph ownership, atomic preparation and Runtime IDisposable/IAsyncDisposable are implemented.
- Standard external-service DI is documented in docs/di-integration.md. Keep container construction out of archetype resolution; Autofac graph takeover was explicitly rejected by the user.
- The naming migration is complete. Correctness repairs are tracked in docs/runtime-correctness.md and have dedicated regression tests. Do not change resource semantics, tied One resolution policy, implementation inheritance, structural editing guarantees or threading as incidental cleanup.
- The old runtime hand-written example was removed in favor of the generated sample. Do not restore it.
- Do not reintroduce deleted CLAUDE.md, CONTEXT.md, docs/agents tracker scaffolding or assume a .scratch issue tracker. The user's naming strategy and this repository's direct documentation are the spec sources for this migration.

## Runtime lifecycle

- Prepare(count) tops up available graphs, excluding active leases. Prepare(0) validates the pure plan and required resources, without factories. PrepareAsync waits for async cleanup when assembly fails. A failed batch only rolls back its new graphs.
- Runtime owns only factory-delivered behaviors after exact type/current binding/unique instance checks. Rejected results remain factory-owned. Graph/pool constructors are internal; public handles are obtained from the runtime.
- Activity count is generation based. Close refuses active leases, and synchronous close refuses existing async-only graphs before changing state. DisposeAsync prefers IAsyncDisposable; sync uses IDisposable. Cleanup continues, reports failures and closes once.
- Construction/preparation/cleanup prevent same-runtime reentry. Normal business callbacks may nest Borrow. Runtime never disposes World, provider/scope, services or resources.
- GraphConstruction errors preserve original failures as InnerException; failed factories' undelivered objects remain the factory's responsibility.

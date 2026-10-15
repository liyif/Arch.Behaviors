# AGENTS.md

## Build and verification

- Use a .NET 10 SDK. Run `dotnet build Arch.Behaviors.sln`, `dotnet test Arch.Behaviors.sln`, and `dotnet run --project Arch.Behaviors.Sample/Arch.Behaviors.Sample.csproj` from this repository root.
- Runtime targets `net6.0;net8.0;net10.0`; generator targets `netstandard2.0`; tests and sample target `net10.0`. PolySharp supplies required-member attributes on net6.0 and generator models on netstandard2.0.
- The existing xUnit + FluentAssertions suite contains 33 tests. TestTile.X can emit CS0649; generated constructors suppress the known CS8618 pattern locally. No separate lint/format configuration.
- Tests and sample reference the generator as an analyzer (`OutputItemType="Analyzer" ReferenceOutputAssembly="false"`). Runtime references it only to establish build order for packaging, without loading it as an analyzer.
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

- Declare a top-level, non-generic partial class deriving BehaviorBase and declaring at least one IBehavior-derived interface. Existing implementations are sealed partial. Sealing is a convention, not a diagnostic currently enforced by the extractor.
- Attributes: Behavior; FromComponent on ComponentRef<TComponent> fields; FromBehavior on collaborator fields; FromResource on external resource fields; RequiresComponent and ExcludesComponent (both allow multiple); BehaviorPriority for tiebreaks.
- FromBehavior shapes: TI -> One, TI? -> Optional, IReadOnlyList<TI>/IEnumerable<TI>/TI[] -> Many. A nullable collection is still Many and is assigned a non-null empty/result collection. Preserve this pinned behavior unless a paired runtime change is explicitly requested.
- Component conditions accept component types; behavior types trigger ARCHBEHAVIOR007. Other diagnostics ARCHBEHAVIOR001–006 validate partial/base/concrete/contracts/component field/injection target.
- BehaviorModelExtractor produces value-equatable models. BehaviorSourceEmitter emits a constructor, BindComponents, InjectDependencies, static Descriptor and a module initializer named RegisterBehaviorDescriptor, which calls BehaviorCatalog.Register.
- Keep WellKnownSymbols and GeneratedTypeNames hardcoded metadata names aligned with runtime types, including generic arities and the top-level DependencyCardinality enum. The generator has no runtime assembly reference.
- Interface extraction currently records directly declared interfaces only. Inherited contract discovery, implementation inheritance and inherited fields are incomplete. Do not claim they work or silently add inheritance rules during a naming-only change.

## Runtime invariants and known behavior

- Pools are per archetype, memoized by BehaviorRuntime.GetPool. Build applies component conditions, then fixed-point mandatory dependency availability, then specificity (RequiredComponents.Count + ExcludedComponents.Count) and priority selection.
- SurvivingDescriptors contains all survivors, not just single-value winners. Sparse/SparseList indices refer to this dense survivor order. BehaviorGraph must construct only these descriptors; dropped implementations must never run InjectDependencies.
- Construct every behavior first, then inject dependencies. InitialPoolSize is a prewarm count (default 8), not a maximum. Empty queues raise PoolExhausted and allocate another graph; Dispose returns it to the queue.
- GetBehavior(int) and the generic single-value path intentionally omit absence/bounds checks. Mandatory dependencies of survivors have a provider. TryGetBehavior and GetBehaviors are checked paths; Optional/Many must tolerate missing providers and out-of-range contract IDs.
- Keep the lookup asymmetry unless a runtime semantic change is explicitly requested. Non-empty GetBehaviors currently allocates arrays; caches are a separate change.
- The existing ambiguity bug is unchanged: ArchetypeBehaviorPool.HasUniqueBehavior checks presence instead of SparseUnique, so ForEach can visit ambiguous contracts. Lease/graph uniqueness uses SparseUnique. An ambiguity event alone does not reject a One dependency.
- BehaviorLease is a copyable ref struct; ownership checks are not implemented. Do not retain behavior references after moving/returning a lease, return it twice, or assume structural world changes are safe during a binding. Ordinary instance fields are reused across entities.
- Resource fields are injected once per graph construction, through Binding.GetResource<T>(). Exact dictionary type lookup, no assignability search, default on absence. Non-nullable fields do not enforce presence. The caller owns resource lifetime. The supplied dictionary is retained, not copied.
- Registration is process-global and mutable; the default Runtime references the catalog list. Immutable snapshots, concurrency and disposal policies are separate work. Descriptors are mutable records with required fields, not immutable values.

## Style and scope

- Runtime usings are wrapped in #region / #endregion, followed by file-scoped namespace Arch.Behaviors;. Preserve this style in renamed/new runtime files.
- Nullable annotations are enabled; generated source uses #nullable enable and global-qualified names.
- Preserve existing behavior during the naming migration. Fixes to ambiguity, inherited contracts, lease ownership, snapshots, resource semantics or threading require separate changes and appropriate verification.
- The old runtime hand-written example was removed in favor of the generated sample. Do not restore it.
- Do not reintroduce deleted CLAUDE.md, CONTEXT.md, docs/agents tracker scaffolding or assume a .scratch issue tracker. The user's naming strategy and this repository's direct documentation are the spec sources for this migration.

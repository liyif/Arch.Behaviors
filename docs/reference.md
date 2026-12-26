# Arch.Behaviors reference

Start with the [damage example](../README.md). This guide covers declaration rules, dependency resolution, pooling and package verification.

## Generator and runtime

The package includes `Arch.Behaviors.SourceGenerators.dll` under `analyzers/dotnet/cs/`. C# consumers discover the analyzer through NuGet. `build/Arch.Behaviors.props` provides the generator configuration. Set `ArchBehaviorsSkipGenerator=true` to opt out of generation.

For Pure ECS, supply Arch built with `Release-PureECS` to the application and its libraries. The same `Arch.Behaviors` package works with both Entity layouts. Defining `PURE_ECS` in the application alone does not change the Arch binary.

## Declare a behavior

```csharp
using Arch.Behaviors;
using Arch.Behaviors.Attributes;
using Arch.Core;

public struct GridPosition { public int X, Y; }

public interface IPosition : IBehavior {
    int X { get; set; }
    int Y { get; set; }
}

[Behavior]
[RequiresComponent(typeof(GridPosition))]
public sealed partial class GridPositionBehavior : BehaviorBase, IPosition {
    [FromComponent] private ComponentRef<GridPosition> _position;

    public int X {
        get => _position.Value.X;
        set => _position.Value.X = value;
    }
    public int Y {
        get => _position.Value.Y;
        set => _position.Value.Y = value;
    }
}
```

The generator emits the `BehaviorBindingContext` constructor, `BindComponents`, `ResolveExternalDependencies`, `ConnectBehaviors`, a static `Descriptor` and a module initializer that calls `BehaviorCatalog.Register` or the declared group catalogs. Consumer overrides use `protected`; an implementation in the runtime assembly uses `protected internal`.

## Borrow and access

```csharp
using var world = World.Create();
using var runtime = new BehaviorRuntime(world);
var entity = world.Create(new GridPosition { X = 1, Y = 2 });

using (var lease = runtime.Borrow(entity)) {
    lease.GetBehavior<IPosition>().X += 10;
}

runtime.ForEach<IPosition>(position => Console.WriteLine(position.X));
```

### Lifetime and access rules

- Return each `BehaviorLease` exactly once. Copies share a single borrow. After returning any copy, discard every copy. The hot path skips generation checks.
- Keep behavior and component references within the active binding. Ordinary behavior fields survive reuse. Store entity state in ECS components.
- Pass live entities and current archetypes from the runtime's World. Only use `MoveTo(entity)` within the lease's archetype. Borrow again after an archetype change. These preconditions are unchecked. A stale handle can silently target a different entity.
- `Borrow(archetype)` starts unbound. `BindChunk` selects a chunk and sets index zero. `MoveToIndex` only sets the index. Entity and component reads assume a valid binding.
- Serialize access to each Runtime. Defer structural edits that could move entities or invalidate chunks until after traversal and lease return, including edits from pool notifications. Discard cached archetypes and pools when their archetypes are removed.
- Keep World, provider and external resources alive while using the Runtime. Return outstanding leases before closing it. Use `await using` when cleanup is asynchronous.

### Parallel traversal

```csharp
var report = runtime.ParallelForEach<IPosition>(
    static position => position.X += 1,
    maxDegreeOfParallelism: 4);
```

Use this synchronous API only when callbacks can run concurrently in any order. **The caller must ensure thread safety of shared services, resources, captured state and any cross-entity access.** Scoped and singleton dependencies may be shared across workers. Keep structural changes outside the pass. Do not call back into the same Runtime, retain behavior references or pass an async lambda.

The calling thread borrows graphs, resolves dependencies and returns graphs after all workers finish. Each chunk range has an exclusive graph. The default degree (`-1`) uses the processor count. A positive limit bounds concurrent work across all archetypes. Each synchronous pool can grow up to that many participating graphs, limited by its chunk count. Prewarm async-only pools with `PrepareAsync`. One ready graph can process an entire archetype. Skips use the same report as `ForEach`. Callback failures surface as `AggregateException` after workers stop. Completed writes remain in place.

## Field sources and conditions

| Attribute | Purpose |
|---|---|
| `[Behavior]` | Marks a top-level partial class derived from `BehaviorBase`. See [implementation templates](#implementation-templates) for inheritance and generics. |
| `[FromComponent]` | Binds a `ComponentRef<TComponent>` field to the current chunk's component array. Missing components exclude the implementation. |
| `[FromBehavior]` | Injects another behavior contract as one, optional or many dependencies. |
| `[FromResource]` | Injects an externally supplied object by its exact registered type. |
| `[FromService]` | Resolves an external service through a caller-supplied IServiceProvider; non-nullable fields require registration. |
| `[RequiresComponent(typeof(T))]` | Requires the archetype to contain component T. Multiple declarations aggregate. |
| `[ExcludesComponent(typeof(T))]` | Excludes the implementation when the archetype contains component T. |
| `[BehaviorPriority(n)]` | Chooses the higher priority on the undominated condition frontier. |

`[FromBehavior]` supports these shapes:

| Field type | Cardinality | No provider |
|---|---|---|
| `TI` | `DependencyCardinality.One` | Drops the dependent implementation through the fixed-point cascade. |
| `TI?` | `Optional` | Injects null. |
| `IReadOnlyList<TI>`, `IEnumerable<TI>`, `TI[]` | `Many` | Injects an empty collection. |

A nullable collection declaration, such as `TI[]?`, still means `Many` and receives a non-null collection. Ordinary Many contains healthy providers only. Use `[FromBehavior(RequireAll = true)]` on a collection when every structurally eligible provider must succeed; an empty planned set is valid. One ambiguity blocks its consumer; Optional ambiguity injects null with diagnostics.

## Typed groups and Microsoft DI

The generic `[BehaviorGroup<TGroup>]` attribute requires C# 11. In C# 10, pass descriptors explicitly. Use `[Behavior(AutoRegister = false)]` on implementations that should stay out of the default catalog.

```csharp
using var combat = new BehaviorRuntime<Combat>(world, descriptors: new[] {
    DamageBehavior.Descriptor, StandardDamageRule.Descriptor, CappedDamageRule.Descriptor
});
```

The behavior types in this example come from the [quick start](../README.md). Define the group marker as `public sealed class Combat { }`.

Place `[Behavior, BehaviorGroup<Combat>]` on a concrete implementation to register it only in the Combat catalog. Use multiple group attributes for shared implementations. Each `BehaviorRuntime<TGroup>` has independent plans, pools and instances over the supplied World. The untyped runtime uses the default catalog. Direct construction works without a DI package.

Register each runtime with its usual Microsoft DI lifetime. A scoped system can reuse its runtimes and graph pools for an entire match.

```csharp
using var world = World.Create();
await using var provider = new ServiceCollection()
    .AddSingleton(world)
    .AddScoped<BattleLog>()
    .AddSingleton(new BehaviorOptions<Combat> {
        InitialPoolSize = 1,
        Resources = new Dictionary<Type, object> { [typeof(DamageAmount)] = new DamageAmount(12) }
    })
    .AddScoped<BehaviorRuntime<Combat>>()
    .AddScoped<BehaviorRuntime<Display>>()
    .AddScoped<BattleSystem>()
    .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

await using var scope = provider.CreateAsyncScope();
var system = scope.ServiceProvider.GetRequiredService<BattleSystem>();
system.Tick();
system.Tick();
```

Use `AddScoped<BehaviorRuntime>()` for the default catalog. Open generic registration works too, e.g. `services.AddScoped(typeof(BehaviorRuntime<>), typeof(BehaviorRuntime<>))`. Register `BehaviorOptions` or `BehaviorOptions<TGroup>` only to customize the corresponding runtime. Leaving `Descriptors` null selects its catalog. An explicit sequence replaces that catalog, including when empty.

A singleton runtime uses the root provider and requires a singleton World and root-safe services. A scoped runtime uses its resolving scope and can share a singleton World or use a scoped World. The host owns the scope. Return leases before closing it and use async disposal for async-only dependencies. Services first resolved during graph construction can be disposed before behaviors. Run any shutdown work that needs them while the scope is still active. See the [working example](../Arch.Behaviors.Sample/BehaviorGroupsDemo.cs) and [group and lifetime guide](di-groups.zh-CN.md).

## Standard DI services

Pass a built provider or a scope's provider through `services:`. The runtime accepts the BCL `IServiceProvider` interface and adds no dependency on a DI container. The sample uses `Microsoft.Extensions.DependencyInjection`:

```csharp
using var provider = new ServiceCollection()
    .AddScoped<VisitCounter>()
    .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
using var scope = provider.CreateScope();
using var world = World.Create();
using var runtime = new BehaviorRuntime(world, services: scope.ServiceProvider);
```

In a `[Behavior]` implementation:

```csharp
[FromService] private VisitCounter _counter;       // Required; failure makes this behavior unavailable.
[FromService] private IVisitObserver? _observer;    // Optional; absent registration yields null.
```

The provider constructs ordinary services and owns their disposal. Service fields resolve once per graph, including prewarming; moving entities or returning/rerenting a graph does not resolve again. A transient service is therefore retained by its graph, not recreated per entity or borrow. Keep the provider scope alive throughout all runtime use. The runtime does not create or dispose scopes, and field injection cannot automatically validate every captured lifetime. Required service failures disable their consumer and strong dependents. Optional service failures inject default values and remain visible in the graph report. Cancellation and infrastructure failures abort the operation.

Collections such as `IEnumerable<T>` use the provider's normal semantics. Arch.Behaviors does not convert arrays or IReadOnlyList<T> into provider collections. Resource dictionary entries and service registrations are independent.

## Resources

Set `BehaviorOptions.Resources` to an `IReadOnlyDictionary<Type, object>`. When supplying an explicit descriptor list, you can also pass `resources:` directly. The type-to-object mapping is copied into a read-only snapshot. Objects retain caller ownership. Generated resource injection looks up `typeof(T)` exactly and casts the result; it does not search assignable types or construct resources.

`[FromResource]` fields are assigned when a graph is created, including initial pool prewarming. Renting or moving a graph does not reinject them. Reference-type resources can be shared across behaviors and runtimes; value-type resources are copied. The caller owns resource lifetime and disposal. Non-nullable fields require a non-null resource, validated before any behavior factory runs. Nullable fields permit absence or null. Wrong mapping types are rejected at Runtime construction. Missing required resources statically block only their consumer and strong dependents, before their factories execute.

## Inspect resolution without constructing objects

Call runtime.Explain(archetype) to obtain a cached, immutable report of component conditions, excluded implementations, mandatory-dependency provider links, dependency field sources and contract states. Explain does not construct a graph, resolve services or raise pool events. The pool consumes this same plan.

Generated metadata uses schema 5; cross-assembly templates use schema 2. Rebuild all behavior and template assemblies when upgrading from alpha4. Rebuild declarations with the matching generator when upgrading from 0.2.0; old schema descriptors are rejected explicitly. [Behavior(AutoRegister = false)] generates a complete Descriptor without automatic module registration, for explicit composition roots.

Descriptors allocates detached declaration copies; use Explain for repeated inspection. Explain includes static issues and strong provider edges. CanInstantiate is a compatibility property that is always true: a healthy subset, including an empty degraded graph, can be published. Inspect StaticIssues and actual assembly reports to validate capabilities.

## Resolution and pooling

On first access to an archetype, BehaviorRuntime compiles a reusable pure plan; ArchetypeBehaviorPool consumes it:

1. Excludes implementations whose component dependencies, requirements or exclusions are unsatisfied.
2. Repeatedly excludes implementations with unavailable mandatory behavior dependencies.
3. Normalizes explicit and injected component requirements; removes candidates dominated by strictly more specific required/excluded sets, then applies Priority to the frontier.
4. Builds `SurvivingDescriptors` and sparse lookup tables. Each graph constructs only surviving implementations, then injects dependencies.

Single-value selection is frozen before factories run. A failed winner is not replaced by a healthy lower-priority candidate, and ambiguity does not disappear when only one candidate constructs successfully. `GetBehaviors<T>()` returns all healthy providers in frozen directory order, including healthy single-value losers. Explicit descriptor order is preserved; automatic catalog order is sorted by assembly/type identity.

Each archetype has one plan and one pool. Each graph has an immutable healthy subset and `Report`; different graphs in the same pool can have different health. Construction failures and required external dependency failures propagate only along One and RequireAll edges. Optional and ordinary Many degrade. Only fully connected objects are published. Healthy providers remain queryable even when their consumers fail.

`TryGetBehavior<T>()` returns false/null for Missing, Ambiguous and Unavailable. `GetBehaviorStatus<T>()` distinguishes these from Ready. `GetBehavior<T>()` throws a contextual query error for every non-Ready state. Graph/Lease `HasUniqueBehavior` means Ready; pool `HasUniqueCandidate` describes the static plan only. Checked raw integer queries retain absent sentinel behavior for unknown/negative IDs.

Synchronous pools prewarm one graph per archetype on first use. Nested borrows grow the pool as needed. Set `BehaviorOptions.InitialPoolSize` to prewarm more or use `Prepare(archetype, count)` to top up a specific pool. Async-only plans require `PrepareAsync`. GetBehaviors uses per-graph read-only caches; each array field gets its own snapshot. Entity/component access requires MoveTo or low-level binding; return clears that state.

`Borrow<TContract>` / `TryBorrow<TContract>` select an idle graph whose selected provider is Ready, using the same full plan and pool. If idle degraded graphs exist but none have that capability, these calls return/throw a specific unavailable or busy reason and do not retry factories. `ForEach<TContract>` skips unavailable/ambiguous archetypes and returns an iteration report. Business callback exceptions propagate after returning the lease; they do not change DI health.

Prepare/PrepareAsync return reports of actual idle graph observations. `Prepare(0)` performs static validation without factories or provider calls; zero observations cannot pass strict capability validation. Use `report.RequireReady<T>()` or `ThrowIfIncomplete()` for explicit startup requirements. Cancellation/infrastructure errors roll back only the new preparation batch.

`RepairAsync(archetype)` requires all runtime leases to be returned. It constructs replacements for graphs with retryable faults and accepts only candidates that preserve every ready implementation and resolved optional external field while adding at least one. Old graphs remain intact before commit; discarded candidates are cleaned. Replaced behavior instance state resets, so persistent game state belongs in ECS/services. Static resource or registration changes require a new Runtime.

Use using/await using for Runtime. Active leases prevent closing; synchronous close refuses actual async-only owned instances. Runtime owns behaviors only, never services, resources, provider scopes or World. Cleanup is attempted at most once per adopted instance and continues after exceptions. Behavior cleanup must tolerate partial field initialization. External Binding resolution methods are construction-only; inject a business factory/accessor for dynamic service lookup.

AssemblyCompleted and legacy pool notifications run after publication with reentry blocked. Ordinary observer errors are collected in preparation/repair reports and LastNotificationErrors, rather than invalidating published graphs.

## Diagnostics

All diagnostics have Error severity. The public IDs changed with the package identity:

| Current ID | Former ID | Trigger |
|---|---|---|
| ARCHBEHAVIOR001 | ARCHBEAN001 | Implementation is not partial. |
| ARCHBEHAVIOR002 | ARCHBEAN002 | Implementation does not derive from BehaviorBase. |
| ARCHBEHAVIOR003 | ARCHBEAN003 | Declaration is static. |
| ARCHBEHAVIOR004 | ARCHBEAN004 | Implementation declares no IBehavior-derived contract. |
| ARCHBEHAVIOR005 | ARCHBEAN005 | FromComponent field is not ComponentRef<T>. |
| ARCHBEHAVIOR006 | ARCHBEAN006 | FromBehavior field does not target a supported behavior contract shape. |
| ARCHBEHAVIOR007 | ARCHBEAN007 | A component condition references a behavior type. |
| ARCHBEHAVIOR008–014 | — | Invalid fields, sources, declarations, constructors, conditions or template protocol. |
| ARCHBEHAVIOR015 | — | RequireAll is used on a non-collection Behavior field. |
| ARCHBEHAVIOR016 | — | Group membership declared on an abstract or generic class. |
| ARCHBEHAVIOR017 | — | An ordinary base class declares an injection field without `[Behavior]`. |

Update diagnostic suppression/severity configuration to the new IDs. Historical release tracking is retained.

## Project layout

- `Arch.Behaviors/`: runtime, targeting `net6.0;net8.0;net10.0`. Builds against Arch 2.1.0 and uses PolySharp. CI also exercises the compiled runtime with Arch 3.2.0. It has a build-order-only generator reference; the generator does not run on the runtime's own compilation.
- `Arch.Behaviors.SourceGenerators/`: incremental generator, targeting `netstandard2.0`. No runtime assembly reference; fully qualified runtime names are kept explicitly in the generator.
- `Arch.Behaviors.Tests/`: xUnit and FluentAssertions tests, targeting `net10.0`, with an analyzer-style generator reference.
- `Arch.Behaviors.Tests.TemplateLibrary/`: independent net8/net10 assembly for hidden component/contract and private template-field regressions.
- `Arch.Behaviors.Sample/`: runnable gameplay, services, groups, resilience and async scenarios, with generated declarations and explicit composition roots. See the [sample guide](../Arch.Behaviors.Sample/README.md).

Run the sample without arguments for all scenarios, or append `-- gameplay`, `-- services`, `-- groups`, `-- resilience` or `-- async`. Each scenario checks its expected outcomes and can run independently. It covers component-driven polymorphism, One/Optional/Many/RequireAll, priority and exclusions, status traversal, template resources and scoped services, fault reports and explicit repair, and async-only preparation/cleanup. Runtime and standalone generator packages can be built. `net6.0` uses PolySharp for required-member metadata; `net8.0` and `net10.0` provide the relevant attributes natively.

## Build and verify

Build and test with the .NET 10 SDK. The isolated package checks also use the .NET 6 and 8 runtimes and Python 3. Run from the repository root.

```bash
dotnet build Arch.Behaviors.sln -c Release
dotnet test Arch.Behaviors.sln -c Release --no-build
dotnet run --project Arch.Behaviors.Sample -c Release --no-build
dotnet run --project benchmarks/Arch.Behaviors.DamageBenchmarks -c Release -- --verify
python3 scripts/verify-packages.py --arch-version 3.2.0
```

The last command packs the runtime and standalone generator, verifies their contents, then runs the quick start on .NET 6 with default C# settings and independent .NET 8 and .NET 10 consumers including a cross-assembly DI scenario. It prints the output directory containing `feed/` and `verification.json`. The [CI workflow](../.github/workflows/verify.yml) saves these files without publishing packages.

## Implementation templates

An abstract `[Behavior]` class exports a `Template` and needs no business contract. A concrete class exports a `Descriptor` with its own factory and must implement or inherit a business contract. An unsealed concrete class exports both. Each non-generic concrete class registers independently by default. Use `[Behavior(AutoRegister = false)]` on a base implementation if only its descendants should register.

```csharp
[Behavior]
public abstract partial class PositionedBehavior : BehaviorBase {
    [FromComponent] private ComponentRef<GridPosition> _position;
    protected int CurrentX => _position.Value.X;
}

public interface IReadablePosition : IBehavior { int X { get; } }

[Behavior]
public sealed partial class ReadablePositionBehavior : PositionedBehavior, IReadablePosition {
    public int X => CurrentX;
}
```

Each generated layer binds its own fields. Layers without local work inherit the existing method. Private and same-named fields retain their declaring types. An ordinary intermediate class can add business logic or interfaces. Give it an accessible constructor that forwards `BehaviorBindingContext` to its base. Put injection fields, component conditions and priority on marked layers.

Required and excluded conditions compose as sets. The nearest explicit priority wins. Across assemblies, the generator reads schema-2 template metadata. Private component types and contracts stay in the declaring assembly. An incompatible base produces ARCHBEHAVIOR014.

### Generic implementations

The generator emits bindings and factories for generic implementations. You choose the type arguments. For example, with `Health` and `Mana` components, the following proxy registers `IValue<Health>` automatically.

```csharp
public interface IValue<T> : IBehavior { ref T Value { get; } }

[Behavior]
public partial class ValueBehavior<T> : BehaviorBase, IValue<T> where T : struct {
    [FromComponent] private ComponentRef<T> _value;
    public ref T Value => ref _value.Value;
}

[Behavior]
public sealed partial class HealthBehavior : ValueBehavior<Health> { }
```

Register a second closed implementation at startup before creating the runtime.

```csharp
BehaviorCatalog.Register(ValueBehavior<Mana>.Descriptor);
```

For a group, put `[BehaviorGroup<Combat>]` on the proxy or call `BehaviorCatalog<Combat>.Register(ValueBehavior<Mana>.Descriptor)`. You can also supply closed descriptors directly to the runtime. Registering both a proxy and its base for the same contract can produce an ambiguous match.

Generic classes never auto-register. A sealed generic implementation supports manual registration only. The runtime receives closed types and never infers type arguments from an archetype. Fields such as `[FromBehavior] IValue<T>?` and `[FromBehavior] IReadOnlyList<IValue<T>>` keep the usual Optional and Many rules. A bare type parameter is not a behavior interface.

The generator diagnoses component conflicts it can see. Cross-assembly attributes cannot express `typeof(T)`, so the closed template carries those bindings and runtime configuration catches any remaining conflicts.

## Runtime performance

Warm capability borrowing has a constant-time path when the queue head is Ready. Mixed-health queues retain ordered scanning. ForEach uses a per-call pooled snapshot; fully matching warmed traversal allocates only its immutable report, while skipped-archetype data has an additional result cost.

See the [benchmark guide](../benchmarks/README.md) for reproducible workloads and the [damage simulation results](damage-benchmark.zh-CN.md) for comparisons with Arch queries and measurements of prewarming costs.

# Arch.Behaviors

Composable behavior objects over the [Arch](https://github.com/genaray/Arch) ECS. Define business contracts such as `IPosition` or `IDamageable`, implement them with `[Behavior]`, and compose collaborators with `[FromBehavior]`. Implementations are selected per archetype from component requirements and exclusions.

**0.3.0-beta1** · [MIT](LICENSE) · Runtime for .NET 6, 8 and 10 · Source generator for .NET Standard 2.0

[Beta migration notes](CHANGELOG.md) · [Sample scenarios](Arch.Behaviors.Sample/README.md) · [中文文档](docs/README.md)

## Install

Use the `Arch.Behaviors` package from a feed containing the beta. For a local build, see [Build and verify](#build-and-verify) and add the generated `feed/` directory to your NuGet sources.

```bash
dotnet add package Arch.Behaviors --version 0.3.0-beta1
```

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
| `[Behavior]` | Marks a top-level sealed partial class deriving BehaviorBase, a mutable partial struct, or a non-generic abstract partial class template. |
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

## Struct implementations and generic dependencies

A `[Behavior] partial struct` implements its business interface directly. The generator supplies `Binding` and automatic layout. Structs cannot implement `IDisposable` or `IAsyncDisposable`. Store persistent state in components or shared services.

```csharp
[Behavior]
public sealed partial class DamageBehavior<TArmor> : BehaviorBase, IDamageable
    where TArmor : IArmor {
    [FromBehavior] private TArmor? _armor;
    public float Mitigate(float hit) => _armor?.Mitigate(hit) ?? hit;
}
```

Register `DamageBehavior.Descriptor` explicitly or use automatic registration. The generator reserves the matching non-generic name. Each type parameter must bind one closed business interface through a single-value field. The plan closes it over the selected implementation per archetype. Interface fields, collections and queries share one box per struct per graph. Generic value fields receive independent copies after reference injection. Changing chunks rebinds each copy in place.

With only the interface constraint, an optional field falls back to the interface and null if selection is missing or ambiguous. A selected struct makes this field a strong dependency because its storage cannot represent null. An explicit `struct` or `class` constraint requires a unique matching type even for optional fields. With `where T : struct, IArmor`, `T?` has nullable storage and can stay empty if assembly fails. Inspect `Explain(archetype).StaticIssues` for closure failures. See [generic binding rules](docs/generic-behaviors.zh-CN.md) for details.

## Typed groups and Microsoft DI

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

A singleton runtime uses the root provider and requires a singleton World and root-safe services. A scoped runtime uses its resolving scope and can share a singleton World or use a scoped World. The host owns the scope. Return leases before closing it and use async disposal for async-only dependencies. Services first resolved during graph construction can be disposed before behaviors. Run any shutdown work that needs them while the scope is still active. See the [working example](Arch.Behaviors.Sample/BehaviorGroupsDemo.cs) and [group and lifetime guide](docs/di-groups.zh-CN.md).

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

Generated metadata uses schema 6 and cross-assembly templates use schema 2. Rebuild all behavior and template assemblies with the matching generator. [Behavior(AutoRegister = false)] generates a complete Descriptor without automatic module registration, for explicit composition roots.

Descriptors allocates detached declaration copies; use Explain for repeated inspection. Explain includes static issues and strong provider edges. CanInstantiate is a compatibility property that is always true: a healthy subset, including an empty degraded graph, can be published. Inspect StaticIssues and actual assembly reports to validate capabilities.

## Resolution and pooling

On first access to an archetype, BehaviorRuntime compiles a reusable pure plan; ArchetypeBehaviorPool consumes it:

1. Excludes implementations whose component dependencies, requirements or exclusions are unsatisfied.
2. Repeatedly excludes implementations with unavailable mandatory behavior dependencies.
3. Normalizes explicit and injected component requirements; removes candidates dominated by strictly more specific required/excluded sets, then applies Priority to the frontier.
4. Builds `SurvivingDescriptors` and sparse lookup tables. Each graph constructs only surviving implementations, then injects dependencies.

Single-value selection is frozen before factories run. A failed winner is not replaced by a healthy lower-priority candidate, and ambiguity does not disappear when only one candidate constructs successfully. `GetBehaviors<T>()` returns all healthy providers in frozen directory order, including healthy single-value losers. Explicit descriptor order is preserved; automatic catalog order is sorted by assembly/type identity.

Each archetype has one plan and one pool. Each graph has an immutable healthy subset and `Report`; different graphs in the same pool can have different health. Construction failures and required external dependency failures propagate along One, RequireAll and non-nullable specialized value edges. Nullable fields and ordinary Many degrade. Only fully connected objects are published. Healthy providers remain queryable even when their consumers fail.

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
| ARCHBEHAVIOR002 | ARCHBEAN002 | Class does not derive from BehaviorBase. |
| ARCHBEHAVIOR003 | ARCHBEAN003 | Concrete implementation is not sealed, or declaration is static. |
| ARCHBEHAVIOR004 | ARCHBEAN004 | Implementation declares no IBehavior-derived contract. |
| ARCHBEHAVIOR005 | ARCHBEAN005 | FromComponent field is not ComponentRef<T>. |
| ARCHBEHAVIOR006 | ARCHBEAN006 | FromBehavior field does not target a supported behavior contract shape. |
| ARCHBEHAVIOR007 | ARCHBEAN007 | A component condition references a behavior type. |
| ARCHBEHAVIOR008–014 | — | Invalid fields, sources, declarations, constructors, conditions or template protocol. |
| ARCHBEHAVIOR015 | — | RequireAll is used on a non-collection Behavior field. |
| ARCHBEHAVIOR016 | — | Group membership declared on an abstract template. |
| ARCHBEHAVIOR017 | — | Unsupported generic dependency shape or contract constraint. |
| ARCHBEHAVIOR018 | — | Struct implements a disposal interface. |

Update diagnostic suppression/severity configuration to the new IDs. Historical release tracking is retained.

## Project layout

- `Arch.Behaviors/`: runtime, targeting `net6.0;net8.0;net10.0`. Builds against Arch 2.1.0 and uses PolySharp. CI also exercises the compiled runtime with Arch 3.2.0. It has a build-order-only generator reference; the generator does not run on the runtime's own compilation.
- `Arch.Behaviors.SourceGenerators/`: incremental generator, targeting `netstandard2.0`. No runtime assembly reference; fully qualified runtime names are kept explicitly in the generator.
- `Arch.Behaviors.Tests/`: xUnit and FluentAssertions tests, targeting `net10.0`, with an analyzer-style generator reference.
- `Arch.Behaviors.Tests.TemplateLibrary/`: independent net8/net10 assembly for hidden component/contract and private template-field regressions.
- `Arch.Behaviors.Sample/`: runnable gameplay, services, groups, resilience and async scenarios, with generated declarations and explicit composition roots. See the [sample guide](Arch.Behaviors.Sample/README.md).

Run the sample without arguments for all scenarios, or append `-- gameplay`, `-- services`, `-- groups`, `-- resilience` or `-- async`. Each scenario checks its expected outcomes and can run independently. It covers component-driven polymorphism, One/Optional/Many/RequireAll, priority and exclusions, status traversal, template resources and scoped services, fault reports and explicit repair, and async-only preparation/cleanup. Runtime and standalone generator packages can be built. `net6.0` uses PolySharp for required-member metadata; `net8.0` and `net10.0` provide the relevant attributes natively.

## Build and verify

Build and test with the .NET 10 SDK. The isolated package checks also use the .NET 8 runtime and Python 3. Run from the repository root.

```bash
dotnet build Arch.Behaviors.sln -c Release
dotnet test Arch.Behaviors.sln -c Release --no-build
dotnet run --project Arch.Behaviors.Sample -c Release --no-build
dotnet run --project benchmarks/Arch.Behaviors.DamageBenchmarks -c Release -- --verify
python3 scripts/verify-packages.py
```

The last command packs the runtime and standalone generator, verifies their contents, then runs independent .NET 8 and .NET 10 consumers including a cross-assembly DI scenario. It prints the output directory containing `feed/` and `verification.json`. The [CI workflow](.github/workflows/verify.yml) saves these files without publishing packages.

## Implementation templates

A top-level, non-generic `[Behavior] abstract partial class` is a reusable template. It has no factory or module registration and need not declare a business contract. Concrete `[Behavior] sealed partial` implementations compose their immediate template metadata; each generated constructor, component binder, external resolver and Behavior connector calls its base once. Private and same-named fields in different layers retain separate declaration identities.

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

Required/excluded conditions compose as sets. Priority comes from the nearest explicit declaration. Inherited conditions that conflict are diagnosed. Cross-assembly templates export immutable schema-2 Template metadata and a generated interoperability attribute; incompatible or incomplete bases produce ARCHBEHAVIOR014, requiring a rebuild with the matching generator. Private ancestor component types and contracts stay in the ancestor's metadata; downstream source need not name them. Deriving from a concrete behavior, generic templates and nested declarations is unsupported.

Authoring errors ARCHBEHAVIOR008–015 cover unwritable fields, multiple injection sources, unsupported declarations, external behavior targets, reserved binding constructors, conflicting conditions incompatible template bases and RequireAll on non-collection fields. Nullable FromBehavior collection elements are invalid; nullable outer collections still mean Many.

## Runtime performance

Warm capability borrowing has a constant-time path when the queue head is Ready. Mixed-health queues retain ordered scanning. ForEach uses a per-call pooled snapshot; fully matching warmed traversal allocates only its immutable report, while skipped-archetype data has an additional result cost.

See the [benchmark guide](benchmarks/README.md) for reproducible workloads and the [damage simulation results](docs/damage-benchmark.zh-CN.md) for comparisons with Arch queries and measurements of prewarming costs.

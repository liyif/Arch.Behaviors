# Arch.Behaviors

Composable behavior objects over the [Arch](https://github.com/genaray/Arch) ECS. Define business contracts such as `IPosition` or `IDamageable`, implement them with `[Behavior]`, and compose collaborators with `[FromBehavior]`. Implementations are selected per archetype from component requirements and exclusions.

**Status: `0.3.0-alpha5` (local-failure DI redesign).** This is the breaking naming successor to Arch.Bean. The runtime targets `net6.0`, `net8.0` and `net10.0`; the generator targets `netstandard2.0`. Frozen resolution, local failure isolation, explicit repair and owned behavior cleanup are implemented; abstract implementation templates are implemented. The source is prepared for packaging; this repository does not establish that the new package has been published.

## Install

Once the new package is published, consumers reference `Arch.Behaviors` alone:

```bash
dotnet add package Arch.Behaviors --version 0.3.0-alpha5
```

The package includes `Arch.Behaviors.SourceGenerators.dll` under `analyzers/dotnet/cs/`. C# consumers discover the analyzer through NuGet. `build/Arch.Behaviors.props` provides the generator configuration. Set `ArchBehaviorsSkipGenerator=true` to opt out of generation.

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

A `BehaviorLease` borrows a reusable `BehaviorGraph`. Its behaviors access the current entity through their shared `Binding`. Moving the lease changes which entity those same objects represent. Copies share one borrow, which must be returned exactly once. After any copy is disposed, no copy may be used or disposed again. Query and movement APIs do not validate lease generations; non-default active leases and valid bindings are caller preconditions. Do not retain a behavior after moving or returning its lease, or store per-entity state in ordinary behavior fields. Keep entity state in ECS components. Borrow(Entity) and MoveTo(Entity) validate world ownership and entity liveness. MoveTo also requires the entity to remain in the lease’s archetype; borrow a new lease for another archetype. Structural changes while a binding is in use still require care. Entity/component reads require a bound graph and an active lease; these preconditions are not checked on each access. BindChunk resets EntityIndex to zero; MoveToIndex only assigns the index and may be called before binding, but does not itself bind component arrays. IsBound remains available for observation.

## Field sources and conditions

| Attribute | Purpose |
|---|---|
| `[Behavior]` | Marks a sealed partial implementation or abstract partial template deriving BehaviorBase. Types are top-level and non-generic. |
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

Collections such as `IEnumerable<T>` use the provider's normal semantics. Arch.Behaviors does not convert arrays or IReadOnlyList<T> into provider collections. Resource dictionary entries and service registrations are independent. See `docs/di-integration.md` for the design decision and verification.

## Resources

Pass an `IReadOnlyDictionary<Type, object>` to the `resources` constructor argument. The type-to-object mapping is copied into a read-only snapshot. Objects retain caller ownership. Generated resource injection looks up `typeof(T)` exactly and casts the result; it does not search assignable types or construct resources.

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

`initialPoolSize` defaults to 8 prewarmed graphs and is not a capacity limit. Empty sync-cleanable pools expand; async-only plans require PrepareAsync. GetBehaviors uses per-graph read-only caches; each array field gets its own snapshot. Entity/component access requires MoveTo or low-level binding; return clears that state.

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
| ARCHBEHAVIOR003 | ARCHBEAN003 | Concrete implementation is not sealed, or declaration is static. |
| ARCHBEHAVIOR004 | ARCHBEAN004 | Implementation declares no IBehavior-derived contract. |
| ARCHBEHAVIOR005 | ARCHBEAN005 | FromComponent field is not ComponentRef<T>. |
| ARCHBEHAVIOR006 | ARCHBEAN006 | FromBehavior field does not target a supported behavior contract shape. |
| ARCHBEHAVIOR007 | ARCHBEAN007 | A component condition references a behavior type. |
| ARCHBEHAVIOR008–014 | — | Invalid fields, sources, declarations, constructors, conditions or template protocol. |
| ARCHBEHAVIOR015 | — | RequireAll is used on a non-collection Behavior field. |
| ARCHBEHAVIOR016 | — | Group membership declared on an abstract template. |

Update diagnostic suppression/severity configuration to the new IDs. Historical release tracking is retained.

## Project layout

- `Arch.Behaviors/`: runtime, targeting `net6.0;net8.0;net10.0`. References Arch 2.1.0 and PolySharp. It has a build-order-only generator reference; the generator does not run on the runtime's own compilation.
- `Arch.Behaviors.SourceGenerators/`: incremental generator, targeting `netstandard2.0`. No runtime assembly reference; fully qualified runtime names are kept explicitly in the generator.
- `Arch.Behaviors.Tests/`: xUnit and FluentAssertions tests, targeting `net10.0`, with an analyzer-style generator reference.
- `Arch.Behaviors.Tests.TemplateLibrary/`: independent net8/net10 assembly for hidden component/contract and private template-field regressions.
- `Arch.Behaviors.Sample/`: runnable gameplay, services, groups, resilience and async scenarios, with generated declarations and explicit composition roots. See the [sample guide](Arch.Behaviors.Sample/README.md).

Run the sample without arguments for all scenarios, or append `-- gameplay`, `-- services`, `-- groups`, `-- resilience` or `-- async`. Each scenario checks its expected outcomes and can run independently. It covers component-driven polymorphism, One/Optional/Many/RequireAll, priority and exclusions, status traversal, template resources and scoped services, fault reports and explicit repair, and async-only preparation/cleanup. Runtime and standalone generator packages can be built. `net6.0` uses PolySharp for required-member metadata; `net8.0` and `net10.0` provide the relevant attributes natively.

## Build and verify

Use a .NET 10 SDK:

```bash
dotnet build Arch.Behaviors.sln
dotnet test Arch.Behaviors.sln
dotnet run --project Arch.Behaviors.Sample/Arch.Behaviors.Sample.csproj
dotnet pack Arch.Behaviors/Arch.Behaviors.csproj -c Release
dotnet pack Arch.Behaviors.SourceGenerators/Arch.Behaviors.SourceGenerators.csproj -c Release
python3 scripts/verify-packages.py
```

The test suite covers configuration/plan isolation, strict resolution, services/resources, immutable collections, lifetimes, graph reuse and simultaneous borrow isolation, entity identity and same-/cross-assembly templates, plus generator diagnostics. Declared business contracts include transitive parent interfaces, with diamond duplicates removed and IBehavior excluded as a marker. Abstract implementation templates and inherited private fields are supported through generated composition; generic/nested templates and deriving from concrete behaviors are unsupported. Registration is process-global and mutable; each BehaviorRuntime captures a membership snapshot at construction, so late registrations apply to new runtimes. Execution metadata is deep-frozen; public Descriptors returns detached declaration copies. Duplicate concrete implementation registrations and inconsistent type/ID metadata are rejected. The runtime is not synchronized for concurrent use.

The full type/member migration reference is in `docs/naming-strategy.zh-CN.md`; the retained test scope is in `docs/testing-targets.md`.

The current correctness fixes and acceptance criteria are recorded in `docs/runtime-correctness.md`.

The current DI design is in [docs/di-redesign.zh-CN.md](docs/di-redesign.zh-CN.md); the original strict strategy remains historical in docs/di-strategy.zh-CN.md. Current breaking changes and the complete acceptance mapping are in [docs/di-migration.zh-CN.md](docs/di-migration.zh-CN.md).

Current verification is recorded in [docs/di-redesign-implementation.zh-CN.md](docs/di-redesign-implementation.zh-CN.md); docs/di-implementation-plan.zh-CN.md retains alpha4 history.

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

Warm capability borrowing has a constant-time path when the queue head is Ready. Mixed-health queues retain ordered scanning. Archetype ownership uses the current World's signature lookup and reference identity. ForEach uses a per-call pooled snapshot; fully matching warmed traversal allocates only its immutable report, while skipped-archetype data has an additional result cost. These changes preserve the alpha5 resolution and lifetime rules.

See the [benchmark guide](benchmarks/README.md) for reproducible workloads and both source snapshots, and the [optimization implementation record](docs/optimization-implementation.zh-CN.md) for measured results and remaining limits.

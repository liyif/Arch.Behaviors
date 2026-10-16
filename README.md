# Arch.Behaviors

Composable behavior objects over the [Arch](https://github.com/genaray/Arch) ECS. Define business contracts such as `IPosition` or `IDamageable`, implement them with `[Behavior]`, and compose collaborators with `[FromBehavior]`. Implementations are selected per archetype from component requirements and exclusions.

**Status: `0.3.0-alpha4` (complete DI strategy implemented).** This is the breaking naming successor to Arch.Bean. The runtime targets `net6.0`, `net8.0` and `net10.0`; the generator targets `netstandard2.0`. Strict resolution, resource validation and deterministic behavior cleanup are implemented; abstract implementation templates are implemented. The source is prepared for packaging; this repository does not establish that the new package has been published.

## Install

Once the new package is published, consumers reference `Arch.Behaviors` alone:

```bash
dotnet add package Arch.Behaviors --version 0.3.0-alpha4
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

The generator emits the `BehaviorBindingContext` constructor, `BindComponents`, `InjectDependencies`, a static `Descriptor` and a module initializer that calls `BehaviorCatalog.Register`. Consumer overrides use `protected`; an implementation in the runtime assembly uses `protected internal`.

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

A `BehaviorLease` borrows a reusable `BehaviorGraph`. Its behaviors access the current entity through their shared `Binding`. Moving the lease changes which entity those same objects represent. Copies share one borrow: disposing any copy ends that borrow, repeated or stale disposal is harmless, and operations through a returned/default/stale lease throw ObjectDisposedException. Do not retain a behavior after moving or returning its lease, or store per-entity state in ordinary behavior fields. Keep entity state in ECS components. Borrow(Entity) and MoveTo(Entity) validate world ownership and entity liveness. MoveTo also requires the entity to remain in the lease’s archetype; borrow a new lease for another archetype. Structural changes while a binding is in use still require care. Lease checks cannot prevent calls through an already escaped behavior or raw graph reference.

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

A nullable collection declaration, such as `TI[]?`, still means `Many` and receives a non-null collection. Required dependency availability currently means that a provider survives; ties are not removed by the cascade; the later single-value validation reports them as plan errors.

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
[FromService] private VisitCounter _counter;       // Required; missing registration throws.
[FromService] private IVisitObserver? _observer;    // Optional; absent registration yields null.
```

The provider constructs ordinary services and owns their disposal. Service fields resolve once per graph, including prewarming; moving entities or returning/rerenting a graph does not resolve again. A transient service is therefore retained by its graph, not recreated per entity or borrow. Keep the provider scope alive throughout all runtime use. The runtime does not create or dispose scopes, and field injection cannot automatically validate every captured lifetime. Provider errors propagate, including failures from optional-service factories.

Collections such as `IEnumerable<T>` use the provider's normal semantics. Arch.Behaviors does not convert arrays or IReadOnlyList<T> into provider collections. Resource dictionary entries and service registrations are independent. See `docs/di-integration.md` for the design decision and verification.

## Resources

Pass an `IReadOnlyDictionary<Type, object>` to the `resources` constructor argument. The type-to-object mapping is copied into a read-only snapshot. Objects retain caller ownership. `Binding.GetResource<T>()` looks up `typeof(T)` exactly and casts the result; it does not search assignable types or construct resources.

`[FromResource]` fields are assigned when a graph is created, including initial pool prewarming. Renting or moving a graph does not reinject them. Reference-type resources can be shared across behaviors and runtimes; value-type resources are copied. The caller owns resource lifetime and disposal. Non-nullable fields require a non-null resource, validated before any behavior factory runs. Nullable fields permit absence or null. Wrong mapping types are rejected at Runtime construction. Resource absence does not exclude an implementation.

## Inspect resolution without constructing objects

Call runtime.Explain(archetype) to obtain a cached, immutable report of component conditions, excluded implementations, mandatory-dependency provider links, dependency field sources and contract states. Explain does not construct a graph, resolve services or raise pool events. The pool consumes this same plan.

Generated metadata uses schema 4. Rebuild declarations with the matching generator when upgrading from 0.2.0; old schema descriptors are rejected explicitly. [Behavior(AutoRegister = false)] generates a complete Descriptor without automatic module registration, for explicit composition roots.

Descriptors is a compatibility export that allocates detached copies; use Explain for repeated inspection. One/Optional ambiguity invalidates a plan before factories run. CanInstantiate refers to behavior resolution; Prepare also checks actual required resources, and actual graph assembly validates services.

## Resolution and pooling

On first access to an archetype, BehaviorRuntime compiles a reusable pure plan; ArchetypeBehaviorPool consumes it:

1. Excludes implementations whose component dependencies, requirements or exclusions are unsatisfied.
2. Repeatedly excludes implementations with unavailable mandatory behavior dependencies.
3. Normalizes explicit and injected component requirements; removes candidates dominated by strictly more specific required/excluded sets, then applies Priority to the frontier.
4. Builds `SurvivingDescriptors` and sparse lookup tables. Each graph constructs only surviving implementations, then injects dependencies.

All survivors remain available through `GetBehaviors<T>()`, even when one wins single-value selection. Equally ranked top candidates raise `ResolutionAmbiguity`. `BehaviorGraph.HasUniqueBehavior` and the lease query report the ambiguity. Pool, graph and lease uniqueness queries now use the same uniqueness flag, and `ForEach` preflights relevant archetypes before callbacks and reports ambiguity. TryGetBehavior returns false/null only on absence; GetBehavior throws clearly on absence or ambiguity.

`initialPoolSize` defaults to 8 prewarmed graphs per archetype. When the available queue is empty, `PoolExhausted` fires and a new graph is created; this is not a hard capacity limit. Returned graphs stay in the queue. GetBehaviors reuses per-Graph read-only views. Array injection fields get independent snapshots. Async-only behaviors require PrepareAsync instead of synchronous graph expansion.

Lease exposes GetBehavior<T>(), TryGetBehavior<T>(out T? behavior), GetBehaviors<T>() and HasUniqueBehavior<T>(). Entity/component access requires MoveTo or low-level binding; return clears that state.

Use using/await using for Runtime. Return every lease before closing; active leases and sync close of async-only graphs are rejected before state changes. Runtime owns only behavior instances, never external services/resources, provider scopes or World. Prepare(archetype, count) tops up available graphs; Prepare(0) validates the plan and required resources without factories. Construction/preparation failure cleans newly owned instances and preserves original and cleanup errors.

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

Update diagnostic suppression/severity configuration to the new IDs. Historical release tracking is retained.

## Project layout

- `Arch.Behaviors/`: runtime, targeting `net6.0;net8.0;net10.0`. References Arch 2.1.0 and PolySharp. It has a build-order-only generator reference; the generator does not run on the runtime's own compilation.
- `Arch.Behaviors.SourceGenerators/`: incremental generator, targeting `netstandard2.0`. No runtime assembly reference; fully qualified runtime names are kept explicitly in the generator.
- `Arch.Behaviors.Tests/`: xUnit and FluentAssertions tests, targeting `net10.0`, with an analyzer-style generator reference.
- `Arch.Behaviors.Tests.TemplateLibrary/`: independent net8/net10 assembly for hidden component/contract and private template-field regressions.
- `Arch.Behaviors.Sample/`: console demo with the same analyzer-style reference, three component combinations and generated implementations throughout.

The sample demonstrates component-driven position polymorphism, multiple damage layers, priority selection, exclusions, batch access and scoped-service injection across entity movement and graph reuse. Both runtime and standalone generator packages can be built. `net6.0` uses PolySharp for required-member metadata; `net8.0` and `net10.0` provide the relevant attributes natively.

## Build and verify

Use a .NET 10 SDK:

```bash
dotnet build Arch.Behaviors.sln
dotnet test Arch.Behaviors.sln
dotnet run --project Arch.Behaviors.Sample/Arch.Behaviors.Sample.csproj
dotnet pack Arch.Behaviors/Arch.Behaviors.csproj -c Release
dotnet pack Arch.Behaviors.SourceGenerators/Arch.Behaviors.SourceGenerators.csproj -c Release
```

The 162 tests cover configuration/plan isolation, strict resolution, services/resources, immutable collections, lifetimes, copied/stale leases, entity identity and same-/cross-assembly templates, plus generator diagnostics. Declared business contracts include transitive parent interfaces, with diamond duplicates removed and IBehavior excluded as a marker. Abstract implementation templates and inherited private fields are supported through generated composition; generic/nested templates and deriving from concrete behaviors are unsupported. Registration is process-global and mutable; each BehaviorRuntime captures a membership snapshot at construction, so late registrations apply to new runtimes. Execution metadata is deep-frozen; public Descriptors returns detached declaration copies. Duplicate concrete implementation registrations and inconsistent type/ID metadata are rejected. The runtime is not synchronized for concurrent use.

The full type/member migration reference is in `docs/naming-strategy.zh-CN.md`; the retained test scope is in `docs/testing-targets.md`.

The current correctness fixes and acceptance criteria are recorded in `docs/runtime-correctness.md`.

The complete DI strategy is in [docs/di-strategy.zh-CN.md](docs/di-strategy.zh-CN.md). Current breaking changes and the complete acceptance mapping are in [docs/di-migration.zh-CN.md](docs/di-migration.zh-CN.md).

Implementation progress and per-stage gates are recorded in [docs/di-implementation-plan.zh-CN.md](docs/di-implementation-plan.zh-CN.md).

## Implementation templates

A top-level, non-generic `[Behavior] abstract partial class` is a reusable template. It has no factory or module registration and need not declare a business contract. Concrete `[Behavior] sealed partial` implementations compose their immediate template metadata; each generated constructor, component binder and injector calls its base once. Private and same-named fields in different layers retain separate declaration identities.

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

Required/excluded conditions compose as sets. Priority comes from the nearest explicit declaration. Inherited conditions that conflict are diagnosed. Cross-assembly templates export immutable schema-1 Template metadata and a generated interoperability attribute; incompatible or incomplete bases produce ARCHBEHAVIOR014, requiring a rebuild with the matching generator. Private ancestor component types and contracts stay in the ancestor's metadata; downstream source need not name them. Deriving from a concrete behavior, generic templates and nested declarations is unsupported.

New authoring errors ARCHBEHAVIOR008–014 cover unwritable fields, multiple injection sources, unsupported declarations, external behavior targets, reserved binding constructors, conflicting conditions and incompatible template bases. Nullable FromBehavior collection elements are invalid; nullable outer collections still mean Many.

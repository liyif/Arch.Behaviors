# Arch.Bean

A dependency-injection layer for the [Arch](https://github.com/genaray/Arch) ECS. Declare bean implementations with `[Bean]`, autowire collaborators with `[Autowired]`, expose ECS components with `[Component]`, and gate by archetype with `[Require]` / `[Except]`. A Roslyn source generator emits the per-impl boilerplate (ctor, `Bind`, `Wire`, `Metadata`, `[ModuleInitializer]` registration) so authoring stays one-line-per-concept.

> **Status:** `0.1.0-alpha1` — early, API may shift. Tested against net6.0/net8.0/net10.0.

## Install

```
dotnet add package Arch.Bean --prerelease
```

That's it. The package bundles the source generator as a Roslyn analyzer DLL and wires it into any C# consumer project automatically through the included `build/Arch.Bean.props`. No second `PackageReference` for the generator, no manual `OutputItemType="Analyzer"` wiring.

To opt out of the source generator (e.g. for a diagnostics-only build), set `ArchBeanSkipGenerator=true` in the consuming project:

```xml
<PropertyGroup>
    <ArchBeanSkipGenerator>true</ArchBeanSkipGenerator>
</PropertyGroup>
```

The runtime library remains usable; only the per-`[Bean]` boilerplate emission is suppressed.

### Target frameworks

`Arch.Bean` ships three `lib/` folders:

| TFM    | Notes                                                                                                              |
|--------|--------------------------------------------------------------------------------------------------------------------|
| net6.0 | Arch 2.1.0 floor. `required` members polyfilled by `PolySharp`.                                                    |
| net8.0 | Arch 2.1.0 LTS. `required` members polyfilled by `PolySharp`.                                                       |
| net10.0| Current. `required` members native.                                                                                 |

The source generator itself targets `netstandard2.0` (Roslyn analyzer convention) and runs over consumer compilations regardless of consumer TFM.

## Authoring contract

A `[Bean]` implementation is a `sealed partial class` deriving `BeanBase` and implementing one or more `IBean`-derived interfaces. The generator emits the rest.

```csharp
using Arch.Bean;
using Arch.Bean.Attributes;
using Arch.Core;

public readonly struct TilePosition { public int X, Y; }

public interface IGridPosition : IBean {
    int X { get; set; }
    int Y { get; set; }
}

[Bean]
[Require(typeof(TilePosition))]                 // gate by archetype: drop this impl unless TilePosition is on the entity
public sealed partial class GridPositionBean : BeanBase, IGridPosition {
    [Component] private Ref<TilePosition> _tile; // bind to the chunk's component array

    public int X {
        get => _tile.Value.X;
        set => _tile.Value.X = value;
    }
    public int Y {
        get => _tile.Value.Y;
        set => _tile.Value.Y = value;
    }
}
```

### Attributes

| Attribute       | Targets        | Purpose                                                                                        |
|-----------------|----------------|------------------------------------------------------------------------------------------------|
| `[Bean]`        | class          | Marks a type as a bean implementation. Must be `sealed partial`, derive `BeanBase`, implement at least one `IBean`. |
| `[Component]`   | field          | Binds a `Ref<T>` field to the chunk's `T` array. Field type must be `Arch.Bean.Ref<T>`.        |
| `[Autowired]`   | field          | Resolves a collaborator by interface. Accepted shapes: `TI`, `TI?`, `IReadOnlyList<TI>`, `IEnumerable<TI>`, `TI[]` → cardinality `One` / `Optional` / `Many`. |
| `[Require]`     | class (multi)  | ECS component that must be present on the archetype. May be specified multiple times; all must be present. Counts toward specificity. |
| `[Except]`      | class (multi)  | ECS component that must be absent from the archetype. Counts toward specificity.                |
| `[Priority]`    | class          | Manual tie-breaker (default 0). Higher wins when two impls tie on specificity.                  |
| `[Resource]`    | field          | Resolves a typed resource from the `Beans` resources dictionary via `BeanContext.GetResource<T>()`. |

### Cardinalities for `[Autowired]`

| Shape                          | Cardinality | Drops impl when unsatisfied? | Wire body emits                                                            |
|--------------------------------|-------------|-----------------------------|----------------------------------------------------------------------------|
| `TI`                           | One         | Yes (cascade)               | `graph.GetBean<TI>()`                                                       |
| `TI?`                          | Optional    | No                          | `graph.TryGetBean<TI>()`                                                     |
| `IReadOnlyList<TI>` / `IEnumerable<TI>` / `TI[]` | Many  | No                          | `graph.GetBeanList<TI>()` (with `Enumerable.ToArray` wrap for arrays)        |

The `?` on a collection-typed field (`IReadOnlyList<TI>?`, `IEnumerable<TI>?`, `TI[]?`) is silently ignored and the field is classified as `Many` exactly like its non-nullable counterpart. The generated `Wire` body assigns the (never-null) result of `GetBeanList<T>()`, so the `?` exists only on the C# declaration side.

## Resolution and the bean pool

Construct a `Beans` instance per `World` and read beans through a cursor:

```csharp
using var world = World.Create();
var beans = new Beans(world);

var entity = world.Create(new TilePosition { X = 1, Y = 1 });

// Per-entity read.
using var cursor = beans.Peek(entity);
cursor.GetBean<IGridPosition>().X.Should().Be(1);

// Batch iteration across every archetype that has a unique impl for IGridPosition.
beans.ForEach<IGridPosition>(pos => Console.WriteLine($"{pos.X}, {pos.Y}"));
```

Resolution is **per-archetype**. The first call for an archetype triggers `BeanPool.Build`:

1. **Component gate** — drop impls whose `[Require]`/`[Except]`/`[Component]` constraints aren't met by the archetype's signature.
2. **Fixed-point cascade** — drop impls whose `[Autowired] One` dependencies have no surviving provider. Iterate to fixpoint so a 3-deep dependency chain drops cleanly.
3. **Ambiguity resolution** — for each interface with multiple surviving impls, the most specific (`Require.Count + Except.Count`) wins; ties broken by `[Priority]`; remaining ties raise `OnImplAmbiguity` and mark the interface non-unique (`HasUniqueBeanImpl == false`).
4. **Dense instantiation** — `BeanGraph` instantiates only surviving impls (via `BeanPool.DenseImplMetadata`); dropped impls' `Wire` bodies never run.

`Sparse` is sized to `dict.Keys.Max() + 1`; `GetBeanList` bounds-checks the lookup, so `[Autowired] Optional` / `Many` against interfaces with no surviving provider resolve to `Array.Empty<T>()` rather than throwing. `GetBean<T>()` (the `One` path) omits bounds checks by convention — the fixed-point cascade guarantees its `Sparse` slot is non-`-1`.

### Events

```csharp
beans.OnPoolOverflow  += pool         => /* too many concurrent rents: bufferSize exceeded */;
beans.OnImplAmbiguity += (pool, sig, id) => /* two+ impls tie on specificity and priority */;
```

## Diagnostics

The generator emits `ARCHBEAN001`–`ARCHBEAN007` (all `Error` severity) when the authoring contract is violated:

| ID         | Trigger                                                                                  |
|------------|------------------------------------------------------------------------------------------|
| ARCHBEAN001| `[Bean]` class is not declared `partial`.                                                |
| ARCHBEAN002| `[Bean]` class does not derive from `BeanBase`.                                          |
| ARCHBEAN003| `[Bean]` class is `abstract` or `static`.                                                |
| ARCHBEAN004| `[Bean]` class implements no `IBean`-derived interface.                                 |
| ARCHBEAN005| `[Component]` field is not of type `Arch.Bean.Ref<T>`.                                  |
| ARCHBEAN006| `[Autowired]` field does not target an `IBean`-derived interface.                       |
| ARCHBEAN007| `[Require]` / `[Except]` references a bean interface; component types only.            |

The source generator's `AnalyzerReleases.Shipped.md` tracks the diagnostic surface per release.

## What the generator emits

For every `[Bean]` impl, the generator emits a matching `partial class` containing:

- a ctor forwarding `BeanContext` to `BeanBase`,
- `protected internal override void Bind(ref Chunk)` — binds every `[Component] Ref<T>` to the chunk's component array,
- `protected internal override void Wire(BeanGraph)` — resolves every `[Autowired]` and `[Resource]` field,
- `public static BeanImplMetadata Metadata` — the descriptor consumed by `BeanPool.Build`,
- `[ModuleInitializer] internal static void InitializeArchBeanMetadata()` — registers `Metadata` into the global `BeanRegistry` at assembly-load time.

This means any assembly containing `[Bean]` classes self-populates `BeanRegistry.ImplMetadata` when it loads, and a default-constructed `Beans` picks up every registered impl automatically.

## Project layout

This repo contains three projects:

- `Arch.Bean/` — the runtime library. Multi-targeted `net6.0;net8.0;net10.0`. References only `Arch` 2.1.0 and `PolySharp`. Does not reference the source generator — the generator never runs over its own compilation.
- `Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators/` — the Roslyn incremental generator. Targets `netstandard2.0`. Independent of consumer TFM.
- `Arch.Bean.Sample/` — a runnable console-app demo. Wires the generator in as an analyzer `ProjectReference` (the same shape a NuGet consumer would get via `build/Arch.Bean.props`); declares `[Bean]` impls with **no hand-written boilerplate**. See `Arch.Bean.Sample/Program.cs`.

### Packaging

`Arch.Bean` (the runtime package) bundles the compiled `Arch.Bean.SourceGenerators.dll` under `analyzers/dotnet/cs/` and wires it into consumers via `build/Arch.Bean.props`. Consumers reference only `Arch.Bean`.

`Arch.Bean.SourceGenerators` is also published as a standalone analyzer-only `DevelopmentDependency` package for advanced consumers who want the generator without auto-wiring (rare).

## Build and test

Requires a .NET 10 SDK (`10.0.x`) to restore/build — the test project targets `net10.0` and the solution needs the latest C# compiler.

```bash
dotnet build
dotnet test
dotnet run --project Arch.Bean.Sample/Arch.Bean.Sample.csproj
dotnet pack Arch.Bean/Arch.Bean.csproj -c Release
```

The test project (`Arch.Bean.Tests`) wires the generator in as an analyzer `ProjectReference` so the generator runs over the test project's own compilation; the generated `[ModuleInitializer]`s register every `[Bean]` test impl at assembly-load time. 33 tests / 0 skips as of `0.1.0-alpha1`.

The sample project (`Arch.Bean.Sample`) is wired the same way; running it prints the per-entity bean resolution for three archetypes and demonstrates the `[Require]` gate, the `One`-dependency cascade, and `ForEach<T>` iteration.

## Acknowledgements

Built on top of [Arch](https://github.com/genaray/Arch) by genaray.
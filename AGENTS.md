# AGENTS.md

## Build

- Target framework is **net10.0** for the test project and the source-generator-target SDK for building the solution. A .NET 10 SDK (`10.0.x`) is required to restore/build. `Arch.Bean` itself is multi-targeted (`net6.0;net8.0;net10.0`) so consumers on any current Arch-supported TFM can consume the package; the `net6.0`/`net8.0` builds rely on `PolySharp` to polyfill the C# 11 `required` modifier on the `BeanImplMetadata`/`TypeId`/`BeanDependency`/`BeanComponentDependency` records (native only on net7+ reference assemblies). `Arch.Bean.SourceGenerators` targets `netstandard2.0` (Roslyn analyzer convention — independent of consumer TFM).
- Build whole solution: `dotnet build` (from repo root).
- Build one project: `dotnet build Arch.Bean/Arch.Bean.csproj` or `dotnet build Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators.csproj`.
- Test suite: `Arch.Bean.Tests` (xUnit + FluentAssertions), targeting `net10.0`. Run with `dotnet test` from repo root. **The test project wires the source generator in as an analyzer `ProjectReference`** (`OutputItemType="Analyzer" ReferenceOutputAssembly="false"`) so the generator runs over the test project's own compilation; the generated module initializers register every `[Bean]` test impl into the global `BeanRegistry` at assembly-load time.
- `Arch.Bean` itself has no analyzer reference to the generator — the generator never runs over its own compilation. The generator is exercised through `Arch.Bean.Tests` (test `ProjectReference` analyzer wiring) and through `Arch.Bean.Sample` (a runnable end-to-end demo of the same NuGet-consumer wiring shape).
- Two `InternalsVisibleTo` relationships are wired: `Arch.Bean` → `Arch.Bean.Tests` (so tests can read `BeanPool.Sparse`/`SparseUnique`/`SparseList`), and `Arch.Bean.SourceGenerators` → `Arch.Bean.Tests` (so tests can reach generator internals if ever needed). The generator csproj's IVT was retargeted from the placeholder `Arch.Bean.SourceGenerators.Tests` name to the live `Arch.Bean.Tests`.
- `Arch.Bean.Tests/Arch.Bean.Tests.csproj` sets `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>`. The generator's per-impl `.g.cs` files are materialized under `obj/Debug/net10.0/generated/Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators.BeanGenerator/` — useful for debugging emitted source; they are gitignored (no commit needed).
- No lint/format/typecheck config. The only verification is `dotnet build` and `dotnet test`. Builds currently emit CS8618 (non-nullable unset) warnings — these are known and not failures. Generated `.g.cs` files emit the same CS8618 pattern on `[Autowired]`/`[Resource]`/`[Component] Ref<T>` fields.

## Project layout — the two projects are NOT wired

`Arch.Bean.sln` contains two projects with no `ProjectReference` between them:

- `Arch.Bean/` — the runtime library (class library). References only the `Arch` 2.1.0 NuGet ECS package. **Does not reference the source generator.**
- `Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators/` — a Roslyn incremental generator (`IIncrementalGenerator`, `EnforceExtendedAnalyzerRules=true`, `IsRoslynComponent=true`). Targets `netstandard2.0` (Roslyn analyzer convention) and uses `Microsoft.CodeAnalysis.CSharp` 4.3.0; `PolySharp` polyfills the C# 11 `record`/`required` used by the generator's model types.

Because there is no analyzer-style `ProjectReference` from `Arch.Bean` to the generator, **the generator does not currently run over `Arch.Bean`'s own compilation**. Treat them as two independent assemblies sharing a contract (`Arch.Bean.Attributes.BeanAttribute`). If you wire the generator into a consumer, use the standard `OutputItemType="Analyzer" ReferenceOutputAssembly="false"` `ProjectReference` shape — do not add a normal reference.

`Arch.Bean.SourceGenerators/.../Readme.md` is leftover Roslyn-sample boilerplate (mentions `SampleSourceGenerator`, `SampleIncrementalSourceGenerator`, a `.Sample` project). It is not authoritative — ignore it. The real entry point is `BeanGenerator.cs`.

## `Arch.Bean.Sample/` — runnable end-to-end demo

`Arch.Bean.Sample` is a console app that mirrors how a NuGet consumer is wired: a normal `ProjectReference` to `Arch.Bean` for the runtime types, plus an analyzer-style `ProjectReference` to `Arch.Bean.SourceGenerators` (`OutputItemType="Analyzer" ReferenceOutputAssembly="false"`) so the generator runs over the sample's own compilation. The sample declares `Position`/`FloatingPosition`/`Health`/`Shield`/`Poisoned`/`Frozen` components and `[Bean]` impls for `IPositionBean`/`IDamageableBean`/`IStatusBean`/`IDamageSystemBean`/`IRenderBean` with **no hand-written boilerplate** — the generator emits ctor / `Bind` / `Wire` / `Metadata` / `[ModuleInitializer]` for each. The `Main` method creates three entities (player / wraith / cursed) with different component sets to demonstrate polymorphic bean resolution:

- **Archetype-driven `One`**: `IPositionBean` has two impls (`GridPositionBean` for `Position`, `FloatingPositionBean` for `FloatingPosition`); each archetype gets the one whose `[Require]` component is present.
- **Polymorphic `Many`**: `DamageSystemBean` autowires `IReadOnlyList<IDamageableBean>` — on the player archetype (Health + Shield) both `HealthDamageableBean` and `ShieldDamageableBean` survive and the list dispatches into every layer; on the wraith only Shield survives; on the cursed only Health.
- **`[Priority]` tiebreak**: `AmbientRenderBean` [Priority(0)] and `DetailedRenderBean` [Priority(10)] both survive on {Position} archetypes; the higher priority wins the `IRenderBean` slot.
- **`[Except]` gate + no surviving impl**: `FloatingRenderBean` [Require(typeof(FloatingPosition))] [Except(typeof(Frozen))] drops on the wraith archetype (which has `Frozen`); the grid-based render beans require `Position` (absent); `HasUniqueBeanImpl<IRenderBean>` returns false.
- **`OnImplAmbiguity`**: fires for `IDamageableBean` on the player archetype (two equally-specific impls, no `[Priority]`) — harmless for `Many` consumers (`GetBeanList` returns both); logged so the reader can see where the pipeline detects it.
- **`ForEach<T>`**: iterates `IStatusBean` and `IRenderBean` across every archetype with a unique surviving impl.

Run with `dotnet run --project Arch.Bean.Sample/Arch.Bean.Sample.csproj`.

When changing the generator's emitted shape, surface the change in the sample's observable behavior and/or the test suite — neither project carries hand-written boilerplate to keep in sync anymore.

## Authoring contract (what the generator validates)

A `[Bean]` Implementation is: a `sealed partial class` deriving `BeanBase` and implementing one or more `IBean`-derived interfaces. Diagnostic IDs `ARCHBEAN001`–`ARCHBEAN007` (see `Diagnostics.cs`):

- Must be `partial` (001), derive from `BeanBase` (002), be concrete/non-static (003), implement at least one `IBean` interface (004).
- `[Component]` fields must be `Arch.Bean.Ref<T>` (005). Any other type errors.
- `[Autowired]` fields must target an `IBean`-derived interface (006). Accepted shapes: single `TI`, nullable `TI?`, `IReadOnlyList<TI>`, `IEnumerable<TI>`, `TI[]` → cardinality `One`/`Optional`/`Many`. The `?` on a collection — `IReadOnlyList<TI>?`, `IEnumerable<TI>?`, `TI[]?` — is **silently ignored**: the generator classifies the field as `Cardinality.Many` exactly like its non-nullable counterpart (the collection branch of `TryResolveAutowired` does not consult the field's `NullableAnnotation`). The generated `Wire` body assigns the result of `graph.GetBeanList<T>()` / `Enumerable.ToArray(graph.GetBeanList<T>())`, which is never null (`Array.Empty<T>()` when there is no surviving provider), so the nullable-collection field's `?` is operationally meaningless and exists only on the C# declaration side. This is the pinned behavior; do not "fix" it by introducing an `Optional-Many` cardinality without a paired runtime change.
- `[Require]`/`[Except]` accept **component types only**; passing a bean interface is an error (007). Both are `AllowMultiple=true`; multiple `[Require]` aggregate.

Other attributes in `Arch.Bean.Attributes`: `[Priority(int)]` (manual tie-breaker, default 0), `[Resource]` (typed resource field resolved via `BeanContext.GetResource<T>()`).

## What the generator emits (and what it does not)

`FileEmitter` emits a `partial class` matching the author's declaration, containing: a ctor forwarding `BeanContext` to `BeanBase`, a `protected internal override Bind(ref Chunk)` (binds `[Component]` `Ref<T>` fields to chunk arrays — must match `BeanBase.Bind`'s `protected internal abstract` accessibility; the emitters were retargeted from `protected override` to `protected internal override` once the test project's `InternalsVisibleTo` made the mismatch visible), a `protected internal override Wire(BeanGraph)` (resolves `[Autowired]` fields via `BeanGraph.GetBean` / `GetBeanList`), a `public static BeanImplMetadata Metadata` property, and a `[ModuleInitializer]` method named `InitializeArchBeanMetadata` that calls `BeanRegistry.RegisterBeanImpl(Metadata)` at assembly-load time.

The generator **does** auto-register impls via that module initializer. `Beans` defaults its `beanImpls` to `BeanRegistry.ImplMetadata`, so any assembly containing `[Bean]` classes populates the registry automatically when it loads. Note: a module-initializer method must live in a non-generic, non-nested type — the contract already requires beans to be `sealed partial class` (and the example impls are top-level), so this holds. Do not add a `[ModuleInitializer]` for nested/generic bean shapes without that constraint.

## Runtime architecture (non-obvious from filenames)

- `Beans` is the top-level API: holds a `Dictionary<Archetype, BeanPool>`, exposes `Peek(Entity)` (returns a disposable `BeanCursor`) and `ForEach<TI>(Action<TI>)`.
- `BeanPool` is per-archetype: runs `Build()` once (component-gate pass + fixed-point bean-dependency cascade), produces `Sparse` / `SparseUnique` / `SparseList` index tables keyed by `BeanRegistry<TI>.Id`, and rents `BeanGraph`s from a fixed-size `Queue` buffer (default `bufferSize=8`; overflow raises `OnPoolOverflow`).
- `BeanGraph` is per-rent: owns one shared `BeanContext` + `BeanBase[]` constructed from each impl's `Factory`, then calls `Wire` on each. Movement: `Bind(chunkIndex)` then `Relocate(entityIndex)`.
- `BeanCursor` is a disposable `ref struct` (must be used via `using`); `GetBean<TI>()` resolves through `BeanGraph` → `BeanPool.Sparse`.
- Ambiguity resolution at build time: most specific (`Require.Count + Except.Count`) wins, ties broken by highest `[Priority]`; remaining ties raise `OnImplAmbiguity` and mark the interface non-unique (`HasUniqueBeanImpl` false).
- Hot paths (`BeanGraph`, `BeanCursor`) use `[MethodImpl(AggressiveInlining)]`. By convention, the dependent-lookup hot path (`GetBean(int)` and its generic front-end) omits bounds/null checks ("Aligned with Arch's design") and relies on two build-time invariants rather than runtime checks: (1) `BeanPool.Build` stores its `dropped[]` decision as the `DenseImplMetadata` array (survivors only), and `BeanGraph.ctor` instantiates only `pool.DenseImplMetadata` — never dropped impls — so the generated `Wire` body of a dropped impl never runs and never calls `GetBean`/`GetBeanList` against an absent provider. (2) The fixed-point cascade guarantees that when a surviving impl has an `[Autowired] One` dependency, the dependency's slot in `Sparse` is non-`-1`. `GetBean(int)` therefore indexes `Beans[Sparse[beanId]]` unchecked and is only ever called from a surviving impl's `Wire` body. `Sparse`/`SparseList`/`SparseUnique` are sized to `dict.Keys.Max() + 1`.

  The safe paths — `TryGetBean` and `GetBeanList` — *are* bounds-checked: an out-of-range `beanId` (e.g. an `[Autowired] Many` against an interface that has no surviving impl in the archetype and whose id exceeds `dict.Keys.Max()`) falls through `Pool.SparseList.Length > beanId ? Pool.SparseList[beanId] : null` to the `null → Array.Empty<IBean>()` branch, and `TryGetBean` already bounds- and `-1`-checks `Sparse[beanId]`. So `[Autowired] Optional`/`Many` tolerate absent providers; `[Autowired] One` is cascade-guaranteed. The two `BeanPoolBuildTests` cascade/many-drop rows exercise exactly this split and must stay passing. Do not propagate the bounds checks to `GetBean(int)` without reconsidering the cascade invariant — that's the convention, not an oversight.

## Style conventions that differ from defaults

- In `Arch.Bean/`, `using` directives are wrapped in `#region ... #endregion` blocks at the top of each file. This is a repo convention, not a generator artifact — do not strip the `#region`s.
- `#nullable enable` is on in both projects; `ImplicitUsings` enabled on `Arch.Bean`. The generator emits `#nullable enable` itself and uses `global::`-qualified type names.
- New runtime files should follow the existing `#region`-wrapped-usings + `namespace Arch.Bean;` file-scoped namespace pattern.

## Git / process

- Recent history shows a "Remove AI junk" commit that deleted earlier `CLAUDE.md` / `CONTEXT.md` agent-instruction files and `docs/agents/` tracker scaffolding. Don't reintroduce those scaffolds or assume an issue tracker under `.scratch/` — none of it exists in the tree now.
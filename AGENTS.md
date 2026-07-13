# AGENTS.md

## Build

- Target framework is **net10.0** on both projects. A .NET 10 SDK (`10.0.x`) is required; older SDKs will fail to restore/build.
- Build whole solution: `dotnet build` (from repo root).
- Build one project: `dotnet build Arch.Bean/Arch.Bean.csproj` or `dotnet build Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators.csproj`.
- Test suite: `Arch.Bean.Tests` (xUnit + FluentAssertions), targeting `net10.0`. Run with `dotnet test` from repo root. **The test project wires the source generator in as an analyzer `ProjectReference`** (`OutputItemType="Analyzer" ReferenceOutputAssembly="false"`) so the generator runs over the test project's own compilation; the generated module initializers register every `[Bean]` test impl into the global `BeanRegistry` at assembly-load time.
- `Arch.Bean` itself has no analyzer reference to the generator. The generator is exercised through `Arch.Bean.Tests` only — `Arch.Bean/Examples/Example.cs` keeps hand-written boilerplate blocks so it compiles without the generator.
- Two `InternalsVisibleTo` relationships are wired: `Arch.Bean` → `Arch.Bean.Tests` (so tests can read `BeanPool.Sparse`/`SparseUnique`/`SparseList`), and `Arch.Bean.SourceGenerators` → `Arch.Bean.Tests` (so tests can reach generator internals if ever needed). The generator csproj's IVT was retargeted from the placeholder `Arch.Bean.SourceGenerators.Tests` name to the live `Arch.Bean.Tests`.
- `Arch.Bean.Tests/Arch.Bean.Tests.csproj` sets `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>`. The generator's per-impl `.g.cs` files are materialized under `obj/Debug/net10.0/generated/Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators.BeanGenerator/` — useful for debugging emitted source; they are gitignored (no commit needed).
- No lint/format/typecheck config. The only verification is `dotnet build` and `dotnet test`. Builds currently emit CS8618 (non-nullable unset) warnings — these are known and not failures. Generated `.g.cs` files emit the same CS8618 pattern on `[Autowired]`/`[Resource]`/`[Component] Ref<T>` fields.

## Project layout — the two projects are NOT wired

`Arch.Bean.sln` contains two projects with no `ProjectReference` between them:

- `Arch.Bean/` — the runtime library (class library). References only the `Arch` 2.1.0 NuGet ECS package. **Does not reference the source generator.**
- `Arch.Bean.SourceGenerators/Arch.Bean.SourceGenerators/` — a Roslyn incremental generator (`IIncrementalGenerator`, `EnforceExtendedAnalyzerRules=true`, `IsRoslynComponent=true`). Targets `net10.0` and uses `Microsoft.CodeAnalysis.CSharp` 4.3.0.

Because there is no analyzer-style `ProjectReference` from `Arch.Bean` to the generator, **the generator does not currently run over `Arch.Bean`'s own compilation**. Treat them as two independent assemblies sharing a contract (`Arch.Bean.Attributes.BeanAttribute`). If you wire the generator into a consumer, use the standard `OutputItemType="Analyzer" ReferenceOutputAssembly="false"` `ProjectReference` shape — do not add a normal reference.

`Arch.Bean.SourceGenerators/.../Readme.md` is leftover Roslyn-sample boilerplate (mentions `SampleSourceGenerator`, `SampleIncrementalSourceGenerator`, a `.Sample` project). It is not authoritative — ignore it. The real entry point is `BeanGenerator.cs`.

## `Arch.Bean/Examples/Example.cs` is hand-written, not generated

The example defines `[Bean]` classes whose `#region Generated Boilerplate` blocks (ctor, `Bind`, `Wire`, `Metadata`) are **written by hand** so the file compiles without the generator. Do not "fix" them by deleting those blocks or by trying to make the generator emit them — the generator is intentionally not wired in here. When changing the generator's emitted shape, update Example.cs's hand-written blocks to match (it is the spec the generator is being written to satisfy).

## Authoring contract (what the generator validates)

A `[Bean]` Implementation is: a `sealed partial class` deriving `BeanBase` and implementing one or more `IBean`-derived interfaces. Diagnostic IDs `ARCHBEAN001`–`ARCHBEAN007` (see `Diagnostics.cs`):

- Must be `partial` (001), derive from `BeanBase` (002), be concrete/non-static (003), implement at least one `IBean` interface (004).
- `[Component]` fields must be `Arch.Bean.Ref<T>` (005). Any other type errors.
- `[Autowired]` fields must target an `IBean`-derived interface (006). Accepted shapes: single `TI`, nullable `TI?`, `IReadOnlyList<TI>`, `IEnumerable<TI>`, `TI[]` → cardinality `One`/`Optional`/`Many`.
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
- Hot paths (`BeanGraph`, `BeanCursor`) use `[MethodImpl(AggressiveInlining)]` and deliberately omit bounds/null checks ("Aligned with Arch's design") — preserve that, don't add defensive checks. Known consequence: `BeanGraph.ctor` (`BeanPool.cs:23`) instantiates *every* impl in `pool.ImplMetadata` and Wires each one — it does **not** consult `Build`'s `dropped[]` array to filter. So if any registered impl's `[Autowired] One` / `[Autowired] Many` dependency has no surviving provider for the current archetype, `Wire` throws `IndexOutOfRangeException` (via `Beans[-1]` or out-of-bounds `SparseList[id]`) — crashing `BeanPool.ctor` itself. `[Autowired] Optional` is the only safe shape against an absent provider (`TryGetBean` bounds-checks). This is a real runtime limitation; two `BeanPoolBuildTests` cascade/many-drop tests carry `[Fact(Skip = ...)]` rows documenting it. Fixing it requires storing the dense/dropped state on `BeanPool` and filtering `BeanGraph.Beans` accordingly — out of test scope.

## Style conventions that differ from defaults

- In `Arch.Bean/`, `using` directives are wrapped in `#region ... #endregion` blocks at the top of each file. This is a repo convention, not a generator artifact — do not strip the `#region`s.
- `#nullable enable` is on in both projects; `ImplicitUsings` enabled on `Arch.Bean`. The generator emits `#nullable enable` itself and uses `global::`-qualified type names.
- New runtime files should follow the existing `#region`-wrapped-usings + `namespace Arch.Bean;` file-scoped namespace pattern.

## Git / process

- Recent history shows a "Remove AI junk" commit that deleted earlier `CLAUDE.md` / `CONTEXT.md` agent-instruction files and `docs/agents/` tracker scaffolding. Don't reintroduce those scaffolds or assume an issue tracker under `.scratch/` — none of it exists in the tree now.
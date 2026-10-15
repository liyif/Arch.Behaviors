# Unit Testing Targets

This document specifies *what* to test in the Arch.Bean solution and *what each test must assert*. It is a target list for whoever creates the test project.

## Test harness

- **One project**, `Arch.Bean.Tests`, targeting `net10.0`. No separate generator test project.
- **Framework**: xUnit + FluentAssertions.
- **Project wiring**:
  - `Arch.Bean.SourceGenerators.csproj`'s `InternalsVisibleTo("Arch.Bean.SourceGenerators.Tests")` must be retargeted to `Arch.Bean.Tests` (one-line change to the generator csproj).
  - The generator is wired into `Arch.Bean.Tests.csproj` as an analyzer `ProjectReference` using the standard `OutputItemType="Analyzer" ReferenceOutputAssembly="false"` shape. The generator therefore runs over the test project's own compilation; `[Bean]` classes declared in the test project are processed, emitted, and their module initializers run when the test runner loads `Arch.Bean.Tests.dll`. **No** programmatic `CSharpGeneratorDriver` invocation, no collectible `AssemblyLoadContext`, no `MetadataReference`-only compilation.
- **Runtime isolation**: every runtime test builds its own real Arch `World` (per-test, no `IClassFixture`, no test base class). Build the `Archetype` you need by creating entities in that world; pull the archetype from the world to hand to `Beans`. No fakes, no `TestArchetype`/`TestSignature` wrappers — Arch's `Signature`/`Archetype` public constructors are sufficient when they're needed without entities, but the default path is "create a world, create entities, get the archetype from the world."

## Conventions

- **Unit** = a single type/method in isolation. Tests flagged **integration** need a real `World`/`Archetype` from Arch; under the harness above, every runtime test is integration by construction, and that's fine.
- "Given / When / Then" bullets describe one test case each. They are not exhaustive — they list the cases that distinguish the unit's behavior from its neighbors.
- References like `BeanPool.Build:38` point at the implementation site to test.
- Per-test `<beanImpls>` subsets are passed to `new Beans(world, beanImpls: [...])` as direct references to generated `Metadata` properties: `[ImplA.Metadata, ImplB.Metadata, ...]`. No `.Where(...)` filtering, no hand-typed `BeanImplMetadata` records, no synthetic `Factory = _ => throw` adversary impls — if you need an adversary, declare a real `[Bean]` class for it in the scenario's nested container.

## Scope and priorities

Priority is driven by *cost-of-regression × ease-of-isolation*. The order below is the order in which test files should be written.

| Priority | Target                                    | Why                                                                          |
|----------|-------------------------------------------|------------------------------------------------------------------------------|
| P0       | `BeanPool.Build` (incl. folded `HasAmbiguityOn`) | The resolution algorithm; a bug here silently corrupts every entity's beans. |
| P0       | Generator per-shape end-to-end            | Verifies the wiring contract: valid Bean types are generated and registered. |
| P1       | `BeanGraph` through-behavior               | Index-table lookups; thin but hot.                                          |
| P1       | `BeanPool.Rent` and overflow               | Buffer-rent semantics + `OnPoolOverflow` contract.                          |
| P2       | `BeanRegistry` / `BeanRegistry<TI>` process-global | One registration assertion that catches silent module-initializer regressions. |
| P2       | `BeanContext.GetResource<T>`               | One-line lookup; present + absent cases.                                     |
| P2       | `Beans.GetPool` memoization                 | Only `Beans`-specific fact not reachable through any other test.             |
| P3       | `BeanCursor`                                | Pass-through to `BeanGraph`; covered by graph + pool tests.                   |
| Skip     | `ModelExtractor.Extract`, `Diagnostics`, all emitters, `EquatableArray<T>`, `KnownTypes`, `TryResolveAutowired` | Generator internals — out of scope; covered indirectly via end-to-end tests. |
| Skip     | `HasAmbiguityOn` direct call                | Folded into `BeanPool.Build` ambiguity cases.                               |
| Skip     | `TypeId.FromBean` / `TypeId.FromComponent` | Two-line delegations to the registries; covered via `BeanRegistry<TI>` and `BeanPool.Build`. |
| Skip     | `Beans.ForEach<TI>` iteration order        | Thin routing over already-tested primitives; integration re-test of `Build`. |
| Skip     | `BeanRegistry` thread-safety smoke         | Tests `Interlocked.Increment`, not Arch.Bean.                                |
| Skip     | Generator determinism / cancellation       | Out of scope under the wired-generator harness (no `CSharpGeneratorDriver` invocation). |
| Skip     | `Ref<T>`, attributes, `BeanImplMetadata`/`TypeId`/`BeanDependency`/`BeanComponentDependency`/`BeanModel` records | Pure data; covered indirectly.                                              |
| Done     | `IReadOnlyList<TI>?` autowired shape       | Spec gap closed: behavior pinned as `Cardinality.Many` (the `?` on a collection is silently ignored). Two discriminator tests, `Autowired_Many_nullable_IReadOnlyList_dependency_emits_cardinality_many` and `Autowired_Many_nullable_array_dependency_emits_cardinality_many`, assert the cardinality and key for `IReadOnlyList<TI>?` and `TI[]?` impls. |

The skip list doubles as an audit trail of *what was considered and explicitly rejected* under this scope. If the scope widens later, items here are candidates for reinstatement.

## Runtime library — `Arch.Bean`

### `BeanPool.Build` (`BeanPool.cs:38`) — and the folded `HasAmbiguityOn`

The tie-breaker (`BeanPool.cs:127`) is not tested directly; its only observable output is `SparseUnique[interfId]` + an `OnImplAmbiguity` invocation, which the `Build` integration tests assert naturally.

Each test creates a real `World`, creates entities to obtain the archetype(s) it needs, builds a `Beans` (default ctor picks up the global registry; explicit `beanImpls:` subset for tests that need few impls), then asserts on the pool returned by `beans.GetPool(archetype)`.

Cases:
- **Empty impl list** → `Sparse`/`SparseList`/`SparseUnique` all length 0; `Build` does not throw.
- **Require missing** → an impl with `[Require] Tile` on an archetype lacking `Tile` is dropped; its interface is absent from the sparse tables (`Sparse[interfId] == -1`, `SparseList[interfId] == null`).
- **Require present** → same impl on an archetype containing `Tile` survives; `Sparse[interfId]` resolves to it.
- **Except present** → an impl with `[Except] Tile` on an archetype containing `Tile` is dropped.
- **Except absent** → same impl on an archetype lacking `Tile` survives.
- **Multiple `[Require]` aggregate** → impl requires `C1` and `C2`; dropped iff *either* is missing (test both half-missing variants).
- **ComponentDependencies also gate** → an impl whose `ComponentDependencies` reference a component absent from the signature is dropped, even with no `[Require]`.
- **Mandatory `One` dependency unavailable** → impl `A` declares `One B`; pool has no surviving impl of `B` → `A` is dropped.
- **Cascade** → impl `A` (One `B`) is dropped because `B` is dropped because `[Require]` fails; assert the fixed point reaches `A` even though `B`'s `Require` failure is the root cause. Test a 3-deep chain to prove it iterates to fixpoint, not just one round.
- **`Optional`/`Many` never drop** → impl depends with `Optional`/`Many` on an absent interface; impl survives with an empty/null list at runtime.
- **Most-specific wins** → two impls for the same interface, one `Require=[C]` the other `Require=[]`; the constrained one populates `Sparse` and `SparseUnique[interfId] == true`.
- **Specificity tie broken by `[Priority]`** → two equally-specific impls, priorities 0 and 5; impl with priority 5 populates `Sparse`; `SparseUnique` true.
- **Unresolvable tie raises `OnImplAmbiguity`** → two equally-specific, equal-priority impls; `SparseUnique[interfId] == false`; `OnImplAmbiguity` invoked exactly once with the right `(pool, signature, interfId)`. Do not assert which `bestId` was chosen on a tie — the contract leaves that unspecified.
- **Dense remap consistency** → given dropped + non-dropped impls, `Sparse[interfId]` and every `SparseList[interfId]` entry index into the same dense `BeanBase[]` slot the `BeanGraph` will later build (cross-check against `BeanGraph.Beans` order, or against a second build with the same inputs).
- **`HasUniqueBeanImpl` within range** → `beanId` within `Sparse.Length` pointing at a non-`-1` slot returns true; pointing at `-1` returns false. (Out-of-range `beanId` is not tested — see Skip, the contract deliberately omits bounds checks.)
- **Invariant: `Build` does not mutate its inputs** → assert `ReferenceEquals(beans.BeanImpls, originalArray)` and `ReferenceEquals(archetype.Signature, originalSignature)` before and after `Build`. This is the only "invariant" test that survived the scope cut.

For tests that need a subset of impls in the pool (e.g. the cascade test needs only `A` and `B` and no other impl providing `B`'s interface): pass `beanImpls: [A.Metadata, B.Metadata]` directly. Declaring `A` and `B` as `[Bean]` classes still auto-registers them globally; that's safe because `Build` drops inapplicable impls regardless of how many are registered.

### `BeanGraph` (`BeanGraph.cs`) — through-behavior only

Construct via `beans.GetPool(archetype).Rent()` after the pool has finished `Build`. No test `BeanBase` subclass with a `BindCalled` flag — test beans are generated by the generator (sealed partial, generator emits `Bind` overrides), so we verify the plumbing through observable bean-domain behavior.

Cases:
- **Through-behavior positive path** → create an entity with the component, build the pool, rent a cursor, `Locate(entity)`, then `GetBean<IComponentBean>()` and read the component value back through the bean's exposed property. If `Bind`/`Relocate`/`GetBean` failed at any stage, the read returns the wrong slot (or throws `NullReferenceException` out of `Ref<T>.Value`). One test covers `Bind` + `Relocate` + `GetBean(int)` + `GetBean<TBean>()`.
- **`TryGetBean(int)` null on absent** → returns null when `Sparse` does not cover `beanId` or has `-1`. (The contracted safe path.)
- **`GetBeanList(int)` empty when null** → when `SparseList[beanId]` is null, returns `Array.Empty<IBean>()`; otherwise returns the beans in `SparseList` order (assert order preservation — no sort/resort). (The contracted fallback.)

Out-of-range / absent-id hot-path behavior of `GetBean(int)` is not tested — AGENTS.md declares those paths have no defined behavior; pinning the incidental throw-vs-garbage would be marketing a guarantee the contract disclaims.

### `BeanPool.Rent` and overflow (`BeanPool.cs:160`)

- **Within buffer** → repeated `Rent` up to `bufferSize` dequeues pre-built `BeanGraph`s; `GetBean<T>()` works on each rented cursor.
- **Overflow raises `OnPoolOverflow`** → the `(bufferSize + 1)`-th `Rent` invokes `OnPoolOverflow` exactly once with `this`. Subscribe on `beans.OnPoolOverflow` (the `Beans` forwarder), assert the event fires. The returned cursor's `GetBean<T>()` still works afterward — that is the contract. (Do not assert the returned graph is "newly constructed, not pooled": both have the same sparse tables and the test can't distinguish them without object-identity tracking, which has no behavioral consequence.)
- **Cursor `Dispose` returns the graph** → `using` a rented cursor and then `Rent` again returns the same graph back. Assert via `ReferenceEquals` on the underlying `BeanGraph` (reachable through internals) — this one is worth pinning because buffer exhaustion depends on it.

### `BeanRegistry` / `BeanRegistry<TI>` (`Bean.cs`) — process-global

- **Process-global registration** → after the test project has loaded (module initializers have run), `BeanRegistry.ImplMetadata` contains an entry whose `Type` matches each `[Bean]` test impl in `TestBeans/`. Assert as a set membership check against the static list of test impl types. This is the single test that catches a generator regression that silently drops a `[ModuleInitializer]` from one shape — the per-shape generator tests would catch it stochastically (their lookup throws "entry not found"), this one fails with "there were N entries but expected N+1."
- Skip id-stability/distinctness/monotonicity — delegated to `BeanRegistry<TI>.Id` via every `GetBean<TI>()` call in the suite.
- Skip thread-safety smoke — tests `Interlocked.Increment`, not Arch.Bean. `RegisterBeanImpl` is known non-thread-safe; do not assert otherwise.

### `BeanContext.GetResource<T>` (`BeanContext.cs:17`)

- **Present** → `Beans` constructed with `resources: new Dictionary<Type, object> { [typeof(R)] = instance }`; `GetResource<R>()` returns the instance.
- **Absent** → `GetResource<R>()` returns `default(R?)`.

(The draft considered a third "stored under a different type" case; dropped — it pins behavior on a path not contracted anywhere, and `GetResource` is a one-line lookup with a cast.)

### `Beans.GetPool` memoization (`Beans.cs:41`)

- **Same `Archetype` twice returns the same `BeanPool` instance** → assert `ReferenceEquals(beans.GetPool(arch), beans.GetPool(arch))`. This is the only `Beans`-specific fact not reachable through any other test; `GetCursor`/`Peek`/`ForEach` are thin routing over pool/registry behavior covered elsewhere.

---

## `TestBeans/` layout

- **Flat at root** for the generator per-shape impls. Each is a real `[Bean]` class; the generator emits its partial; the module initializer registers it.
- **Runtime scenarios keep their `[Bean]` impls in nested containers per-scenario.** E.g. `static class Cascade_A_Drops_When_B_Dropped { [Bean] class A : BeanBase, IA { ... } [Bean] class B : BeanBase, IB { ... } }`. Each runtime scenario is self-contained — its own nested `[Bean]` impls, its own per-test `World` (Q6), its own assertions. Nested scopes let scenario classes reuse names like `A`/`B`/`Sibling` without collision.

When a runtime test needs fewer impls in its pool than the global registry contains, pass `beanImpls: [A.Metadata, B.Metadata, ...]` to `new Beans(world, beanImpls: ...)`.

---

## Generator tests — per authoring shape

Per your scope: "verify that valid Bean types are generated and registered." One end-to-end test per authoring shape, asserting two clauses that map one-to-one onto the scope phrase:

1. **Registered** — `BeanRegistry.ImplMetadata` contains an entry whose `Type == typeof(ShapeImpl)`.
2. **Right shape** — the discriminator fields on `ShapeImpl.Metadata` that distinguish this shape from the others match expectation.

Common fields (`Type`, `Factory` non-null, `Priority == 0` when no `[Priority]`) are asserted once on the plain shape; other shapes inherit that trust.

### Per-shape enumeration (7 impls, 10 discriminator checks)

Class-level attributes (`[Priority]`, `[Require]`, `[Except]`) ride as discriminators on otherwise-needed impls — they don't get dedicated classes because nothing operationally differs about an impl with `[Priority(5)]` and no other fields; the discriminator (`Priority == 5`) is the whole signal.

1. **Plain** — `sealed partial class PlainBean : BeanBase, IPlain`. Discriminators: entry registered; `Type == typeof(PlainBean)`; `Factory(ctx)` non-null; `Priority == 0`; `Dependencies == []`; `ComponentDependencies == []`.
2. **[Component]** — one `[Component] Ref<Tile> _c;`. Discriminator: `ComponentDependencies` has one entry keyed `nameof(_c)` with `ComponentType == TypeId.FromComponent<Tile>()`.
3. **[Autowired] One** — `[Autowired] IOne _dep;`. Discriminator: one `Dependency` with `Cardinality == One` and `InterfaceType == TypeId.FromBean<IOne>()`.
4. **[Autowired] Optional** — `[Autowired] IOne? _depOpt;`. Discriminator: one `Dependency` with `Cardinality == Optional`.
5. **[Autowired] Many / IReadOnlyList** — `[Autowired] IReadOnlyList<IMany> _depList;`. Discriminator: one `Dependency` with `Cardinality == Many`. (Many-list and Many-array are separate generated code paths — see next.)
6. **[Autowired] Many / array** — `[Autowired] IMany[] _depArr;`. Discriminator: one `Dependency` with `Cardinality == Many`. (Same `Metadata` shape as the list variant; kept separate because the generated `Wire` body differs — `Enumerable.ToArray(graph.GetBeanList<IMany>())` vs `graph.GetBeanList<IMany>()` — and a regression in the array wrapping would otherwise be invisible.)
7. **[Resource]** — `[Resource] R _r;` (non-nullable). Discriminator: none on `BeanImplMetadata` directly — `[Resource]` fields emit `Wire` body content, not metadata. Assert instead by constructing the bean via `Factory(new BeanContext { ... })` and reading the field back. Nullable variant (`[Resource] R? _r;`) is asserted in the same test via a second impl, verifying the `!` null-forgiving is emitted only on the non-nullable field.

### Class-level attributes folded as discriminators on existing impls

- **`[Priority]`** rides on impl #2 ([Component]): `[Bean] [Priority(7)] sealed partial class ComponentBean ...`. Discriminator asserted on #2: `Metadata.Priority == 7`.
- **`[Require]`** rides on impl #2 too (on a different configured variant) — or fold onto a second `[Component]`-shaped impl if you want `[Component]` itself to stay no-attribute clean. The discriminator: `Metadata.Require` contains `TypeId.FromComponent<Tile>()`.
- **`[Except]`** rides on impl #1 (Plain): an `Except`-attribute variant of `PlainBean` declared in a nested container. Discriminator: `Metadata.Except` contains the excluded component `TypeId`.

### Pinned behavior for `IReadOnlyList<TI>?` and `TI[]?`

The spec originally left `IReadOnlyList<TI>?` ("nullable collection autowire") as an open gap with a visible `[Theory(Skip = ...)]` row. The gap has been closed by pinning the generator's current behavior in `AGENTS.md` §"Authoring contract": the `?` on a collection-typed `[Autowired]` field is **silently ignored** — `IReadOnlyList<TI>?`, `IEnumerable<TI>?`, and `TI[]?` are all classified as `Cardinality.Many` exactly like their non-nullable counterparts, and the generated `Wire` body assigns the (never-null) result of `graph.GetBeanList<T>()` / `Enumerable.ToArray(graph.GetBeanList<T>())`. The `?` exists only on the C# declaration side and is operationally meaningless.

This is enforced by two discriminator tests, kept separate because the list and array variants run distinct generated `Wire` code paths:

- **`Autowired_Many_nullable_IReadOnlyList_dependency_emits_cardinality_many`** — asserts `AutowiredManyNullableListBean`'s single `Dependency` has `Cardinality == Many`, `InterfaceType.Id == BeanRegistry<IComponentShape>.Id`, and `Key == "_depsNullable"`.
- **`Autowired_Many_nullable_array_dependency_emits_cardinality_many`** — asserts the same on `AutowiredManyNullableArrayBean` with `Key == "_depsArrNullable"`.

Both impls are also in the `BeanRegistryTests.All_test_beans_are_registered_globally` membership check. Do not introduce an `Optional-Many` cardinality here without a paired runtime change — that would silently rewrite the pinned semantic.

---

## Summary of scope cuts

The original drafting went deep into generator-internals testing (`ModelExtractor`, `Diagnostics`, every emitter, `EquatableArray`, `KnownTypes`, `TryResolveAutowired`, generator determinism/cancellation). Under the scope cut "generator: only verify that valid Bean types are generated and registered," all of that moves to the Skip list. The generator's internals are now covered *indirectly*: if `ModelExtractor` misclassifies a shape, the per-shape discriminator assertion fails; if an emitter generates code that doesn't compile, `dotnet build` fails the entire test project; if a `[ModuleInitializer]` is dropped, the P2 process-global registration test fails.

What's lost: a regression that produces *wrong-but-compiling* generated code with *matching discriminator fields on Metadata* would slip through. The accepted risk is exactly the cost of the scope cut; reinstating internals tests later is a one-section edit.

## Reality vs. spec — discoveries during implementation

The spec was implemented as `Arch.Bean.Tests/` (xUnit + FluentAssertions), wired per §"Test harness." Of the 33 tests specified, all 33 pass and none are skipped.

Originally three rows were skipped on account of a runtime limitation in `BeanPool`/`BeanGraph`: `BeanGraph.ctor` instantiated every impl in `pool.ImplMetadata` without consulting `Build`'s `dropped[]` array, so the generated `Wire` body of a dropped impl would call `graph.GetBean<…>()` / `graph.GetBeanList<…>()` against absent interfaces and throw `IndexOutOfRangeException`, crashing `BeanPool.ctor` itself. This was fixed in two coordinated changes:

- `BeanPool.Build` now stores the survivor (non-dropped) set as `BeanPool.DenseImplMetadata`, and `BeanGraph.ctor` instantiates `pool.DenseImplMetadata` instead of `pool.ImplMetadata`. Dropped impls are never constructed and their generated `Wire` bodies never run, so they can never call `GetBean`/`GetBeanList` against an absent provider. (This is the architectural half of the fix; the sparse-table sizing stays at `dict.Keys.Max() + 1`.)
- `GetBeanList(int)` and `GetBeanList<TBean>()` in `BeanGraph` now bounds-check `Pool.SparseList.Length > beanId` before indexing, falling through to the existing `null → Array.Empty<IBean>()` branch when the bean interface id is out-of-range (e.g. an `[Autowired] Many` against an interface that has no surviving impl in the archetype and whose id exceeds `dict.Keys.Max()`). This is the safe-path half of the fix: `TryGetBean` already had the same bounds- and `-1`-check; `GetBean(int)` deliberately does not, per the "Aligned with Arch's design" hot-path convention. The bounds check in `GetBeanList` is the asymmetry — the `[Autowired] Optional`/`Many` paths tolerate absent providers at runtime, the `[Autowired] One` path is cascade-guaranteed at build time.

With both fixes in place, the two runtime-skip rows were un-skipped and now assert:

- **`Mandatory_one_dependency_cascade_drops_dependent`** — `CascadeA` (One `IBeanB`) drops via the fixed-point cascade when `CascadeB` is dropped by `[Require(CompB)]`; both interfaces report no unique impl.
- **`Many_dependency_does_not_drop_impl_when_unsatisfied`** — `HasMany` survives when `IAbs` has no registered provider; renting a cursor and reading `GetBean<IBeanB>()` succeeds end-to-end, exercising the `SparseList[IAbs.Id] is null → Array.Empty<IAbs>()` resolution path.

The third originally-skipped row, **`Autowired_nullable_collection_shape`**, was the visible spec-gap flag for `IReadOnlyList<TI>?`. That gap has also been closed: the generator's current behavior (classify a nullable-collection `[Autowired]` field as `Cardinality.Many`, silently ignoring the `?`) is now pinned in `AGENTS.md` §"Authoring contract" and verified by two discriminator tests, `Autowired_Many_nullable_IReadOnlyList_dependency_emits_cardinality_many` and `Autowired_Many_nullable_array_dependency_emits_cardinality_many`. See §"Pinned behavior for `IReadOnlyList<TI>?` and `TI[]?`" above.

Two runtime-bean structural decisions, both deviations from the original spec text, were forced by what the generator actually supports:

- **Flat-top-level scenario beans, not nested per-scenario containers.** The generator emits `[ModuleInitializer]` inside the partial class; `[ModuleInitializer]` requires a non-generic, non-nested type (AGENTS.md). So nested `[Bean]` classes don't compile. Each scenario bean is a top-level `sealed partial class` in `Arch.Bean.Tests.Runtime`; scenarios are distinguished only by class name (`CascadeA`/`CascadeB`, `AmbSiblingOne`/`AmbSiblingTwo`, `PrioLow`/`PrioHigh`, etc.).
- **`IBeanA`/`IBeanB`/`IBeanC` are marker interfaces** (no `V` property), because most scenario impls don't expose a value. `CompABean` uses its own `ICompABean { int V { get; } }` for the through-behavior read.

One real generator bug was found and fixed during the wiring: `BindEmitter` and `WireEmitter` emitted `protected override …`, but `BeanBase.Bind`/`Wire` are declared `protected internal abstract`. The mismatch is invisible to consumers without `InternalsVisibleTo` from `Arch.Bean` (only `protected` is reachable, so the override compiles). Adding IVT to the test project made C# reject the narrower accessibility — fixed in both emitters to `protected internal override`, matching `BeanBase`'s declared accessibility. (`Arch.Bean/Examples/Example.cs` — a file with hand-written boilerplate blocks that this historical note originally referred to — has since been deleted; the runtime library no longer carries any hand-written bean boilerplate, and the generator is exercised end-to-end through `Arch.Bean.Tests` and `Arch.Bean.Sample` instead.)
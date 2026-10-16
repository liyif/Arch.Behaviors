# Original Testing Targets and Correctness Regressions

This document records the original 33-case testing scope and the subsequent 20 correctness regressions. Standard-service integration adds 13 cases, specified in docs/di-integration.md. The current behavioral acceptance criteria are in docs/runtime-correctness.md; they supersede historical scope cuts for lease safety, checked IDs, uniqueness and interface inheritance below.

The sections below describe the historical harness and scope cuts. Current DI acceptance supersedes them: tests also use a GeneratorAssembly alias for Roslyn diagnostic/emitted-assembly checks and an independent TemplateLibrary project for cross-assembly templates. See [di-migration.zh-CN.md](di-migration.zh-CN.md) and AGENTS.md for the current 162-case scope.

## Historical test harness

- **One project**, `Arch.Behaviors.Tests`, targeting `net10.0`. No separate generator test project.
- **Framework**: xUnit + FluentAssertions.
- **Project wiring**:
  - `Arch.Behaviors.SourceGenerators.csproj`'s `InternalsVisibleTo("Arch.Behaviors.SourceGenerators.Tests")` is targeted to `Arch.Behaviors.Tests`.
  - The generator is wired into `Arch.Behaviors.Tests.csproj` as an analyzer `ProjectReference` using the standard `OutputItemType="Analyzer" ReferenceOutputAssembly="false"` shape. The generator therefore runs over the test project's own compilation; `[Behavior]` classes declared in the test project are processed, emitted, and their module initializers run when the test runner loads `Arch.Behaviors.Tests.dll`. **No** programmatic `CSharpGeneratorDriver` invocation, no collectible `AssemblyLoadContext`, no `DescriptorReference`-only compilation.
- **Runtime isolation**: every runtime test builds its own real Arch `World` (per-test, no `IClassFixture`, no test base class). Build the `Archetype` you need by creating entities in that world; pull the archetype from the world to hand to `BehaviorRuntime`. No fakes, no `TestArchetype`/`TestSignature` wrappers — Arch's `Signature`/`Archetype` public constructors are sufficient when they're needed without entities, but the default path is "create a world, create entities, get the archetype from the world."

## Conventions

- **Unit** = a single type/method in isolation. Tests flagged **integration** need a real `World`/`Archetype` from Arch; under the harness above, every runtime test is integration by construction, and that's fine.
- "Given / When / Then" bullets describe one test case each. They are not exhaustive — they list the cases that distinguish the unit's behavior from its neighbors.
- References like `ArchetypeBehaviorPool.Build:38` point at the implementation site to test.
- Per-test `<descriptors>` subsets are passed to `new BehaviorRuntime(world, descriptors: [...])` as direct references to generated `Descriptor` properties: `[ImplA.Descriptor, ImplB.Descriptor, ...]`. No `.Where(...)` filtering, no hand-typed `BehaviorDescriptor` records, no synthetic `Factory = _ => throw` adversary impls — if you need an adversary, declare a real `[Behavior]` class for it in the scenario's nested container.

## Scope and priorities

Priority is driven by *cost-of-regression × ease-of-isolation*. The order below is the order in which test files should be written.

| Priority | Target                                    | Why                                                                          |
|----------|-------------------------------------------|------------------------------------------------------------------------------|
| P0       | `ArchetypeBehaviorPool.Build` (incl. folded `HasAmbiguityOn`) | The resolution algorithm; a bug here silently corrupts every entity's runtime. |
| P0       | Generator per-shape end-to-end            | Verifies the wiring contract: valid Behavior types are generated and registered. |
| P1       | `BehaviorGraph` through-behavior               | Index-table lookups; thin but hot.                                          |
| P1       | `ArchetypeBehaviorPool.Rent` and overflow               | Buffer-rent semantics + `PoolExhausted` contract.                          |
| P2       | `BehaviorCatalog` / `BehaviorContract<TContract>` process-global | One registration assertion that catches silent module-initializer regressions. |
| P2       | `BehaviorBindingContext.GetResource<T>`               | One-line lookup; present + absent cases.                                     |
| P2       | `BehaviorRuntime.GetPool` memoization                 | Only `BehaviorRuntime`-specific fact not reachable through any other test.             |
| P3 (original scope) | `BehaviorLease` | Originally pass-through; ownership safety now has dedicated regression coverage below. |
| Skip     | `BehaviorModelExtractor.Extract`, `BehaviorDiagnostics`, all emitters, `EquatableArray<T>`, `WellKnownSymbols`, `TryResolveBehaviorInjection` | Generator internals — out of scope; covered indirectly via end-to-end tests. |
| Skip     | `HasAmbiguityOn` direct call                | Folded into `ArchetypeBehaviorPool.Build` ambiguity cases.                               |
| Skip     | `RegisteredType.FromContract` / `RegisteredType.FromComponent` | Two-line delegations to the registries; covered via `BehaviorContract<TContract>` and `ArchetypeBehaviorPool.Build`. |
| Skip     | `BehaviorRuntime.ForEach<TContract>` iteration order        | Thin routing over already-tested primitives; integration re-test of `Build`. |
| Skip     | `BehaviorCatalog` thread-safety smoke         | Tests `Interlocked.Increment`, not Arch.Behaviors.                                |
| Skip     | Generator determinism / cancellation       | Out of scope under the wired-generator harness (no `CSharpGeneratorDriver` invocation). |
| Skip     | `ComponentRef<T>`, attributes, `BehaviorDescriptor`/`RegisteredType`/`BehaviorDependency`/`ComponentDependency`/`BehaviorDeclarationModel` records | Pure data; covered indirectly.                                              |
| Done     | `IReadOnlyList<TContract>?` autowired shape       | Spec gap closed: behavior pinned as `Cardinality.Many` (the `?` on a collection is silently ignored). Two discriminator tests, `BehaviorInjection_Many_nullable_IReadOnlyList_dependency_emits_cardinality_many` and `BehaviorInjection_Many_nullable_array_dependency_emits_cardinality_many`, assert the cardinality and key for `IReadOnlyList<TContract>?` and `TContract[]?` impls. |

The skip list doubles as an audit trail of *what was considered and explicitly rejected* under this scope. If the scope widens later, items here are candidates for reinstatement.

## Runtime library — `Arch.Behaviors`

### `ArchetypeBehaviorPool.Build` (`ArchetypeBehaviorPool.cs:38`) — and the folded `HasAmbiguityOn`

The tie-breaker (`ArchetypeBehaviorPool.cs:127`) is not tested directly; its only observable output is `SparseUnique[interfId]` + an `ResolutionAmbiguity` invocation, which the `Build` integration tests assert naturally.

Each test creates a real `World`, creates entities to obtain the archetype(s) it needs, builds a `BehaviorRuntime` (default ctor picks up the global registry; explicit `descriptors:` subset for tests that need few impls), then asserts on the pool returned by `runtime.GetPool(archetype)`.

Cases:
- **Empty impl list** → `Sparse`/`SparseList`/`SparseUnique` all length 0; `Build` does not throw.
- **RequiredComponents missing** → an impl with `[RequiresComponent] TestTile` on an archetype lacking `TestTile` is dropped; its interface is absent from the sparse tables (`Sparse[interfId] == -1`, `SparseList[interfId] == null`).
- **RequiredComponents present** → same impl on an archetype containing `TestTile` survives; `Sparse[interfId]` resolves to it.
- **ExcludedComponents present** → an impl with `[ExcludesComponent] TestTile` on an archetype containing `TestTile` is dropped.
- **ExcludedComponents absent** → same impl on an archetype lacking `TestTile` survives.
- **Multiple `[RequiresComponent]` aggregate** → impl requires `C1` and `C2`; dropped iff *either* is missing (test both half-missing variants).
- **ComponentDependencies also gate** → an impl whose `ComponentDependencies` reference a component absent from the signature is dropped, even with no `[RequiresComponent]`.
- **Mandatory `One` dependency unavailable** → impl `A` declares `One B`; pool has no surviving impl of `B` → `A` is dropped.
- **Cascade** → impl `A` (One `B`) is dropped because `B` is dropped because `[RequiresComponent]` fails; assert the fixed point reaches `A` even though `B`'s `RequiredComponents` failure is the root cause. Test a 3-deep chain to prove it iterates to fixpoint, not just one round.
- **`Optional`/`Many` never drop** → impl depends with `Optional`/`Many` on an absent interface; impl survives with an empty/null list at runtime.
- **Most-specific wins** → two impls for the same interface, one `RequiredComponents=[C]` the other `RequiredComponents=[]`; the constrained one populates `Sparse` and `SparseUnique[interfId] == true`.
- **Specificity tie broken by `[BehaviorPriority]`** → two equally-specific impls, priorities 0 and 5; impl with priority 5 populates `Sparse`; `SparseUnique` true.
- **Unresolvable tie raises `ResolutionAmbiguity`** → two equally-specific, equal-priority impls; `SparseUnique[interfId] == false`; `ResolutionAmbiguity` invoked exactly once with the right `(pool, signature, interfId)`. Do not assert which `bestId` was chosen on a tie — the contract leaves that unspecified.
- **Dense remap consistency** → given dropped + non-dropped impls, `Sparse[interfId]` and every `SparseList[interfId]` entry index into the same dense `BehaviorBase[]` slot the `BehaviorGraph` will later build (cross-check against `BehaviorGraph.BehaviorRuntime` order, or against a second build with the same inputs).
- **`HasUniqueBehavior`** → returns the corresponding `SparseUnique` value for an in-range ID. Tied candidates return false even when a provider is present. Negative/out-of-range IDs return false; the subsequent correctness regressions cover these cases.
- **Invariant: `Build` does not mutate its inputs** → retain the Runtime descriptor snapshot and archetype signature before `Build`, then verify that `Build` preserves those inputs. Runtime construction copies descriptor membership; identity with the caller's original array is not required.

For tests that need a subset of impls in the pool (e.g. the cascade test needs only `A` and `B` and no other impl providing `B`'s interface): pass `descriptors: [A.Descriptor, B.Descriptor]` directly. Declaring `A` and `B` as `[Behavior]` classes still auto-registers them globally; that's safe because `Build` drops inapplicable impls regardless of how many are registered.

### `BehaviorGraph` (`BehaviorGraph.cs`) — through-behavior only

Construct via `runtime.GetPool(archetype).Rent()` after the pool has finished `Build`. No test `BehaviorBase` subclass with a `BindCalled` flag — test behaviors are generated by the generator (sealed partial, generator emits `BindComponents` overrides), so we verify the plumbing through observable behavior-domain behavior.

Cases:
- **Through-behavior positive path** → create an entity with the component, build the pool, rent a cursor, `MoveTo(entity)`, then `GetBehavior<IComponentValue>()` and read the component value back through the behavior's exposed property. If `BindChunk`/`MoveToIndex`/`GetBehavior` failed at any stage, the read returns the wrong slot (or throws `NullReferenceException` out of `ComponentRef<T>.Value`). One test covers `BindChunk` + `MoveToIndex` + `GetBehavior(int)` + `GetBehavior<TContract>()`.
- **`TryGetBehavior(int)` null on absent** → returns null when `Sparse` does not cover `contractId` or has `-1`. (The contracted safe path.)
- **`GetBehaviors(int)` empty when null** → when `SparseList[contractId]` is null, returns `Array.Empty<IBehavior>()`; otherwise returns the runtime in `SparseList` order (assert order preservation — no sort/resort). (The contracted fallback.)

Out-of-range / absent-id hot-path behavior of `GetBehavior(int)` is not tested — AGENTS.md declares those paths have no defined behavior; pinning the incidental throw-vs-garbage would be marketing a guarantee the contract disclaims.

### `ArchetypeBehaviorPool.Rent` and overflow (`ArchetypeBehaviorPool.cs:160`)

- **Within buffer** → repeated `Rent` up to `initialPoolSize` dequeues pre-built `BehaviorGraph`s; `GetBehavior<T>()` works on each rented cursor.
- **Overflow raises `PoolExhausted`** → the `(initialPoolSize + 1)`-th `Rent` invokes `PoolExhausted` exactly once with `this`. Subscribe on `runtime.PoolExhausted` (the `BehaviorRuntime` forwarder), assert the event fires. The returned cursor's `GetBehavior<T>()` still works afterward — that is the contract. (Do not assert the returned graph is "newly constructed, not pooled": both have the same sparse tables and the test can't distinguish them without object-identity tracking, which has no behavioral consequence.)
- **Cursor `Dispose` returns the graph** → `using` a rented cursor and then `Rent` again returns the same graph back. Assert via `ReferenceEquals` on the underlying `BehaviorGraph` (reachable through internals) — this one is worth pinning because buffer exhaustion depends on it.

### `BehaviorCatalog` / `BehaviorContract<TContract>` (`Behavior.cs`) — process-global

- **Process-global registration** → after the test project has loaded (module initializers have run), `BehaviorCatalog.Descriptors` contains an entry whose `Type` matches each `[Behavior]` test impl in `Fixtures/`. Assert as a set membership check against the static list of test impl types. This is the single test that catches a generator regression that silently drops a `[ModuleInitializer]` from one shape — the per-shape generator tests would catch it stochastically (their lookup throws "entry not found"), this one fails with "there were N entries but expected N+1."
- Skip id-stability/distinctness/monotonicity — delegated to `BehaviorContract<TContract>.Id` via every `GetBehavior<TContract>()` call in the suite.
- Skip thread-safety smoke — tests `Interlocked.Increment`, not Arch.Behaviors. `Register` is known non-thread-safe; do not assert otherwise.

### `BehaviorBindingContext.GetResource<T>` (`BehaviorBindingContext.cs:17`)

- **Present** → `BehaviorRuntime` constructed with `resources: new Dictionary<Type, object> { [typeof(TestResource)] = instance }`; `GetResource<TestResource>()` returns the instance.
- **Absent** → `GetResource<TestResource>()` returns `default(TestResource?)`.

(The draft considered a third "stored under a different type" case; dropped — it pins behavior on a path not contracted anywhere, and `GetResource` is a one-line lookup with a cast.)

### `BehaviorRuntime.GetPool` memoization (`BehaviorRuntime.cs:41`)

- **Same `Archetype` twice returns the same `ArchetypeBehaviorPool` instance** → assert `ReferenceEquals(runtime.GetPool(arch), runtime.GetPool(arch))`. This is the only `BehaviorRuntime`-specific fact not reachable through any other test; `Borrow`/`Borrow`/`ForEach` are thin routing over pool/registry behavior covered elsewhere.

---

## `Fixtures/` layout

- **Flat at root** for the generator per-shape impls. Each is a real `[Behavior]` class; the generator emits its partial; the module initializer registers it.
- **Runtime scenarios keep their `[Behavior]` impls in nested containers per-scenario.** E.g. `static class Cascade_A_Drops_When_B_Dropped { [Behavior] class A : BehaviorBase, IA { ... } [Behavior] class B : BehaviorBase, IB { ... } }`. Each runtime scenario is self-contained — its own nested `[Behavior]` impls, its own per-test `World` (Q6), its own assertions. Nested scopes let scenario classes reuse names like `A`/`B`/`Sibling` without collision.

When a runtime test needs fewer impls in its pool than the global registry contains, pass `descriptors: [A.Descriptor, B.Descriptor, ...]` to `new BehaviorRuntime(world, descriptors: ...)`.

---

## Generator tests — per authoring shape

Per your scope: "verify that valid Behavior types are generated and registered." One end-to-end test per authoring shape, asserting two clauses that map one-to-one onto the scope phrase:

1. **Registered** — `BehaviorCatalog.Descriptors` contains an entry whose `Type == typeof(ShapeImpl)`.
2. **Right shape** — the discriminator fields on `ShapeImpl.Descriptor` that distinguish this shape from the others match expectation.

Common fields (`Type`, `Factory` non-null, `Priority == 0` when no `[BehaviorPriority]`) are asserted once on the plain shape; other shapes inherit that trust.

### Per-shape enumeration (7 impls, 10 discriminator checks)

Class-level attributes (`[BehaviorPriority]`, `[RequiresComponent]`, `[ExcludesComponent]`) ride as discriminators on otherwise-needed impls — they don't get dedicated classes because nothing operationally differs about an impl with `[BehaviorPriority(5)]` and no other fields; the discriminator (`Priority == 5`) is the whole signal.

1. **Plain** — `sealed partial class PlainBehavior : BehaviorBase, IPlainBehavior`. Discriminators: entry registered; `Type == typeof(PlainBehavior)`; `Factory(ctx)` non-null; `Priority == 0`; `BehaviorDependencies == []`; `ComponentDependencies == []`.
2. **[FromComponent]** — one `[FromComponent] ComponentRef<TestTile> _c;`. Discriminator: `ComponentDependencies` has one entry keyed `nameof(_c)` with `ComponentType == RegisteredType.FromComponent<TestTile>()`.
3. **[FromBehavior] One** — `[FromBehavior] IOne _dep;`. Discriminator: one `Dependency` with `Cardinality == One` and `InterfaceType == RegisteredType.FromContract<IOne>()`.
4. **[FromBehavior] Optional** — `[FromBehavior] IOne? _depOpt;`. Discriminator: one `Dependency` with `Cardinality == Optional`.
5. **[FromBehavior] Many / IReadOnlyList** — `[FromBehavior] IReadOnlyList<IMany> _depList;`. Discriminator: one `Dependency` with `Cardinality == Many`. (Many-list and Many-array are separate generated code paths — see next.)
6. **[FromBehavior] Many / array** — `[FromBehavior] IMany[] _depArr;`. Discriminator: one `Dependency` with `Cardinality == Many`. (Same `Descriptor` shape as the list variant; kept separate because the generated `InjectDependencies` body differs — `Enumerable.ToArray(graph.GetBehaviors<IMany>())` vs `graph.GetBehaviors<IMany>()` — and a regression in the array wrapping would otherwise be invisible.)
7. **[FromResource]** — `[FromResource] TestResource _r;` (non-nullable). Discriminator: none on `BehaviorDescriptor` directly — `[FromResource]` fields emit `InjectDependencies` body content, not metadata. Assert instead by constructing the behavior via `Factory(new BehaviorBindingContext { ... })` and reading the field back. Nullable variant (`[FromResource] TestResource? _r;`) is asserted in the same test via a second impl, verifying the `!` null-forgiving is emitted only on the non-nullable field.

### Class-level attributes folded as discriminators on existing impls

- **`[BehaviorPriority]`** rides on impl #2 ([FromComponent]): `[Behavior] [BehaviorPriority(7)] sealed partial class ComponentBoundBehavior ...`. Discriminator asserted on #2: `Descriptor.Priority == 7`.
- **`[RequiresComponent]`** rides on impl #2 too (on a different configured variant) — or fold onto a second `[FromComponent]`-shaped impl if you want `[FromComponent]` itself to stay no-attribute clean. The discriminator: `Descriptor.RequiredComponents` contains `RegisteredType.FromComponent<TestTile>()`.
- **`[ExcludesComponent]`** rides on impl #1 (Plain): an `ExcludedComponents`-attribute variant of `PlainBehavior` declared in a nested container. Discriminator: `Descriptor.ExcludedComponents` contains the excluded component `RegisteredType`.

### Pinned behavior for `IReadOnlyList<TContract>?` and `TContract[]?`

The spec originally left `IReadOnlyList<TContract>?` ("nullable collection autowire") as an open gap with a visible `[Theory(Skip = ...)]` row. The gap has been closed by pinning the generator's current behavior in `AGENTS.md` §"Authoring contract": the `?` on a collection-typed `[FromBehavior]` field is **silently ignored** — `IReadOnlyList<TContract>?`, `IEnumerable<TContract>?`, and `TContract[]?` are all classified as `Cardinality.Many` exactly like their non-nullable counterparts, and the generated `InjectDependencies` body assigns the (never-null) result of `graph.GetBehaviors<T>()` / `Enumerable.ToArray(graph.GetBehaviors<T>())`. The `?` exists only on the C# declaration side and is operationally meaningless.

This is enforced by two discriminator tests, kept separate because the list and array variants run distinct generated `InjectDependencies` code paths:

- **`BehaviorInjection_Many_nullable_IReadOnlyList_dependency_emits_cardinality_many`** — asserts `NullableListDependencyBehavior`'s single `Dependency` has `Cardinality == Many`, `InterfaceType.Id == BehaviorContract<IComponentBindingShape>.Id`, and `FieldName == "_depsNullable"`.
- **`BehaviorInjection_Many_nullable_array_dependency_emits_cardinality_many`** — asserts the same on `NullableArrayDependencyBehavior` with `FieldName == "_depsArrNullable"`.

Both impls are also in the `BehaviorRegistrationTests.All_test_behaviors_are_registered_globally` membership check. Do not introduce an `Optional-Many` cardinality here without a paired runtime change — that would silently rewrite the pinned semantic.

---

## Summary of scope cuts

The original drafting went deep into generator-internals testing (`BehaviorModelExtractor`, `BehaviorDiagnostics`, every emitter, `EquatableArray`, `WellKnownSymbols`, `TryResolveBehaviorInjection`, generator determinism/cancellation). Under the scope cut "generator: only verify that valid Behavior types are generated and registered," all of that moves to the Skip list. The generator's internals are now covered *indirectly*: if `BehaviorModelExtractor` misclassifies a shape, the per-shape discriminator assertion fails; if an emitter generates code that doesn't compile, `dotnet build` fails the entire test project; if a `[ModuleInitializer]` is dropped, the P2 process-global registration test fails.

What's lost: a regression that produces *wrong-but-compiling* generated code with *matching discriminator fields on Descriptor* would slip through. The accepted risk is exactly the cost of the scope cut; reinstating internals tests later is a one-section edit.

## Reality vs. spec — discoveries during implementation

The spec was implemented as `Arch.Behaviors.Tests/` (xUnit + FluentAssertions), wired per §"Test harness." Of the 33 tests specified, all 33 pass and none are skipped.

Originally three rows were skipped on account of a runtime limitation in `ArchetypeBehaviorPool`/`BehaviorGraph`: `BehaviorGraph.ctor` instantiated every impl in `pool.Descriptors` without consulting `Build`'s `dropped[]` array, so the generated `InjectDependencies` body of a dropped impl would call `graph.GetBehavior<…>()` / `graph.GetBehaviors<…>()` against absent interfaces and throw `IndexOutOfRangeException`, crashing `ArchetypeBehaviorPool.ctor` itself. This was fixed in two coordinated changes:

- `ArchetypeBehaviorPool.Build` now stores the survivor (non-dropped) set as `ArchetypeBehaviorPool.SurvivingDescriptors`, and `BehaviorGraph.ctor` instantiates `pool.SurvivingDescriptors` instead of `pool.Descriptors`. Dropped impls are never constructed and their generated `InjectDependencies` bodies never run, so they can never call `GetBehavior`/`GetBehaviors` against an absent provider. (This is the architectural half of the fix; the sparse-table sizing stays at `dict.Keys.Max() + 1`.)
- `GetBehaviors(int)` and `GetBehaviors<TContract>()` in `BehaviorGraph` now bounds-check `Pool.SparseList.Length > contractId` before indexing, falling through to the existing `null → Array.Empty<IBehavior>()` branch when the behavior interface id is out-of-range (e.g. an `[FromBehavior] Many` against an interface that has no surviving impl in the archetype and whose id exceeds `dict.Keys.Max()`). This is the safe-path half of the fix: `TryGetBehavior` already had the same bounds- and `-1`-check; `GetBehavior(int)` deliberately does not, per the "Aligned with Arch's design" hot-path convention. The bounds check in `GetBehaviors` is the asymmetry — the `[FromBehavior] Optional`/`Many` paths tolerate absent providers at runtime, the `[FromBehavior] One` path is cascade-guaranteed at build time.

With both fixes in place, the two runtime-skip rows were un-skipped and now assert:

- **`Mandatory_one_dependency_cascade_drops_dependent`** — `CascadeDependentBehavior` (One `ITestBehaviorB`) drops via the fixed-point cascade when `CascadeProviderBehavior` is dropped by `[RequiredComponents(ComponentB)]`; both interfaces report no unique impl.
- **`Many_dependency_does_not_drop_impl_when_unsatisfied`** — `CollectionConsumerBehavior` survives when `IUnprovidedBehavior` has no registered provider; renting a cursor and reading `GetBehavior<ITestBehaviorB>()` succeeds end-to-end, exercising the `SparseList[IUnprovidedBehavior.Id] is null → Array.Empty<IUnprovidedBehavior>()` resolution path.

The third originally-skipped row, **`BehaviorInjection_nullable_collection_shape`**, was the visible spec-gap flag for `IReadOnlyList<TContract>?`. That gap has also been closed: the generator's current behavior (classify a nullable-collection `[FromBehavior]` field as `Cardinality.Many`, silently ignoring the `?`) is now pinned in `AGENTS.md` §"Authoring contract" and verified by two discriminator tests, `BehaviorInjection_Many_nullable_IReadOnlyList_dependency_emits_cardinality_many` and `BehaviorInjection_Many_nullable_array_dependency_emits_cardinality_many`. See §"Pinned behavior for `IReadOnlyList<TContract>?` and `TContract[]?`" above.

Two runtime-behavior structural decisions, both deviations from the original spec text, were forced by what the generator actually supports:

- **Flat-top-level scenario runtime, not nested per-scenario containers.** The generator emits `[ModuleInitializer]` inside the partial class; the current emitter only reconstructs top-level, non-generic classes (AGENTS.md). So nested `[Behavior]` classes don't compile. Each scenario behavior is a top-level `sealed partial class` in `Arch.Behaviors.Tests.Runtime`; scenarios are distinguished only by class name (`CascadeDependentBehavior`/`CascadeProviderBehavior`, `FirstAmbiguousBehavior`/`SecondAmbiguousBehavior`, `LowPriorityBehavior`/`HighPriorityBehavior`, etc.).
- **`ITestBehaviorA`/`ITestBehaviorB`/`ITestBehaviorC` are marker interfaces** (no `V` property), because most scenario impls don't expose a value. `ComponentValueBehavior` uses its own `IComponentValue { int V { get; } }` for the through-behavior read.

The generator chooses override accessibility from the containing assembly: `protected internal` in the runtime assembly, `protected` in a consumer assembly. The old hand-written runtime example has been replaced by `Arch.Behaviors.Sample`, whose implementations are generated end to end.

## Naming migration and known gaps

The 33 existing tests are preserved through the Behavior rename. Their passing status is not evidence that every supported-looking shape is correct. In particular, the ambiguity-event test does not assert that pool uniqueness or `ForEach` rejects a tied winner. Those statements describe the naming-migration baseline. Subsequent correctness repairs now cover pool uniqueness, transitive interface-contract registration, lease ownership generations and runtime membership snapshots; implementation class inheritance remains separate work.

## Correctness regression coverage

The correctness suite accounts for 53 cases: 33 original cases and 20 additional cases in Runtime/BehaviorCorrectnessTests.cs. The complete suite now has 66 cases, including 13 service-injection cases in Runtime/ServiceInjectionTests.cs. See docs/runtime-correctness.md for the behavioral acceptance criteria. The new tests use real Worlds, generated implementations and public APIs, not internal table assertions. The one global-catalog mutation test uses a non-parallel xUnit collection to avoid contaminating parallel catalog readers. All other tests supply explicit descriptor subsets.

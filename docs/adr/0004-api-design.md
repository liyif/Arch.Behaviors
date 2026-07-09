# API design — implemented contract

This ADR records the surface realised by the current scaffold. It complements ADR 0001 (archetype-level singleton). Speculative paths (eviction events, enumerators, generator diagnostics, Applicability fixpoint, `ArchBeanRegistry`) are intentionally out of scope until their code lands.

## 1. Contract surfaces

- **`IBean`** — public interface, contract for all bean interfaces.
  ```csharp
  public interface IBean {
      BeanContext Context { get; }
  }
  ```
  Zero members except `Context` getter. `Bind`/`Relocate`/`Wire` are *not* on `IBean`.

- **`BeanBase`** — public abstract base for Implementations.
  ```csharp
  public abstract class BeanBase : IBean {
      public BeanContext Context { get; }
      internal BeanBase(BeanContext ctx);
      protected internal abstract void Bind(ref Chunk chunk);
      protected internal abstract void Relocate(int slot);
      protected internal abstract void Wire(BeanGraph graph);
  }
  ```

- **`BeanContext`** — public class, one shared instance per `BeanGraph`.
  ```csharp
  public class BeanContext {
      public ref readonly Entity Entity { get; }   // computed from Archetype/Chunk/Slot
      public World World { get; internal set; }
      public Archetype Archetype { get; internal set; }
      public int ChunkIndex { get; internal set; }
      public int EntityIndex { get; internal set; }
  }
  ```
  A `class` (not `struct`) so all beans of a graph share the same mutable state.

## 2. Bean identity & graph layout

- **`Bean<TI>.Id`** — `public static int Id`, assigned once per `TI` via `Bean.NextId()`; global across all `Beans` instances in the process.
- **`Bean` static registry** — `Bean.ImplMetadata` collects all registered `BeanImplMetadata` (Factory + Require/Except/Priority + interfaces + dependencies); `new Beans(world)` pulls from it by default, with an overload to supply a subset for tests.
- **`BeanGraph`** (internal) — per-rent archetype state.
  - `BeanContext Context`
  - `BeanBase[] Beans` — packed array of admitted impl instances (each impl once).
  - Index tables on the pool: `int[] Sparse` (global `Bean<TI>.Id` → local index, `-1` = absent/uncertain) and `int[]?[] SparseList` (collection-resolve).

## 3. Access API

```csharp
public class Beans {
    public Beans(World world, IEnumerable<BeanImplMetadata>? beanImpls = null);
    public World World { get; }
    public Dictionary<Archetype, BeanPool> Pools { get; }
    public IReadOnlyList<BeanImplMetadata> BeanImpls { get; }
    public BeanCursor GetCursor(Archetype archetype);   // unbound cursor; user drives EnterChunk/Locate
    public BeanCursor Peek(Entity entity);               // rent + bind + locate, ready-to-use
    public void ForEach<TI>(Action<TI> action) where TI : IBean;
}

public ref struct BeanCursor : IDisposable {
    public TI Get<TI>() where TI : IBean;                // single-resolve from Sparse
    public void Dispose();
    public void Locate(Entity entity);
    public void Locate(ref Chunk chunk, int slot);
    public void Locate(int slot);
}
```

`Peek(entity)` = rent + locate; `Get` reads the graph's Sparse for the requested interface and returns the resolved bean cast to `TI`.

## 4. Lifecycle

Construction order at `BeanPool` build:
1. `new BeanContext(world, archetype)` (one shared instance).
2. For each admitted impl: `Factory(ctx)` constructs the bean via its generator-emitted `internal` ctor. Beans left array-unbound.
3. For each bean: `bean.Wire(graph)` — single-pass reading `Sparse`/`SparseList`.

On each cursor operation:
- **`EnterChunk(ref chunk)`** (per chunk-transition): runs `Bind` over all beans — rebinds `[Component] Ref<T>` to the chunk's component arrays.
- **`Locate(slot)`** (per entity): updates `Context` and runs `Relocate` over all beans — moves `[Component] Ref<T>` indices.

## 5. Attributes (`namespace Arch.Bean.Attributes`)

- `[Bean]` — `AttributeTargets.Class`, marker. Required on every Implementation.
- `[Priority(int)]` — `AttributeTargets.Class`, default 0 when absent. Higher wins after specificity.
- `[Require(Type)]` — `AttributeTargets.Class, AllowMultiple = true`. Aggregated into the impl's require-set.
- `[Except(Type)]` — `AttributeTargets.Class, AllowMultiple = true`. Aggregated into the impl's except-set.
- `[Component]` — `AttributeTargets.Field`. Marks `Ref<T>` fields for binding in `Bind`.
- `[Autowired]` — `AttributeTargets.Field`. Marks `IBean`-derived (single-resolve) or `IReadOnlyList<TI>` (collection-resolve) dep fields for `Wire`.

## 6. Authoring shape

User writes:
- `sealed partial class Foo : BeanBase, IGridPositionBean`
- `[Bean]` + `[Require]`/`[Except]`/`[Priority]`
- `[Component] Ref<T>` fields and `[Autowired] TI` / `IReadOnlyList<TI>` fields
- domain members

User writes **no ctor, no `Bind`, no `Relocate`, no `Wire`, no `Context` declaration** — the planned source generator emits them.

## 7. `Ref<T>`

```csharp
public struct Ref<T> {
    public Ref(T[] array, int index);
    public void Relocate(int index);
    public ref T Value => ref array[index];
}
```
Public, documented utility (not bean-machinery-only). Zero-copy read/write access to one component, relocatable across slots.

---

## Deferred (out of scope until implemented)

The following are explicitly **not** part of the current contract: pool eviction events (`PoolEvicted`, `BeanDropped`), `BeanNotFoundException`, two-phase Applicability fixpoint with tie-break, `Enumerate`/`EnumerateAll`/`GetAll`/`ForEachAll`, `BeanTypeEnumerator`, `ArchBeanRegistry`, source-generator ABN001–ABN007 diagnostics, thread-safety guarantees, lazy-build semantics. Reintroduce each only alongside the code that implements it.
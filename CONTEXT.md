# Arch.Bean

A Spring-style "bean" abstraction over the [Arch ECS](https://github.com/genaray/Arch) framework: interface-based per-entity beans that map onto ECS components, with archetype-build-time type-resolution and Autowiring.

## Language

### Core

**Bean**:
A per-entity service exposing an entity's ECS components through a bean interface.
_Avoid_: View, Component, Dto

**Bean Interface**:
An interface extending `IBean` that declares the contract one or more Implementations realise; the resolution key for polymorphic access. Marker-style (zero members) is valid.
_Avoid_: Bean Type, Contract, Service Interface

**Implementation**:
A concrete `[Bean]` class inheriting `BeanBase` and realising one or more bean interfaces, applicable to archetypes whose Signature satisfies its `[Require]`/`[Except]` constraints.
_Avoid_: Impl, ConcreteBean, Realisation, BeanClass

**Bean Graph**:
The wiring of an entity's beans for one archetype — each Bean Interface resolving to its applicable Implementation, with dependencies bound between them.
_Avoid_: Wiring, Container, GraphInstance

**Autowiring**:
The resolution of a Bean's dependencies on other Beans of the same Bean Graph, performed at graph-build time by `Wire`. Covers single-resolve (`[Autowired] TI`) and collection-resolve (`[Autowired] IReadOnlyList<TI>`).
_Avoid_: Wiring, Dependency Injection, Injection, Binding

### Structure

**IBean**:
The marker interface all Bean Interfaces extend; exposes `BeanContext Context { get; }` (read-only). Domain Interfaces extend `IBean`; the constraint anchor for `Get<TI>`/`ForEach<TI>`. Carries no `Bind`/`Relocate`/`Wire` machinery (those live on `BeanBase`).
_Avoid_: IBeanBase, BeanBase, IBeanInterface

**BeanBase**:
The abstract base class all Implementations inherit, realising `IBean`. Carries `Context`, and `internal protected abstract` `Bind`/`Relocate`/`Wire` — invisible from a domain interface reference but overridable by a generated partial.
_Avoid_: Bean, AbstractBean, BeanImpl

**BeanContext**:
The shared per-`BeanGraph` context (`Entity`, `World`, `Archetype`, `ChunkIndex`, `EntityIndex`). A `class` so all beans of one graph see the same entity on cursor move.
_Avoid_: Context, SlotContext, EntityContext

**BeanGraph**:
The per-rent archetype-bound state: one `BeanContext`, one packed `BeanBase[] Beans`, and the `Sparse`/`SparseList` index tables mapping `Bean<TI>.Id` → local index (`-1` = absent).
_Avoid_: Wiring, Container, GraphInstance

**BeanPool**:
A per-archetype fixed-size buffer of pre-wired Bean Graphs, rented by Bean Cursors; `internal` type (user never names it).
_Avoid_: Pool, GraphPool, Buffer

**BeanCursor**:
A disposable `ref struct` temporarily holding a rented Bean Graph for access to one entity's beans via `Get`, with movement primitives `Locate`/`EnterChunk`.
_Avoid_: Cursor, Scope, Handle

**Ref**:
A public lightweight handle into an ECS component array by index, providing zero-copy read/write access to one entity's component and relocatable across slots. Usable inside beans via `[Component]` or standalone for general ECS array access.
_Avoid_: Pointer, ArraySlot, Span

**Bean\<TI\>.Id** / **BeanImplMetadata**:
`Bean<TI>.Id` is the static global identity assigned once per bean interface. `BeanImplMetadata` records one Implementation's Type, Factory, Require/Except sets, Priority, implemented interfaces, and component/bean dependencies; aggregated in the static `Bean` registry.
_Avoid_: BeanType, BeanRecord

### Lifecycle

**Bind**:
Attaches a Bean's Component References to a `Chunk`'s component arrays. Called per chunk-transition by the cursor; runs over all beans uniformly (empty body when no `[Component]` fields).
_Avoid_: Attach, WireUp, Setup

**Relocate**:
Moves a Bean's Component References to a new slot within their Chunk, called per entity by the cursor.
_Avoid_: Move, Shift, Rebind

**Wire**:
Injects a Bean's `[Autowired]` dependencies (single-resolve from `Sparse`, collection-resolve from `SparseList`) at graph-build time, called once per bean after construction.
_Avoid_: Inject, Autowire, Hookup

### Authoring Attributes

All in `namespace Arch.Bean.Attributes`.

**[Bean]**:
On a sealed partial class inheriting `BeanBase`; marks it as an Implementation. Required on every Implementation.
_Avoid_: Implementation, Component, ArchBean

**[Component]**:
On a `Ref<T>` field of a Bean; marks it for binding to the ECS component array of type `T` during `Bind`.
_Avoid_: ComponentRef, Field, Data

**[Autowired]**:
On a Bean field; marks it as a dependency for Autowiring — single Bean (`TI`, throws on absent/uncertain) or `IReadOnlyList<TI>` (all applicable impls, empty if none). `TI?` is optional (skips applicability gate).
_Avoid_: Inject, Depends, Wire

**[Require]**:
On an Implementation class, `AllowMultiple=true`; the Implementation applies only to archetypes whose Signature contains the given component type. Multiple `[Require]` aggregate.
_Avoid_: Needs, DependsOn, Has

**[Except]**:
On an Implementation class, `AllowMultiple=true`; the Implementation excludes archetypes whose Signature contains the given component type.
_Avoid_: Without, Excludes, Not

**[Priority]**:
On an Implementation class; declares manual priority for breaking single-resolve ties after structural specificity (higher wins). Default 0 if absent.
_Avoid_: Order, Rank, Precedence

### Access API

**Peek**:
Opens a Bean Cursor for ad-hoc access to one entity's beans; rents + binds + locates in one call.
_Avoid_: Open, View, Inspect

**GetCursor**:
Opens an unbound Bean Cursor for an Archetype; user drives `EnterChunk`/`Locate` for manual iteration.
_Avoid_: For, OpenArchetype

**Get**:
Resolves the single applicable Implementation of a Bean Interface from the current cursor.
_Avoid_: Resolve, Lookup, Fetch

**ForEach**:
Iterates all archetypes realising the given Bean Interface, yielding each entity's single-resolved bean as the Bean Interface.
_Avoid_: Each, Iterate, Walk
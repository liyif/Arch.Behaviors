# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build Commands

```bash
dotnet build
dotnet build Arch.Bean/Arch.Bean.csproj
```

No test project exists yet.

## Architecture

Arch.Bean is a C# library (net10.0) that adds a Spring-style "bean" abstraction on top of the [Arch ECS](https://github.com/genaray/Arch) framework. It lets you define interface-based beans that map onto ECS components, with dependency injection between beans and polymorphic access to component data.

### Core Concepts

- **IBean** (`IBean.cs`) — base interface. Beans bind to an Arch `Chunk` and can relocate when entity slot changes. A source generator is planned to emit the boilerplate (`Bind`, `Relocate`, constructor, `Context` property).
- **Ref<T>** (`Ref.cs`) — lightweight struct holding a reference into a component array by index. Provides `ref T Value` for zero-copy access.
- **BeanContext** — per-entity context carrying `Entity`, `World`, `Archetype`, and `ChunkIndex`.
- **BeanPool / BeanGraph** — object pool per archetype. A `BeanGraph` holds the array of `IBean` instances for one entity; `BeanPool` manages a buffer of these graphs.
- **Beans** (`IBean.cs`) — top-level API. Holds a `Dictionary<Archetype, BeanPool>`, exposes `Peek(entity)` returning a `BeanCursor`, and `ForEach<TI>` for iteration.
- **BeanCursor** — ref struct (disposable) for temporarily accessing an entity's beans via `Get<TI>()`.

### Attributes (`Attributes/AutowiredAttribute.cs`)

- `[Component]` on a `Ref<T>` field — marks it for binding to the ECS component array in `Bind()`.
- `[Autowired]` on an `IBean` field — marks it for bean-to-bean dependency injection.
- `[Require(typeof(T))]` on a bean class — the bean only applies to archetypes containing component T.
- `[Except(typeof(T))]` on a bean class — the bean excludes archetypes containing component T.

### Design Pattern

Users define an interface (e.g. `IGridPositionBean : IBean`) with domain logic, then write one or more sealed partial classes implementing it for different component types. The `[Require]` attribute controls which archetype each implementation targets. This gives polymorphic access — `Get<IGridPositionBean>()` resolves to the correct implementation based on the entity's archetype.

### Status

The library is early-stage. Many methods in `BeanPool`, `BeanCursor`, and `Beans` are stubbed (return default or have TODO comments). A source generator to emit `Bind`/`Relocate`/constructor boilerplate is planned but not yet implemented.

## Agent skills

### Issue tracker

Issues live as markdown files under `.scratch/<feature>/` (local-markdown tracker; no PRs as a triage surface). See `docs/agents/issue-tracker.md`.

### Triage labels

Default five-role vocabulary: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context — one `CONTEXT.md` + `docs/adr/` at the repo root. See `docs/agents/domain.md`.

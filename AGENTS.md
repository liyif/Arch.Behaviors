# AGENTS.md

## Build and verification

- Use a .NET 10 SDK. From this root run `dotnet build Arch.Behaviors.sln`, `dotnet test Arch.Behaviors.sln`, and `dotnet run --project Arch.Behaviors.Sample/Arch.Behaviors.Sample.csproj`.
- Runtime targets net6/net8/net10; generator netstandard2; tests/sample net10; independent TemplateLibrary net8/net10. PolySharp supplies required-member attributes where needed.
- Verify runtime and generator packages in Release and a separate PackageReference consumer. Runtime bundles one generator under analyzers/dotnet/cs/. Generator has no runtime assembly reference and no lib payload.
- Tests use xUnit/FluentAssertions and GeneratorAssembly alias for direct Roslyn diagnostics. TestTile.X emits known CS0649. Generated binding constructors locally suppress CS8618. Never edit obj-generated/ignored output.
- See docs/README.md for the documentation index and docs/di-redesign.zh-CN.md for resolution and recovery rules. Verify packages with scripts/verify-packages.py.

## Layout and naming

- Runtime, generator, tests, TemplateLibrary and sample are separate projects. Do not restore duplicate nested generator directories or the removed runtime handwritten example.
- Behavior is a composable object backed by ECS Binding. Business contracts derive IBehavior; implementations usually end in Behavior. Runtime owns archetype pools; Lease borrows a movable Graph; Descriptor declares one implementation.
- Preserve Arch.Behaviors naming. Do not introduce Bean/Autowired/Impl vocabulary or rename accurate generic utilities.
- Runtime files use #region usings and file-scoped namespace. Nullable is enabled; generated code uses global-qualified names and #nullable enable. Same-assembly overrides use protected internal; consumer overrides use protected.

## Generator protocol

- Author top-level [Behavior] partial classes or mutable partial structs. Structs have generated auto layout and cannot own disposable resources. Concrete classes are sealed and have an IBehavior-derived contract. Abstract templates need no contract, registration or factory.
- Sources remain FromComponent, FromBehavior, FromService and FromResource, with RequiresComponent/ExcludesComponent and BehaviorPriority.
- FromBehavior: T is One, T? Optional, IReadOnlyList<T>/IEnumerable<T>/T[] Many. Nullable outer collections remain Many and non-null. RequireAll=true is allowed only on Many; empty planned Many satisfies it.
- Generate binding constructor, BindComponents, ResolveExternalDependencies, ConnectBehaviors, Descriptor and optional module registration. External fields resolve before Behavior references connect. Methods call their immediate template base once per phase; private/hidden ancestor fields remain assigned by their own declaration layer.
- Descriptor schema 6, template schema 2. Old/incomplete cross-assembly protocols fail explicitly. Keep hardcoded symbol metadata names and arities aligned with runtime; models remain value-equatable.
- ARCHBEHAVIOR001–018 validate declarations, sources, field mutability, component conditions, reserved binding constructor, template protocol, RequireAll shape and concrete group membership, type parameters and struct disposal. Parent contracts are transitive and diamond-deduplicated; IBehavior is only a marker.
- AutoRegister=false preserves complete metadata without module initializer. Catalog is process-global, mutable and not concurrency-safe; Runtime captures and deep-freezes it. Explicit descriptor order is preserved; automatic order sorts assembly/type identities. Public Descriptors allocates detached declaration copies.

## Behavior groups and Microsoft DI

- See docs/di-groups.zh-CN.md. Group attributes route generated registration only to the designated typed catalogs. Each typed runtime owns separate plans and pools. Null descriptors select the matching automatic catalog, explicit lists replace it even when empty.
- Use ordinary DI registrations for BehaviorRuntime and BehaviorRuntime<TGroup>. The container supplies World, IServiceProvider and optional BehaviorOptions or BehaviorOptions<TGroup>. Keep the core container-neutral. The host controls scopes and shutdown. Behavior cleanup must tolerate external services having already been disposed.

## Resolution and assembly

- One pure cached plan and one pool per archetype. No root closures, per-root pools or archetype container builders. Runtime accepts caller-owned IServiceProvider without a DI package dependency.
- PlanCompiler first filters component conditions, then removes One consumers without any surviving provider to a greatest structural fixed point, then freezes single selection and Many lists. Ranking uses normalized required/excluded set dominance then frontier priority. Failed winners are never reselected; ambiguity remains ambiguous after failures.
- One, RequireAll Many and generic Optional closed to non-nullable struct storage form frozen strong edges. One ambiguity and missing required resources statically block their consumer. Failures propagate only backwards on strong edges via a monotone queue. Nullable storage and normal Many are weak. Do not prune healthy providers because their consumers failed.
- See docs/generic-behaviors.zh-CN.md. Register each open definition once. Close single-field parameters against frozen winners per archetype. Use IBehaviorInstance for graph storage, share one box per struct, connect references before copying values in dependency order, and recursively rebind embedded values by ref on chunk changes.
- Construct candidates, propagate failures, resolve external fields, propagate again, clean unavailable adopted objects, build healthy collection caches, connect generated Behavior fields, then publish. Only complete references are published; a Ready graph can have Degraded health. Factory/provider faults are local; cancellation, memory exhaustion and connection protocol errors abort the new operation.
- Validate exact concrete type, current Binding and unique ownership before adoption. Rejected/undelivered objects remain factory-owned. Cleanup is reverse creation order, at most one attempt per adopted object; continue after errors and release ownership/references. Cleanup must tolerate partial initialization. Cleanup faults of isolated nodes are reported and do not invalidate independent healthy nodes.
- Required services are exact CLR lookups; failures disable the consumer. Optional failures produce default plus contextual issue; ordinary absence is normal. External fields resolve once per Graph/field; generated-only construction phase guards Binding lookup. Collections/Nullable<T> follow provider exact-type semantics, independent of Behavior cardinality.
- Resources are a copied readonly exact-type map; wrong mapping types fail Runtime configuration. Required missing resources block locally before factories; optional missing/null is normal. Objects/provider/scopes/services/World remain caller-owned and must outlive Runtime use.
- Explain is factory/provider/event free and reports static issues/strong edges. Graph reports record actual instances and errors. CanInstantiate is retained as always-true compatibility, not a pool gate. Per-Graph health is immutable after publication, and different Graphs in a pool may differ.

## Queries, pooling and lifetime

- GetBehaviorStatus distinguishes Missing/Ambiguous/Unavailable/Ready. TryGet is false/null for all non-Ready domain states; GetBehavior throws contextual BehaviorQueryException. Raw integer query unsigned bounds retain absent sentinel behavior for negative/unknown IDs. Invalid descriptor IDs are rejected at freeze.
- GetBehaviors returns cached readonly healthy providers in plan order; each injected array is an independent snapshot. Graph.Behaviors exposes only healthy objects. HasUniqueBehavior on Graph/Lease means Ready; pool HasUniqueCandidate describes static selection.
- Cached Many views use an internal array-backed ReadOnlyCollection subclass that reimplements IReadOnlyList Count/index access directly. Preserve IList/non-generic readonly behavior and covariance; do not expose the backing array.
- Ordinary Borrow may return Degraded. Borrow<T>/TryBorrow<T> select a Ready idle Graph using the same full pool. No factory retry when idle degraded graphs exist; distinguish Busy, Unavailable, Missing, Ambiguous and AsyncPreparationRequired. Empty sync-cleanable pools expand; InitialPoolSize (default 1) is a prewarm count, not a limit.
- ParallelForEach borrows and returns graphs on the caller thread. Each chunk range owns a graph. No same-runtime reentry during worker execution. The caller handles safety of shared dependencies and keeps World structure stable.
- ForEach skips unavailable/ambiguous archetypes and returns an iteration report; unrelated faults do not block healthy callbacks. Business exceptions propagate after Lease return and do not mutate DI health.
- ForEach trusts its own World archetype snapshot, resolves the contract ID once and uses the capability core with cached plans; a successful borrow permits direct internal Ready-slot access.
- Prepare/PrepareAsync top up idle graphs and return observations. Prepare(0) performs static validation without factories/provider; zero observations never prove service readiness. RequireReady<T>/ThrowIfIncomplete are explicit startup checks. Cancellation/infrastructure failure rolls back only new graphs, preserving the old pool.
- RepairAsync requires no active Runtime leases. Build candidate Graphs before commit; accept only a strict superset in Ready implementations or successful optional external fields without losing either set. Preserve rejected old Graphs, clean rejected candidates, atomically replace accepted entries, then clean old objects with post-commit errors reported. Replacement resets ordinary instance fields; persistent state belongs in ECS/services. Static configuration changes require new Runtime.
- Async-only potentially owned types require PrepareAsync before synchronous factories run. Prewarmed graphs borrow/return synchronously. Sync close refuses actual async-only owned instances; DisposeAsync prefers IAsyncDisposable. Close rejects active leases before state changes; cleanup continues and closes once.
- Lease is a copyable ref struct without generation tracking. Return each borrow exactly once; after any copy is disposed, no copy may be used or disposed again. Default Dispose is a no-op; query/movement APIs trust an active non-default lease. Escaped raw object/component references are unsafe; ordinary Behavior fields persist across entity rentals.
- Trust callers to supply live entities, current archetypes and pools from the runtime’s World. MoveTo requires the lease’s archetype. Keep these preconditions unchecked, including on public entrypoints. Preserve Pure ECS compatibility by avoiding Entity.WorldId and global World lookup. Defer structural edits that could invalidate a binding from the start of borrowing through lease return. Failed Borrow returns its graph. Rent/return clear bound state; Entity/ComponentRef access requires binding as an unchecked caller precondition. MoveToIndex only assigns an index; BindChunk resets it to zero. Low-level chunk/index operations still require caller discipline about structural changes.
- Construction/preparation/repair/cleanup and post-publication notifications block same-runtime reentry; normal business callbacks may nest Borrow. Ordinary observer errors are recorded without invalidating published graphs. Runtime is not synchronized for concurrent use.

## Scope

- Follow explicit user changes to DI semantics; do not introduce unrelated changes to structural-edit guarantees, threading or ownership.
- Do not reintroduce deleted CLAUDE.md, CONTEXT.md or docs/agents tracker scaffolding, and do not assume a .scratch issue tracker. This repository's direct documentation and user instructions are the spec sources.

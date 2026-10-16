# Standard service injection and container experiment

> This file records the original bridge and its historical verification. Current alpha5 behavior is defined by [DI redesign](di-redesign.zh-CN.md) and [migration](di-migration.zh-CN.md): required service failures are local, optional service exceptions become diagnosed defaults, and Binding lookups are construction-only. Statements below about propagated failures/direct lookups describe the old bridge, not the current API.

Baseline: `52bad33`. The user requested continuing standard DI integration, then rejected Autofac graph takeover because archetype-specific registration and adaptation would retain too much complexity. This change integrates external services only.

The subsequent complete target design is [di-strategy.zh-CN.md](di-strategy.zh-CN.md). This document records the already implemented service-provider bridge; the original acceptance/results below are historical. Current strict resolution, resources, templates and lifecycle are described in [di-migration.zh-CN.md](di-migration.zh-CN.md).

## Implementation acceptance

- BehaviorRuntime accepts a caller-owned IServiceProvider through the optional `services` argument. IServiceProvider is a BCL interface, so the core adds no DI package dependency; callers choose the container implementation.
- `[FromService] T` resolves a required registration and fails during graph construction when missing. `[FromService] T?` allows absence. A provider exception is never converted into an optional absence.
- Collection service fields are resolved by the external provider; IEnumerable<T> follows its normal container semantics, independently of FromBehavior cardinality.
- Service injection happens once per graph construction, never on entity movement or pooled reuse. Multiple contracts for one behavior retain the same behavior instance.
- Provider scopes own their services and must remain alive throughout all use of the runtime and its retained graphs. The runtime does not create or dispose providers/scopes, and does not claim validation of provider lifetime relationships hidden by generated factory calls.
- At the original bridge baseline, FromResource dictionary lookup and default-on-absence were unchanged; the full strategy now freezes mappings and enforces required resources. Resource entries and DI service registrations have separate sources, without fallback or precedence rules.
- The original bridge preserved behavior resolution and borrowing; the full strategy adds strict ambiguity and owned behavior cleanup.
- Demonstrate Microsoft DI with a runnable sample and real-provider integration tests. Build all runtime targets, run the full test suite, and validate the packaged generator/runtime in a separate consumer.

## Decision: retain generated behavior graph assembly

Autofac graph takeover was considered and rejected following the user's feedback. Although one builder per archetype is not mandatory, an adapter would still need to preserve component filtering, dependency cascades, priority/ambiguity policy, Many membership, binding and whole-graph pooling. No Autofac prototype or production dependency is added, and no Autofac benchmark conclusions are claimed.

The runtime accepts IServiceProvider so the caller can use Microsoft DI or another compatible provider without introducing a container builder into archetype resolution. The generated graph continues to own behavior instances and their mutable entity binding. External DI owns external service instances and disposal.

## Usage

```csharp
using var provider = new ServiceCollection()
    .AddScoped<VisitCounter>()
    .BuildServiceProvider(new ServiceProviderOptions {
        ValidateScopes = true,
        ValidateOnBuild = true
    });
using var worldScope = provider.CreateScope();
using var world = World.Create();
using var runtime = new BehaviorRuntime(world, services: worldScope.ServiceProvider);
// Use runtime only while worldScope is alive.
```

`[FromService]` resolves the field's declared service type. Register interfaces explicitly. `IEnumerable<T>` receives the provider's collection behavior; arrays and IReadOnlyList<T> are not automatically converted by Arch.Behaviors. A nullable value-type field requests Nullable<T>, not its underlying T. Transient registrations produce an instance per field resolution during graph construction, which the graph retains across rentals. They are not transient per entity or per borrow.

Each graph stores the resolved service fields once. Direct Binding.GetService<T>() calls remain ordinary provider lookups and can resolve a new transient each time. A missing required registration or factory exception propagates from pool construction/prewarming; services already created remain owned and tracked by their provider scope.

Scope validation is preserved when a provider rejects root resolution of scoped services. The bridge cannot prove that a caller keeps its scope alive, and does not automatically detect dependencies captured for too long inside custom/generated factories.

## Verification

Implementation commit: `f8a176e` on `feat/service-injection`.

- Full solution build succeeded for runtime net6.0/net8.0/net10.0 and the netstandard2.0 generator. No DI compatibility warnings or core DI package dependency were introduced.
- The focused service integration suite passed 13 cases. The full solution suite passed 66/66, zero failures and zero skipped. Existing resource/default-on-absence, behavior resolution and lease regressions remain passing.
- The runnable sample prints target visits 1, 2, 1 with scoped counts 1, 2, 3 and final count 3. An unregistered optional observer remains absent.
- Release packing succeeded for both runtime and standalone generator, including symbol packages. Runtime retains all three library TFMs and one bundled analyzer; the generator package has one analyzer and no lib DLL. Runtime nuspec contains no DependencyInjection dependency.
- Two isolated consumer projects cover runtime-package-only and standalone-generator-package plus runtime project. Both compile and execute on net8.0 and net10.0. They verify generated required/optional/collection service injection, parent and alias contract identity, distinct graphs with one shared scoped service, entity rebinding and exactly-once scope disposal.
- Each of the four consumer executions warms up 10,000 borrows, then measures 100,000 borrow/move/read/return iterations using GC.GetAllocatedBytesForCurrentThread. Observed allocation: **0 bytes**, service factory calls: **1**, final scope disposal count: **1**. This is an allocation check for this warmed path, not a throughput benchmark or a claim about graph construction or collection-query allocation.
- Cached nupkg SHA-256 values match the freshly packed artifacts, avoiding reuse of earlier 0.2.0-alpha1 packages.

Local evidence: `/tmp/arch-behaviors-service-di/results/service-injection.trx`, `results/verification.json`, four consumer stdout files, consumer projects and isolated package cache. net6.0 library build/pack was verified; no net6.0 runtime is installed, so consumer execution covers net8.0 and net10.0 only.

### Review

### Standards

0 hard violations and 0 judgment-based findings. Reviewed AGENTS.md conventions, generator model equality, core dependency isolation, lifetime ownership and meaningful real-provider tests.

### Spec

0 material findings. Verified every implementation acceptance criterion against the complete `52bad33...f8a176e` change: required/optional exact-type lookup, provider exception propagation, once-per-graph injection, caller-owned scopes, collection/value-type semantics, independent legacy resources, and absence of Autofac/container construction in archetype resolution.

Total findings: Standards 0; Spec 0. All implementation, verification and review checks for this change are complete.

Runtime now implements IDisposable and IAsyncDisposable. Return all leases before closing; a close attempt with active leases fails without changing the runtime. Runtime disposes only its owned behavior instances, in reverse creation order per graph, and never the caller's World, provider, scope, services or resources. DisposeAsync prefers async disposal; sync Dispose rejects existing async-only graphs before closing. Close the runtime before its service scope and World.

Prepare(archetype, count) tops up available graphs, not active rentals. Async-only behavior graphs require PrepareAsync; synchronous exhaustion asks for another async preparation. A failed preparation cleans only its newly constructed graphs and preserves earlier available graphs. Construction and cleanup reject reentrant runtime mutations; ordinary nested borrowing from business callbacks remains supported.

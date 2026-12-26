# Arch.Behaviors

**Polymorphism by archetype for [Arch ECS](https://github.com/genaray/Arch).** Write a system against a C# interface. The runtime selects its implementation and wires its dependencies from the components present in each archetype.

```csharp
runtime.ForEach<IDamageable>(static target => target.TakeDamage(10));
```

A guard and two bosses all run `DamageBehavior`. It requires an `IDamageRule`. The guard uses the standard armor calculation. Both bosses use a capped calculation, with a different limit stored on each entity.

| Archetype | Implementation injected into `DamageBehavior` | What varies per entity |
|---|---|---|
| `Health`, `Armor` | `StandardDamageRule` | Health and armor values |
| `Health`, `Armor`, `DamageCap` | `CappedDamageRule` | Health, armor and the damage limit |

The runtime makes that choice once per archetype. Within a chunk, moving the entire graph to the next entity takes one index assignment.

## Install

```sh
dotnet add package Arch.Behaviors --version 0.4.0
```

The package includes the source generator. Use a console project with nullable reference types enabled. The example works with the default language version for .NET 6, 8 and 10. For .NET 6, use SDK 6.0.428 or a newer SDK.

## Try it

Replace `Program.cs` with the following code.

```csharp
using System;
using Arch.Behaviors;
using Arch.Behaviors.Attributes;
using Arch.Core;

using var world = World.Create();
var guard = world.Create(new Health(100), new Armor(4));
var bossA = world.Create(new Health(100), new Armor(4), new DamageCap(4));
var bossB = world.Create(new Health(100), new Armor(4), new DamageCap(2));

using var runtime = new BehaviorRuntime(world);
runtime.ForEach<IDamageable>(static target => target.TakeDamage(10));

Console.WriteLine(world.Get<Health>(guard).Points); // 94
Console.WriteLine(world.Get<Health>(bossA).Points); // 96
Console.WriteLine(world.Get<Health>(bossB).Points); // 98

public record struct Health(int Points);
public record struct Armor(int Defense);
public record struct DamageCap(int Limit);

public interface IDamageable : IBehavior { void TakeDamage(int amount); }
public interface IDamageRule : IBehavior { int Calculate(int amount); }

[Behavior]
public sealed partial class DamageBehavior : BehaviorBase, IDamageable {
    [FromComponent] private ComponentRef<Health> _health;
    [FromBehavior] private IDamageRule _rule;

    public void TakeDamage(int amount) =>
        _health.Value.Points -= _rule.Calculate(amount);
}

[Behavior]
public sealed partial class StandardDamageRule : BehaviorBase, IDamageRule {
    [FromComponent] private ComponentRef<Armor> _armor;

    public int Calculate(int amount) => Math.Max(0, amount - _armor.Value.Defense);
}

[Behavior]
public sealed partial class CappedDamageRule : BehaviorBase, IDamageRule {
    [FromComponent] private ComponentRef<Armor> _armor;
    [FromComponent] private ComponentRef<DamageCap> _cap;

    public int Calculate(int amount) =>
        Math.Min(_cap.Value.Limit, Math.Max(0, amount - _armor.Value.Defense));
}
```

## How it works

**At build time**, the [source generator](https://github.com/liyif/Arch.Behaviors/tree/main/Arch.Behaviors.SourceGenerators) emits a descriptor, factory and binding methods for each behavior. A `[FromComponent]` field contributes a required component type to the descriptor. For example, the generated binder for `CappedDamageRule` contains the equivalent of these two assignments.

```csharp
_armor = new ComponentRef<Armor>(chunk.GetArray<Armor>(), Binding);
_cap = new ComponentRef<DamageCap>(chunk.GetArray<DamageCap>(), Binding);
```

`ComponentRef<T>` is a struct. These assignments reuse the arrays owned by Arch.

**On first access to an archetype**, the [plan compiler](https://github.com/liyif/Arch.Behaviors/blob/main/Arch.Behaviors/BehaviorPlanCompiler.cs) filters implementations by component signature and removes consumers with unsatisfied required dependencies. Both rules match the bosses. `CappedDamageRule` wins because it requires everything the standard rule requires plus `DamageCap`. Priority breaks ties between the remaining candidates. An unresolved tie is ambiguous.

The runtime caches this plan, including a table mapping contract IDs to graph slots.

**When a pool creates a graph**, it constructs the behaviors, resolves external services and connects fields like `_rule` to the selected instances. A graph can serve a whole archetype during a sequential pass. Nested borrows and parallel traversal can require more graphs.

### Inside a warm ForEach

[ForEach](https://github.com/liyif/Arch.Behaviors/blob/main/Arch.Behaviors/BehaviorRuntime.cs#L112-L147) resolves the contract ID once and snapshots the world's archetypes into a rented array. For each nonempty archetype it tries to borrow a ready graph. It looks up the root behavior once, outside both loops. Here is the inner loop with reporting omitted.

```csharp
for (var i = 0; i < archetype.ChunkCount; i++) {
    lease.BindChunk(i);
    ref var chunk = ref archetype.Chunks[i];
    for (var j = 0; j < chunk.Count; j++) {
        lease.MoveToIndex(j);
        action(behavior);
    }
}
```

- **Per chunk**, [`BindChunk`](https://github.com/liyif/Arch.Behaviors/blob/main/Arch.Behaviors/BehaviorGraph.cs#L291-L304) calls the generated component binders on every healthy behavior in the graph. Each `ComponentRef<T>` holds the chunk's `T[]` and a reference to the graph's shared binding context.
- **Per entity**, `MoveToIndex(j)` sets `Binding.EntityIndex = j`. [`ComponentRef<T>.Value`](https://github.com/liyif/Arch.Behaviors/blob/main/Arch.Behaviors/ComponentRef.cs#L17) returns `ref _array[_binding.EntityIndex]`. Moving from one boss to the next in the same chunk keeps the same `_rule` object and changes which health, armor and cap entries it reads.

This puts the cost of binding a larger graph at chunk boundaries. Every entity still pays for component access and any delegate or interface calls the JIT leaves in place. The example performs no per-entity component discovery, service resolution or behavior allocation.

## Performance

The [damage benchmark](https://github.com/liyif/Arch.Behaviors/tree/main/benchmarks#damage-settlement-with-benchmarkdotnet) exercises a larger pipeline with shields, modifiers and hit listeners. In the Mixed scenario, 4,096 entities span 32 archetypes with eight possible extra components. Each implementation applies the same rules and is checked against a reference simulation.

| Implementation | Mean time per frame | Allocated per frame |
|---|---:|---:|
| Arch, one query with per-entity component lookups | 135.37 µs | 0 B |
| Arch.Behaviors, one `ForEach` | 45.86 µs | 32 B |
| Arch, ten queries split by operation | 19.85 µs | 0 B |
| Arch, generated queries specialized by component combination | 13.70 µs | 0 B |

[Recorded run](https://github.com/liyif/Arch.Behaviors/blob/main/benchmarks/results/damage-20261221/steady-cpu4.json) · BenchmarkDotNet, .NET 10, Arch 2.1, Ryzen 9 7900X, single thread, warmed pools. All archetypes matched. The 32 B covers one iteration report. Skipped archetypes add reporting costs.

In this workload, resolving component combinations ahead of the loop saved time over repeated lookups. Splitting the work into Arch systems or generating specialized queries was faster still. [Startup measurements](https://github.com/liyif/Arch.Behaviors/blob/main/docs/damage-benchmark.zh-CN.md) include the cost of building plans and filling the pools. The recorded run prewarmed eight graphs per archetype. The default is one.

## Composing behaviors

| When you need to… | Use |
|---|---|
| Apply every matching damage modifier | `[FromBehavior] IReadOnlyList<IModifier>` |
| Inject a shield when available | `[FromBehavior] IShield?` |
| Share game rules or resolve services | `[FromResource]` or `[FromService]` with an `IServiceProvider` |
| Keep combat and display graphs separate in one world | `BehaviorRuntime<TGroup>` with explicit descriptors or `[BehaviorGroup<TGroup>]` (C# 11+) |
| Reuse a [generic implementation](https://github.com/liyif/Arch.Behaviors/blob/main/docs/reference.md#generic-implementations) | Derive an empty non-generic `[Behavior]` class or register `ValueBehavior<Health>.Descriptor` explicitly |
| Find out why a behavior is missing | `runtime.Explain(archetype)` |

## Lifetime and access rules

To apply another hit to a single entity, borrow a graph for the duration of the call.

```csharp
using (var lease = runtime.Borrow(bossA)) {
    lease.GetBehavior<IDamageable>().TakeDamage(10);
}
```

- Store per-entity state in components. Pooled behavior instances can serve different entities. Keep references inside the callback or active lease and return each lease exactly once.
- Use live entities from the runtime’s world. Defer structural changes until traversal ends or the lease is returned. Borrow again if the archetype changes.
- Keep the world, service scope and shared resources alive while the runtime uses them.

### Parallel traversal

Use `ParallelForEach<T>` only for independent synchronous callbacks. You are responsible for thread safety of shared services, resources and captured state. Do not reenter the same runtime from a parallel callback.

## Documentation

- [Runnable examples](https://github.com/liyif/Arch.Behaviors/tree/main/Arch.Behaviors.Sample) · [API and generator reference](https://github.com/liyif/Arch.Behaviors/blob/main/docs/reference.md)
- [中文文档](https://github.com/liyif/Arch.Behaviors/blob/main/docs/README.md) · [Release notes](https://github.com/liyif/Arch.Behaviors/blob/main/CHANGELOG.md)
- [Report an issue](https://github.com/liyif/Arch.Behaviors/issues) · [MIT license](https://github.com/liyif/Arch.Behaviors/blob/main/LICENSE)

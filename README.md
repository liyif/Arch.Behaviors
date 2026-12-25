# Arch.Behaviors

Write gameplay logic against C# interfaces and keep entity state in [Arch](https://github.com/genaray/Arch) components.

```csharp
runtime.ForEach<IDamageable>(target => target.TakeDamage(10));
```

A scout and an armored guard can share the same damage code. Arch.Behaviors checks which components each archetype has and wires up the matching behaviors. The guard gets an `IArmor` implementation. The scout gets `null`.

## Install

```sh
dotnet add package Arch.Behaviors --version 0.3.0-beta1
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
var scout = world.Create(new Health(100));
var guard = world.Create(new Health(100), new Armor(4));

using var runtime = new BehaviorRuntime(world);
runtime.ForEach<IDamageable>(target => target.TakeDamage(10));

Console.WriteLine(world.Get<Health>(scout).Points); // 90
Console.WriteLine(world.Get<Health>(guard).Points); // 94

public record struct Health(int Points);
public record struct Armor(int Defense);

public interface IDamageable : IBehavior { void TakeDamage(int amount); }
public interface IArmor : IBehavior { int Reduce(int amount); }

[Behavior]
public sealed partial class DamageBehavior : BehaviorBase, IDamageable {
    [FromComponent] private ComponentRef<Health> _health;
    [FromBehavior] private IArmor? _armor;

    public void TakeDamage(int amount) {
        _health.Value.Points -= _armor?.Reduce(amount) ?? amount;
    }
}

[Behavior]
public sealed partial class ArmorBehavior : BehaviorBase, IArmor {
    [FromComponent] private ComponentRef<Armor> _armor;

    public int Reduce(int amount) => Math.Max(0, amount - _armor.Value.Defense);
}
```

## How it works

Both entities start with 100 health. The same hit leaves the scout at 90 and the guard at 94.

- `[FromComponent]` binds a field to the current entity’s component. Both entities have `Health`, so both get `DamageBehavior`. Only the guard has the `Armor` component required by `ArmorBehavior`.
- `[FromBehavior]` connects behaviors on the same entity. The nullable `IArmor?` field lets the scout take the full hit when armor is absent.
- The generator creates the binding and registration code. The runtime selects implementations once per archetype and reuses a pool of connected behaviors as it traverses entities.

To apply another hit to just the guard, borrow a graph for that entity.

```csharp
using (var lease = runtime.Borrow(guard)) {
    lease.GetBehavior<IDamageable>().TakeDamage(10);
}
```

## Composing behaviors

| When you need to… | Use |
|---|---|
| Apply every matching damage modifier | `[FromBehavior] IReadOnlyList<IModifier>` |
| Choose a different implementation for bosses | `[RequiresComponent(typeof(Boss))]` on a more specific implementation |
| Share game rules or resolve services | `[FromResource]` or `[FromService]` with an `IServiceProvider` |
| Keep combat and display graphs separate in one world | `BehaviorRuntime<TGroup>` with explicit descriptors or `[BehaviorGroup<TGroup>]` (C# 11+) |
| Find out why a behavior is missing | `runtime.Explain(archetype)` |

## Performance

Behaviors are useful when several systems share an operation whose dependencies vary by entity. For simple updates over a fixed set of components, a direct Arch query is usually faster. See the [damage benchmarks](https://github.com/liyif/Arch.Behaviors/tree/main/benchmarks) for comparisons with three Arch query strategies.

## Lifetime and access rules

- Store per-entity state in components. Pooled behavior instances can serve different entities. Keep references inside the callback or active lease and return each lease exactly once.
- Use live entities from the runtime’s world. Defer structural changes until traversal ends or the lease is returned. Borrow again if the archetype changes.
- Keep the world, service scope and shared resources alive while the runtime uses them.

### Parallel traversal

Use `ParallelForEach<T>` only for independent synchronous callbacks. You are responsible for thread safety of shared services, resources and captured state. Do not reenter the same runtime from a parallel callback.

## Documentation

- [Runnable examples](https://github.com/liyif/Arch.Behaviors/tree/main/Arch.Behaviors.Sample) · [API and generator reference](https://github.com/liyif/Arch.Behaviors/blob/main/docs/reference.md)
- [中文文档](https://github.com/liyif/Arch.Behaviors/blob/main/docs/README.md) · [Beta migration notes](https://github.com/liyif/Arch.Behaviors/blob/main/CHANGELOG.md)
- [Report an issue](https://github.com/liyif/Arch.Behaviors/issues) · [MIT license](https://github.com/liyif/Arch.Behaviors/blob/main/LICENSE)

using Arch.Core;

namespace Arch.Behaviors.Sample.Gameplay;

internal static class GameplayDemo {
    public static void Run() {
        using var world = World.Create();
        // An explicit composition root keeps each runnable scenario independent.
        using var runtime = new BehaviorRuntime(world, descriptors: [
            GridPositionBehavior.Descriptor, FloatingPositionBehavior.Descriptor,
            HealthDamageableBehavior.Descriptor, ShieldDamageableBehavior.Descriptor,
            DamageDispatcherBehavior.Descriptor, PoisonStatusBehavior.Descriptor, FrozenStatusBehavior.Descriptor,
            AmbientRenderBehavior.Descriptor, DetailedRenderBehavior.Descriptor, FloatingRenderBehavior.Descriptor
        ], initialPoolSize: 1);
        var player = world.Create(new GridPosition { X = 5, Y = 5 }, new Health { Current = 100 }, new Shield { Current = 30 });
        var wraith = world.Create(new FloatingPosition { X = 7.5, Y = 1 }, new Shield { Current = 20 }, new Frozen { Turns = 2 });
        var cursed = world.Create(new GridPosition(), new Health { Current = 50 }, new Poisoned { DamagePerTick = 5 });

        Hit("player", runtime, player, 25);
        Hit("wraith", runtime, wraith, 10);
        Hit("cursed", runtime, cursed, 8);
        using (var lease = runtime.Borrow(player)) {
            SampleOutput.Verify(lease.GetBehaviorStatus<IDamageable>() == BehaviorAvailability.Ambiguous &&
                !lease.TryGetBehavior<IDamageable>(out _) && lease.GetBehaviors<IDamageable>().Count == 2,
                "Two damage layers remain usable through Many despite single-value ambiguity");
            SampleOutput.Verify(lease.GetBehavior<IRenderable>() is DetailedRenderBehavior,
                "Priority selects detailed rendering; the ambient implementation remains in Many");
            SampleOutput.Verify(lease.GetBehaviors<IRenderable>().Count == 2, "Single-value losers remain queryable");
        }
        using (var lease = runtime.Borrow(wraith)) {
            SampleOutput.Verify(lease.GetBehavior<IPosition>().CoordinateSystem == "floating", "Components select the floating position implementation");
            SampleOutput.Verify(lease.GetBehaviorStatus<IRenderable>() == BehaviorAvailability.Missing && lease.Report.Health == BehaviorHealth.Complete,
                "Frozen excludes floating rendering without degrading unrelated behaviors");
        }

        // Only status behaviors implement IStatusAction. The damage dispatcher is not
        // a status candidate, so it cannot accidentally make poison/frozen ambiguous.
        var statuses = runtime.ForEach<IStatusAction>(status => status.Apply());
        SampleOutput.Iteration("status tick", statuses);
        SampleOutput.Verify(statuses.ProcessedEntityCount == 2, "Both poison and frozen status callbacks execute");
        using (var lease = runtime.Borrow(wraith))
            SampleOutput.Verify(lease.GetBehavior<IFrozenStatus>().RemainingTurns == 1, "Frozen state was updated in ECS");
        using (var lease = runtime.Borrow(cursed))
            SampleOutput.Verify(lease.GetBehaviors<IDamageable>().Single().Current == 37, "Poison reduced cursed health from 42 to 37");
        var rendered = runtime.ForEach<IRenderable>(renderer => renderer.Render());
        SampleOutput.Iteration("render", rendered);
        SampleOutput.Verify(rendered.ProcessedEntityCount == 2, "Rendering skips the excluded archetype only");
    }

    private static void Hit(string name, BehaviorRuntime runtime, Entity entity, int amount) {
        using var lease = runtime.Borrow<IDamageDispatcher>(entity);
        var position = lease.GetBehavior<IDamageDispatcher>().Position; // Injected One differs per archetype.
        Console.WriteLine($"  {name}: {position.CoordinateSystem} ({position.X}, {position.Y}), hit {amount}");
        lease.GetBehavior<IDamageDispatcher>().Hit(amount);
    }
}

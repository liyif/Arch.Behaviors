using Arch.Behaviors;
using Arch.Behaviors.Attributes;
using Arch.Core;

namespace Arch.Behaviors.Sample;

internal static class DegradationDemo {
    public static async Task RunAsync() {
        Console.WriteLine("\n=== Local effect failure and explicit recovery ===");
        using var world = World.Create();
        var broken = true;
        var plugin = RecoverableEffectBehavior.Descriptor;
        await using var runtime = new BehaviorRuntime(world, descriptors: [
            DemoMovementBehavior.Descriptor, EffectDispatcherBehavior.Descriptor, HealthyEffectBehavior.Descriptor,
            plugin with { Factory = binding => broken ? throw new InvalidOperationException("effect plugin unavailable") : plugin.Factory(binding) }
        ], initialPoolSize: 1);
        var actor = world.Create(new GridPosition());
        var archetype = world.GetEntityData(actor).Archetype;
        runtime.Prepare(archetype, 1).RequireReady<IDemoMovement>();
        using (var lease = runtime.Borrow(actor)) {
            lease.GetBehavior<IDemoMovement>().Move();
            Console.WriteLine($"    {lease.Report.Health}: movement works, {lease.GetBehavior<IEffectDispatcher>().Count} effect available");
            lease.GetBehavior<IEffectDispatcher>().Apply();
        }
        broken = false;
        var repair = await runtime.RepairAsync(archetype);
        using (var lease = runtime.Borrow(actor)) {
            Console.WriteLine($"    repaired {repair.ReplacedCount} graph: {lease.Report.Health}, {lease.GetBehavior<IEffectDispatcher>().Count} effects available");
            lease.GetBehavior<IEffectDispatcher>().Apply();
        }
    }
}

internal interface IDemoMovement : IBehavior { void Move(); }
internal interface IDemoEffect : IBehavior { void Apply(); }
internal interface IEffectDispatcher : IBehavior { int Count { get; } void Apply(); }

[Behavior(AutoRegister = false)]
internal sealed partial class DemoMovementBehavior : BehaviorBase, IDemoMovement {
    [FromComponent] private ComponentRef<GridPosition> _position;
    public void Move() => _position.Value.X++;
}
[Behavior(AutoRegister = false)]
internal sealed partial class HealthyEffectBehavior : BehaviorBase, IDemoEffect {
    public void Apply() => Console.WriteLine("      healthy effect");
}
[Behavior(AutoRegister = false)]
internal sealed partial class RecoverableEffectBehavior : BehaviorBase, IDemoEffect {
    public void Apply() => Console.WriteLine("      recovered effect");
}
[Behavior(AutoRegister = false)]
internal sealed partial class EffectDispatcherBehavior : BehaviorBase, IEffectDispatcher {
    [FromBehavior] private IReadOnlyList<IDemoEffect> _effects;
    public int Count => _effects.Count;
    public void Apply() {
        foreach (var effect in _effects) {
            try { effect.Apply(); }
            catch (Exception error) {
                // The game dispatcher chooses to continue. Execution errors do not mutate DI health.
                Console.WriteLine($"      {effect.GetType().Name} execution failed: {error.Message}");
            }
        }
    }
}

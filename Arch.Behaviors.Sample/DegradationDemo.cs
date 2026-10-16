using Arch.Behaviors.Attributes;
using Arch.Core;
using Microsoft.Extensions.DependencyInjection;

namespace Arch.Behaviors.Sample;

internal static class DegradationDemo {
    public static async Task RunAsync() {
        var backendAvailable = false;
        var backendAttempts = 0;
        using var provider = new ServiceCollection().AddTransient(_ => {
            backendAttempts++;
            return backendAvailable ? new EffectBackend() : throw new InvalidOperationException("Effect backend is temporarily offline");
        }).BuildServiceProvider();
        using var scope = provider.CreateScope();
        using var world = World.Create();
        await using var runtime = new BehaviorRuntime(world, descriptors: [
            DemoMovementBehavior.Descriptor, EffectDispatcherBehavior.Descriptor,
            HealthyEffectBehavior.Descriptor, RecoverableEffectBehavior.Descriptor,
            RequiredEffectConsumerBehavior.Descriptor, OptionalEffectConsumerBehavior.Descriptor,
            StrictEffectDispatcherBehavior.Descriptor
        ], services: scope.ServiceProvider, initialPoolSize: 1);
        var actor = world.Create(new MovementState());
        var archetype = world.GetEntityData(actor).Archetype;
        var preflight = runtime.Prepare(archetype, 0);
        SampleOutput.Verify(backendAttempts == 0 && !preflight.HasObservations,
            "Prepare(0) does not call the provider or pretend to validate actual service readiness");
        runtime.Prepare(archetype, 1).RequireReady<IDemoMovement>();
        using (var lease = runtime.Borrow(actor)) {
            SampleOutput.Assembly(lease.Report);
            lease.GetBehavior<IDemoMovement>().Move();
            lease.GetBehavior<IEffectDispatcher>().Apply();
            SampleOutput.Verify(lease.GetBehavior<IEffectDispatcher>().Count == 1, "Many keeps the healthy effect when one backend fails");
            SampleOutput.Verify(lease.GetBehaviorStatus<IRequiredEffectConsumer>() == BehaviorAvailability.Unavailable &&
                lease.GetBehaviorStatus<IStrictEffectDispatcher>() == BehaviorAvailability.Unavailable,
                "One and RequireAll propagate failure to their consumers only");
            SampleOutput.Verify(!lease.GetBehavior<IOptionalEffectConsumer>().HasEffect,
                "Optional keeps its consumer alive and injects null");
            SampleOutput.Verify(lease.GetBehaviorStatus<IDemoEffect>() == BehaviorAvailability.Unavailable &&
                lease.GetBehaviors<IDemoEffect>().Count == 1,
                "The failed high-priority winner is not silently replaced by a healthy loser");
        }
        backendAvailable = true;
        var borrowed = runtime.TryBorrow<IRecoverableEffect>(actor, out var unavailable, out var reason);
        unavailable.Dispose();
        SampleOutput.Verify(!borrowed && reason == BehaviorBorrowFailure.Unavailable && backendAttempts == 1,
            "Changing the provider does not trigger hidden retries during capability borrowing");

        // Every lease above is returned before maintenance. Repair replaces behavior
        // objects; the entity's component state survives because it belongs to ECS.
        var repair = await runtime.RepairAsync(archetype);
        SampleOutput.Verify(repair.ReplacedCount == 1 && repair.CleanupErrors.Count == 0 && backendAttempts == 2,
            "Explicit repair builds and commits one improved graph");
        using (var lease = runtime.Borrow<IRecoverableEffect>(actor)) {
            SampleOutput.Assembly(lease.Report);
            SampleOutput.Verify(lease.Report.Health == BehaviorHealth.Complete &&
                lease.GetBehavior<IEffectDispatcher>().Count == 2 &&
                lease.GetBehavior<IOptionalEffectConsumer>().HasEffect &&
                lease.GetBehaviorStatus<IRequiredEffectConsumer>() == BehaviorAvailability.Ready &&
                lease.GetBehaviorStatus<IStrictEffectDispatcher>() == BehaviorAvailability.Ready &&
                lease.GetBehavior<IStrictEffectDispatcher>().Count == 2,
                "Recovered references include One, Optional, Many and RequireAll consumers");
            SampleOutput.Verify(lease.GetBehavior<IDemoMovement>().Distance == 1, "ECS movement state survives whole-graph replacement");
            lease.GetBehavior<IEffectDispatcher>().Apply();
            Console.WriteLine("  Required consumer can now invoke its injected collaborator:");
            lease.GetBehavior<IRequiredEffectConsumer>().ApplyRequired();
        }
    }
}

internal struct MovementState { public int Distance; }
internal interface IDemoMovement : IBehavior { int Distance { get; } void Move(); }
internal interface IDemoEffect : IBehavior { void Apply(); }
internal interface IRecoverableEffect : IDemoEffect;
internal interface IEffectDispatcher : IBehavior { int Count { get; } void Apply(); }
internal interface IRequiredEffectConsumer : IBehavior { void ApplyRequired(); }
internal interface IOptionalEffectConsumer : IBehavior { bool HasEffect { get; } }
internal interface IStrictEffectDispatcher : IBehavior { int Count { get; } }
internal sealed class EffectBackend { public void Apply() => Console.WriteLine("    recovered effect"); }

[Behavior(AutoRegister = false)]
internal sealed partial class DemoMovementBehavior : BehaviorBase, IDemoMovement {
    [FromComponent] private ComponentRef<MovementState> _state;
    public int Distance => _state.Value.Distance;
    public void Move() => _state.Value.Distance++;
}
[Behavior(AutoRegister = false)]
internal sealed partial class HealthyEffectBehavior : BehaviorBase, IDemoEffect {
    public void Apply() => Console.WriteLine("    healthy effect");
}
[Behavior(AutoRegister = false), BehaviorPriority(10)]
internal sealed partial class RecoverableEffectBehavior : BehaviorBase, IRecoverableEffect {
    [FromService] private EffectBackend _backend;
    public void Apply() => _backend.Apply();
}
[Behavior(AutoRegister = false)]
internal sealed partial class RequiredEffectConsumerBehavior : BehaviorBase, IRequiredEffectConsumer {
    [FromBehavior] private IRecoverableEffect _effect;
    public void ApplyRequired() => _effect.Apply();
}
[Behavior(AutoRegister = false)]
internal sealed partial class OptionalEffectConsumerBehavior : BehaviorBase, IOptionalEffectConsumer {
    [FromBehavior] private IRecoverableEffect? _effect;
    public bool HasEffect => _effect is not null;
}
[Behavior(AutoRegister = false)]
internal sealed partial class StrictEffectDispatcherBehavior : BehaviorBase, IStrictEffectDispatcher {
    [FromBehavior(RequireAll = true)] private IReadOnlyList<IDemoEffect> _effects;
    public int Count => _effects.Count;
}
[Behavior(AutoRegister = false)]
internal sealed partial class EffectDispatcherBehavior : BehaviorBase, IEffectDispatcher {
    [FromBehavior] private IReadOnlyList<IDemoEffect> _effects;
    public int Count => _effects.Count;
    public void Apply() {
        foreach (var effect in _effects) effect.Apply();
        // Apply exceptions deliberately propagate here. A game dispatcher can choose
        // per-effect handling, but business failures should not mutate DI health.
    }
}

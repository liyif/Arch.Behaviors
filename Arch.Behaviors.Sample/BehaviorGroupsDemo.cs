using Arch.Behaviors.Attributes;
using Arch.Core;
using Microsoft.Extensions.DependencyInjection;

namespace Arch.Behaviors.Sample;

internal static class BehaviorGroupsDemo {
    public static async Task RunAsync() {
        using var world = World.Create();
        world.Create(new HitPoints { Current = 100 });
        await using var provider = new ServiceCollection()
            .AddSingleton(world)
            .AddScoped<BattleLog>()
            .AddScoped<BattleSystem>()
            .AddSingleton(new BehaviorOptions<Combat> {
                InitialPoolSize = 1,
                Resources = new Dictionary<Type, object> { [typeof(DamageAmount)] = new DamageAmount(12) }
            })
            .AddScoped<BehaviorRuntime<Combat>>()
            .AddScoped<BehaviorRuntime<Display>>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        BattleLog log;
        await using (var scope = provider.CreateAsyncScope()) {
            var system = scope.ServiceProvider.GetRequiredService<BattleSystem>();
            system.Tick();
            system.Tick();
            log = scope.ServiceProvider.GetRequiredService<BattleLog>();
            SampleOutput.Verify(log.Events.SequenceEqual(["hit", "display 88", "hit", "display 76"]),
                "Separate runtime groups share the same ECS data and scoped service");
        }
        SampleOutput.Verify(log.Events.SequenceEqual(["hit", "display 88", "hit", "display 76", "log closed"]),
            "The DI scope owns the shared log");
    }
}

internal sealed class Combat;
internal sealed class Display;
internal struct HitPoints { public int Current; }
internal sealed record DamageAmount(int Value);
internal sealed class BattleLog : IDisposable {
    public List<string> Events { get; } = new();
    public void Dispose() => Events.Add("log closed");
}

internal sealed class BattleSystem(BehaviorRuntime<Combat> combat, BehaviorRuntime<Display> display) {
    public void Tick() {
        combat.ForEach<IHit>(static target => target.Hit());
        display.ForEach<IShowHealth>(static target => target.Show());
    }
}

internal interface IHit : IBehavior { void Hit(); }
internal interface IShowHealth : IBehavior { void Show(); }

[Behavior, BehaviorGroup<Combat>]
internal sealed partial class HitBehavior : BehaviorBase, IHit {
    [FromComponent] private ComponentRef<HitPoints> _health;
    [FromResource] private DamageAmount _amount;
    [FromService] private BattleLog _log;

    public void Hit() {
        _health.Value.Current -= _amount.Value;
        _log.Events.Add("hit");
    }
}

[Behavior, BehaviorGroup<Display>]
internal sealed partial class ShowHealthBehavior : BehaviorBase, IShowHealth {
    [FromComponent] private ComponentRef<HitPoints> _health;
    [FromService] private BattleLog _log;
    public void Show() => _log.Events.Add($"display {_health.Value.Current}");
}

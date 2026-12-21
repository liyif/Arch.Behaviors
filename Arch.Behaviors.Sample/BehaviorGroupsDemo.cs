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
            .AddBehaviors<Combat>(options => {
                options.InitialPoolSize = 1;
                options.Resources.Add(typeof(DamageAmount), new DamageAmount(12));
            })
            .AddBehaviors<Display>(options => options.InitialPoolSize = 1)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        BattleLog log;
        await using (var scope = provider.CreateBehaviorScope()) {
            var system = scope.ServiceProvider.GetRequiredService<BattleSystem>();
            system.Tick();
            log = scope.ServiceProvider.GetRequiredService<BattleLog>();
            SampleOutput.Verify(log.Events.SequenceEqual(["hit", "display 88"]),
                "Separate runtime groups share the same ECS data and scoped service");
        }
        SampleOutput.Verify(log.Events.SequenceEqual(["hit", "display 88", "combat closed", "log closed"]),
            "Behavior cleanup can still use the service first resolved during graph construction");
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
internal sealed partial class HitBehavior : BehaviorBase, IHit, IDisposable {
    [FromComponent] private ComponentRef<HitPoints> _health;
    [FromResource] private DamageAmount _amount;
    [FromService] private BattleLog _log;

    public void Hit() {
        _health.Value.Current -= _amount.Value;
        _log.Events.Add("hit");
    }
    public void Dispose() => _log?.Events.Add("combat closed");
}

[Behavior, BehaviorGroup<Display>]
internal sealed partial class ShowHealthBehavior : BehaviorBase, IShowHealth {
    [FromComponent] private ComponentRef<HitPoints> _health;
    [FromService] private BattleLog _log;
    public void Show() => _log.Events.Add($"display {_health.Value.Current}");
}

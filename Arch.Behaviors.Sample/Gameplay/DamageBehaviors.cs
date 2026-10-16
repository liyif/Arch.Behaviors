using Arch.Behaviors.Attributes;

namespace Arch.Behaviors.Sample.Gameplay;

[Behavior(AutoRegister = false)]
public sealed partial class HealthDamageableBehavior : BehaviorBase, IDamageable {
    [FromComponent] private ComponentRef<Health> _health;
    public string Layer => "health";
    public int Current => _health.Value.Current;
    public void TakeDamage(int amount) => _health.Value.Current = Math.Max(0, _health.Value.Current - amount);
}
[Behavior(AutoRegister = false)]
public sealed partial class ShieldDamageableBehavior : BehaviorBase, IDamageable {
    [FromComponent] private ComponentRef<Shield> _shield;
    public string Layer => "shield";
    public int Current => _shield.Value.Current;
    public void TakeDamage(int amount) => _shield.Value.Current = Math.Max(0, _shield.Value.Current - amount);
}

// A Many consumer applies the same hit to every healthy layer. This demonstrates
// composition, not a shield-first damage absorption algorithm.
[Behavior(AutoRegister = false)]
public sealed partial class DamageDispatcherBehavior : BehaviorBase, IDamageDispatcher {
    [FromBehavior] private IPosition _position;
    [FromBehavior] private IReadOnlyList<IDamageable> _layers;
    public IPosition Position => _position;
    public IReadOnlyList<IDamageable> Layers => _layers;
    public void Hit(int amount) {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        foreach (var layer in _layers) {
            var before = layer.Current;
            layer.TakeDamage(amount);
            Console.WriteLine($"    {layer.Layer}: {before} -> {layer.Current}");
        }
    }
}

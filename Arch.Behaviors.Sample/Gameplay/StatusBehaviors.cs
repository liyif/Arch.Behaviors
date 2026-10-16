using Arch.Behaviors.Attributes;

namespace Arch.Behaviors.Sample.Gameplay;

[Behavior(AutoRegister = false)]
public sealed partial class PoisonStatusBehavior : BehaviorBase, IStatusAction {
    [FromComponent] private ComponentRef<Poisoned> _poison;
    [FromBehavior] private IReadOnlyList<IDamageable> _damageables;
    public string Name => "poison";
    public void Apply() {
        foreach (var layer in _damageables) layer.TakeDamage(_poison.Value.DamagePerTick);
        Console.WriteLine($"    poison applied {_poison.Value.DamagePerTick} damage to {_damageables.Count} layer(s)");
    }
}
[Behavior(AutoRegister = false)]
public sealed partial class FrozenStatusBehavior : BehaviorBase, IFrozenStatus {
    [FromComponent] private ComponentRef<Frozen> _frozen;
    public string Name => "frozen";
    public int RemainingTurns => _frozen.Value.Turns;
    public void Apply() {
        _frozen.Value.Turns = Math.Max(0, _frozen.Value.Turns - 1);
        Console.WriteLine($"    frozen has {RemainingTurns} turn(s) remaining");
    }
}

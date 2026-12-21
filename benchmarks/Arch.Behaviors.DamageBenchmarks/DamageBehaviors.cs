using Arch.Behaviors.Attributes;

namespace Arch.Behaviors.DamageBenchmarks;

internal interface IDamageable : IBehavior { void TakeDamage(); }
internal interface ICalculator : IBehavior { int Calculate(in Hit hit); }
internal interface IModifier : IBehavior { int Modify(int amount); }
internal interface IShield : IBehavior { int Absorb(int amount); }
internal interface IListener : IBehavior { void OnDamage(int amount); }

[Behavior(AutoRegister = false)]
internal sealed partial class DamageBehavior : BehaviorBase, IDamageable {
    [FromComponent] private ComponentRef<Hit> _hit;
    [FromComponent] private ComponentRef<Health> _health;
    [FromBehavior] private ICalculator _calculator;
    [FromBehavior] private IModifier[] _modifiers;
    [FromBehavior] private IShield? _shield;
    [FromBehavior] private IListener[] _listeners;

    public void TakeDamage() {
        ref var hit = ref _hit.Value;
        var amount = _calculator.Calculate(in hit);
        foreach (var modifier in _modifiers) amount = modifier.Modify(amount);
        if (_shield != null) amount = _shield.Absorb(amount);
        hit.Last = amount;
        _health.Value.Current -= amount;
        foreach (var listener in _listeners) listener.OnDamage(amount);
    }
}

[Behavior(AutoRegister = false)]
internal sealed partial class StandardCalculator : BehaviorBase, ICalculator {
    public int Calculate(in Hit hit) => Rules.Calculate(in hit);
}

[Behavior(AutoRegister = false)]
internal sealed partial class BossCalculator : BehaviorBase, ICalculator {
    [FromComponent] private ComponentRef<Boss> _boss;
    public int Calculate(in Hit hit) => Rules.Limit(Rules.Calculate(in hit), in _boss.Value);
}

[Behavior(AutoRegister = false)]
internal sealed partial class ArmorBehavior : BehaviorBase, IModifier {
    [FromComponent] private ComponentRef<Armor> _armor;
    public int Modify(int amount) => Rules.Reduce(amount, in _armor.Value);
}

[Behavior(AutoRegister = false)]
internal sealed partial class ResistanceBehavior : BehaviorBase, IModifier {
    [FromComponent] private ComponentRef<Resistance> _resistance;
    public int Modify(int amount) => Rules.Resist(amount, in _resistance.Value);
}

[Behavior(AutoRegister = false)]
internal sealed partial class InvincibleBehavior : BehaviorBase, IModifier {
    [FromComponent] private ComponentRef<Invincible> _invincible;
    public int Modify(int amount) => Rules.Block(amount, in _invincible.Value);
}

[Behavior(AutoRegister = false)]
internal sealed partial class ShieldBehavior : BehaviorBase, IShield {
    [FromComponent] private ComponentRef<Shield> _shield;
    public int Absorb(int amount) => Rules.Absorb(amount, ref _shield.Value);
}

[Behavior(AutoRegister = false)]
internal sealed partial class ReflectBehavior : BehaviorBase, IListener {
    [FromComponent] private ComponentRef<Reflect> _reflect;
    public void OnDamage(int amount) => Rules.Retaliate(amount, ref _reflect.Value);
}

[Behavior(AutoRegister = false)]
internal sealed partial class RageBehavior : BehaviorBase, IListener {
    [FromComponent] private ComponentRef<Rage> _rage;
    public void OnDamage(int amount) => Rules.Enrage(amount, ref _rage.Value);
}

[Behavior(AutoRegister = false)]
internal sealed partial class StatisticsBehavior : BehaviorBase, IListener {
    [FromComponent] private ComponentRef<Statistics> _stats;
    public void OnDamage(int amount) => Rules.Record(amount, ref _stats.Value);
}

using Arch.Behaviors.Attributes;

namespace Arch.Behaviors.DamageBenchmarks;

// Keep Many heterogeneous and ordered in every variant. Only single dependencies
// can specialize, so no extra assumptions about modifier/listener counts are made.
[Behavior(AutoRegister = false)]
internal sealed partial class EmbeddedDamage<TCalculator, TShield> : BehaviorBase, IDamageable
    where TCalculator : struct, ICalculator where TShield : IShield {
    [FromComponent] private ComponentRef<Hit> _hit;
    [FromComponent] private ComponentRef<Health> _health;
    [FromBehavior] private TCalculator _calculator;
    [FromBehavior] private IModifier[] _modifiers;
    [FromBehavior] private TShield? _shield;
    [FromBehavior] private IListener[] _listeners;

    public void TakeDamage() => ValueDamage.Run(ref _hit.Value, ref _health.Value, ref _calculator,
        _modifiers, ref _shield, _listeners);
}

[Behavior(AutoRegister = false)]
internal partial struct ValueDamageRoot<TCalculator, TShield> : IDamageable
    where TCalculator : struct, ICalculator where TShield : IShield {
    [FromComponent] private ComponentRef<Hit> _hit;
    [FromComponent] private ComponentRef<Health> _health;
    [FromBehavior] private TCalculator _calculator;
    [FromBehavior] private IModifier[] _modifiers;
    [FromBehavior] private TShield? _shield;
    [FromBehavior] private IListener[] _listeners;

    public void TakeDamage() => ValueDamage.Run(ref _hit.Value, ref _health.Value, ref _calculator,
        _modifiers, ref _shield, _listeners);
}

internal static class ValueDamage {
    public static void Run<TCalculator, TShield>(ref Hit hit, ref Health health, ref TCalculator calculator,
        IModifier[] modifiers, ref TShield? shield, IListener[] listeners)
        where TCalculator : struct, ICalculator where TShield : IShield {
        var amount = calculator.Calculate(in hit);
        foreach (var modifier in modifiers) amount = modifier.Modify(amount);
        if (shield != null) amount = shield.Absorb(amount);
        hit.Last = amount;
        health.Current -= amount;
        foreach (var listener in listeners) listener.OnDamage(amount);
    }
}

[Behavior(AutoRegister = false)]
internal partial struct ValueStandardCalculator : ICalculator {
    public int Calculate(in Hit hit) => Rules.Calculate(in hit);
}

[Behavior(AutoRegister = false)]
internal partial struct ValueBossCalculator : ICalculator {
    [FromComponent] private ComponentRef<Boss> _boss;
    public int Calculate(in Hit hit) => Rules.Limit(Rules.Calculate(in hit), in _boss.Value);
}

[Behavior(AutoRegister = false)]
internal partial struct ValueArmorBehavior : IModifier {
    [FromComponent] private ComponentRef<Armor> _armor;
    public int Modify(int amount) => Rules.Reduce(amount, in _armor.Value);
}

[Behavior(AutoRegister = false)]
internal partial struct ValueResistanceBehavior : IModifier {
    [FromComponent] private ComponentRef<Resistance> _resistance;
    public int Modify(int amount) => Rules.Resist(amount, in _resistance.Value);
}

[Behavior(AutoRegister = false)]
internal partial struct ValueInvincibleBehavior : IModifier {
    [FromComponent] private ComponentRef<Invincible> _invincible;
    public int Modify(int amount) => Rules.Block(amount, in _invincible.Value);
}

[Behavior(AutoRegister = false)]
internal partial struct ValueShieldBehavior : IShield {
    [FromComponent] private ComponentRef<Shield> _shield;
    public int Absorb(int amount) => Rules.Absorb(amount, ref _shield.Value);
}

[Behavior(AutoRegister = false)]
internal partial struct ValueReflectBehavior : IListener {
    [FromComponent] private ComponentRef<Reflect> _reflect;
    public void OnDamage(int amount) => Rules.Retaliate(amount, ref _reflect.Value);
}

[Behavior(AutoRegister = false)]
internal partial struct ValueRageBehavior : IListener {
    [FromComponent] private ComponentRef<Rage> _rage;
    public void OnDamage(int amount) => Rules.Enrage(amount, ref _rage.Value);
}

[Behavior(AutoRegister = false)]
internal partial struct ValueStatisticsBehavior : IListener {
    [FromComponent] private ComponentRef<Statistics> _stats;
    public void OnDamage(int amount) => Rules.Record(amount, ref _stats.Value);
}

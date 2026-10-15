using Arch.Bean;
using Arch.Bean.Attributes;
using Arch.Core;

namespace Arch.Bean.Sample;

// ────────────────────────────────────────────────────────────────────────────
// Components: plain ECS data.
// ────────────────────────────────────────────────────────────────────────────

public struct Position         { public int X, Y; }
public struct FloatingPosition { public double X, Y; }
public struct Health           { public int Current; }
public struct Shield           { public int Current; }
public struct Poisoned         { public int DamagePerTick; }
public struct Frozen           { public int Turns; }

// ────────────────────────────────────────────────────────────────────────────
// Bean interfaces.
//
// Two of these — IPositionBean and IDamageableBean — have MULTIPLE implementations.
// That is the polymorphism the sample demonstrates:
//
//   * IPositionBean has two impls (Grid / Floating), each gated by [Require] onto a
//     different component. Per archetype exactly one survives the [Require] gate, so
//     a [Autowired] One IPositionBean resolves to whichever impl matches the entity's
//     component set. The bean consumer doesn't know which concrete type it got.
//
//   * IDamageableBean has two impls (Health / Shield) gated by [Require]. An entity
//     that carries BOTH Health and Shield has BOTH surviving; a [Autowired]
//     IReadOnlyList<IDamageableBean> (Many) returns every survivor, polymorphically.
//     A [Autowired] One IDamageableBean would be ambiguous on such an archetype
//     (two equally-specific impls, no [Priority] tiebreak) — we avoid that and use
//     Many, which is the correct shape for "any number of implementations."
// ────────────────────────────────────────────────────────────────────────────

public interface IPositionBean : IBean {
    int X { get; set; }
    int Y { get; set; }
    string CoordinateSystem { get; }
}

public interface IDamageableBean : IBean {
    string Layer { get; }
    int Current { get; }
    void TakeDamage(int amount);
}

public interface IStatusBean : IBean {
    string Name { get; }
    void Apply();
}

public interface IDamageSystemBean : IBean {
    void Hit(int amount);
}

public interface IRenderBean : IBean {
    void Render();
}

// ────────────────────────────────────────────────────────────────────────────
// IPositionBean — two impls, archetype-driven polymorphism via [Require].
// The pipeline picks the one whose required component is on the entity.
// ────────────────────────────────────────────────────────────────────────────

[Bean]
[Require(typeof(Position))]
public sealed partial class GridPositionBean : BeanBase, IPositionBean {
    [Component] private Ref<Position> _pos;

    public int X {
        get => _pos.Value.X;
        set => _pos.Value.X = value;
    }
    public int Y {
        get => _pos.Value.Y;
        set => _pos.Value.Y = value;
    }
    public string CoordinateSystem => "grid";
}

[Bean]
[Require(typeof(FloatingPosition))]
public sealed partial class FloatingPositionBean : BeanBase, IPositionBean {
    [Component] private Ref<FloatingPosition> _pos;

    public int X {
        get => (int)_pos.Value.X;
        set => _pos.Value.X = value;
    }
    public int Y {
        get => (int)_pos.Value.Y;
        set => _pos.Value.Y = value;
    }
    public string CoordinateSystem => "floating";
}

// ────────────────────────────────────────────────────────────────────────────
// IDamageableBean — two impls, polymorphic Many aggregation.
// An entity can have either, or both. A damageable-system bean autowires
// IReadOnlyList<IDamageableBean> and dispatches into every surviving layer.
// ────────────────────────────────────────────────────────────────────────────

[Bean]
[Require(typeof(Health))]
public sealed partial class HealthDamageableBean : BeanBase, IDamageableBean {
    [Component] private Ref<Health> _hp;

    public string Layer => "health";
    public int Current => _hp.Value.Current;
    public void TakeDamage(int amount) => _hp.Value.Current = Math.Max(0, _hp.Value.Current - amount);
}

[Bean]
[Require(typeof(Shield))]
public sealed partial class ShieldDamageableBean : BeanBase, IDamageableBean {
    [Component] private Ref<Shield> _sh;

    public string Layer => "shield";
    public int Current => _sh.Value.Current;
    public void TakeDamage(int amount) => _sh.Value.Current = Math.Max(0, _sh.Value.Current - amount);
}

// A system bean that applies damage across EVERY damageable layer the entity has.
// [Autowired] IReadOnlyList<IDamageableBean> is the Many cardinality: the generator
// emits `graph.GetBeanList<IDamageableBean>()`, which returns every surviving impl
// (Array.Empty<>() if none). This is the polymorphic-collection path.
[Bean]
public sealed partial class DamageSystemBean : BeanBase, IStatusBean, IDamageSystemBean {
    [Autowired] private IReadOnlyList<IDamageableBean> _layers;

    public string Name => "damage";

    public void Apply() {
        Console.Write($"    damage system: entity {Context.Entity} has {_layers.Count} damageable layer(s):");
        foreach (var layer in _layers) Console.Write($" {layer.Layer}={layer.Current}");
        Console.WriteLine();
    }

    public void Hit(int amount) {
        Console.WriteLine($"    hit for {amount}:");
        foreach (var layer in _layers) {
            var before = layer.Current;
            layer.TakeDamage(amount);
            Console.WriteLine($"      {layer.Layer}: {before} -> {layer.Current}");
        }
    }
}

// ────────────────────────────────────────────────────────────────────────────
// IStatusBean — two more impls to demonstrate [Priority] tiebreak and [Except] gate.
//
// PoisonStatusBean and FrozenStatusBean both [Require] their respective components,
// so they never compete (different archetypes). But for IRenderBean below we use
// [Priority] to disambiguate two impls that ARE both viable on the same archetype.
// ────────────────────────────────────────────────────────────────────────────

[Bean]
[Require(typeof(Poisoned))]
public sealed partial class PoisonStatusBean : BeanBase, IStatusBean {
    [Component] private Ref<Poisoned> _poison;
    [Autowired] private IReadOnlyList<IDamageableBean> _damageables;

    public string Name => "poison";

    public void Apply() {
        var dmg = _poison.Value.DamagePerTick;
        Console.WriteLine($"    poison: tick for {dmg} damage across {_damageables.Count} damageable layer(s)");
        foreach (var layer in _damageables) layer.TakeDamage(dmg);
    }
}

[Bean]
[Require(typeof(Frozen))]
public sealed partial class FrozenStatusBean : BeanBase, IStatusBean {
    [Component] private Ref<Frozen> _frozen;
    public string Name => "frozen";
    public void Apply() {
        _frozen.Value.Turns = Math.Max(0, _frozen.Value.Turns - 1);
        Console.WriteLine($"    frozen: remaining turns = {_frozen.Value.Turns}");
    }
}

// ────────────────────────────────────────────────────────────────────────────
// IRenderBean — two impls that BOTH survive on the same {Position} archetype.
// They are equally specific (same [Require]); [Priority] breaks the tie.
// The lower-priority impl still emits a visible AmbientRenderBean but is never
// selected as the unique IRenderBean — HasUniqueBeanImpl picks the higher one.
//
// Run the sample and observe that GetBean<IRenderBean>() returns DetailedRenderBean
// (priority 10), not AmbientRenderBean (priority 0). Switch the priorities and the
// other one wins.
// ────────────────────────────────────────────────────────────────────────────

[Bean]
[Require(typeof(Position))]
[Priority(0)]
public sealed partial class AmbientRenderBean : BeanBase, IRenderBean {
    [Component] private Ref<Position> _pos;
    public void Render() => Console.WriteLine($"    [ambient] at ({_pos.Value.X}, {_pos.Value.Y})");
}

[Bean]
[Require(typeof(Position))]
[Priority(10)]
public sealed partial class DetailedRenderBean : BeanBase, IRenderBean {
    [Component] private Ref<Position> _pos;
    public void Render() => Console.WriteLine($"    [detailed] at ({_pos.Value.X}, {_pos.Value.Y})");
}

// A render bean gated by [Except]: it is dropped from any archetype that has Frozen.
// On a frozen entity, RenderBean (which depends One on IRenderBean) cascades-drops.
[Bean]
[Require(typeof(FloatingPosition))]
[Except(typeof(Frozen))]
public sealed partial class FloatingRenderBean : BeanBase, IRenderBean {
    [Component] private Ref<FloatingPosition> _pos;
    public void Render() => Console.WriteLine($"    [floating] at ({_pos.Value.X:F1}, {_pos.Value.Y:F1})");
}

// ────────────────────────────────────────────────────────────────────────────
// Main.
// ────────────────────────────────────────────────────────────────────────────

internal static class Program {
    private static void Main() {
        // OnImplAmbiguity: fires when two equally-specific, equal-priority impls survive
        // for the same interface on one archetype. In this sample, IDamageableBean triggers
        // it on the player archetype (Health + Shield both survive, neither has [Priority]) —
        // that's expected and harmless for Many-cardinality consumers (GetBeanList returns
        // both). It only matters for One-cardinality [Autowired], where the cascade relies
        // on a unique provider. We log it so the reader can see where the pipeline detects it.
        using var world = World.Create();
        var beans = new Beans(world);
        beans.OnImplAmbiguity += (pool, sig, interfId) =>
            Console.WriteLine($"    [ambiguity] interface id={interfId} has no unique impl on {sig} (harmless for Many consumers)");

        // Player: grid position + health + shield. Both IDamageableBean impls survive
        // → polymorphic Many. The DetailedRenderBean wins the IRenderBean slot via [Priority].
        var player = world.Create(
            new Position { X = 5, Y = 5 },
            new Health { Current = 100 },
            new Shield { Current = 30 }
        );

        // Wraith: floating position + shield + frozen. Floating render drops because
        // of [Except(typeof(Frozen))]; only ShieldDamageableBean survives; the frozen
        // status applies each tick.
        var wraith = world.Create(
            new FloatingPosition { X = 7.5, Y = 1.0 },
            new Shield { Current = 20 },
            new Frozen { Turns = 2 }
        );

        // Cursed critter: grid position + health + poison. PoisonStatusBean autowires
        // IReadOnlyList<IDamageableBean> — only HealthDamageableBean survives here,
        // so the poison tick only damages health.
        var cursed = world.Create(
            new Position { X = 0, Y = 0 },
            new Health { Current = 50 },
            new Poisoned { DamagePerTick = 5 }
        );

        Console.WriteLine("=== Polymorphic Many: DamageSystemBean autowires IReadOnlyList<IDamageableBean> ===");
        ReportAndHit("player",  beans, player,  25);
        ReportAndHit("wraith",  beans, wraith,  10);
        ReportAndHit("cursed",  beans, cursed,   8);

        Console.WriteLine();
        Console.WriteLine("=== Archetype-driven One: IPositionBean picks Grid vs Floating per entity ===");
        ReportPosition("player", beans, player);
        ReportPosition("wraith", beans, wraith);
        ReportPosition("cursed", beans, cursed);

        Console.WriteLine();
        Console.WriteLine("=== [Priority] tiebreak: IRenderBean has two viable impls on {Position} archetypes ===");
        Console.WriteLine("    DetailedRenderBean has [Priority(10)], AmbientRenderBean has [Priority(0)] — detailed wins:");
        ReportRender("player", beans, player);
        ReportRender("cursed", beans, cursed);
        Console.WriteLine("    FloatingRenderBean is gated by [Except(typeof(Frozen))]; on the wraith archetype, it drops.");
        Console.WriteLine("    Ambient/DetailedRenderBean require Position (absent on wraith) → also drop.");
        Console.WriteLine("    No IRenderBean impl survives on the wraith:");
        ReportRender("wraith", beans, wraith);

        Console.WriteLine();
        Console.WriteLine("=== [Except] gate: FloatingPosition present but Frozen also present → FloatingRenderBean drops ===");
        Console.WriteLine("    (HasUniqueBeanImpl<IRenderBean> is false for wraith — see ReportRender output above.)");

        Console.WriteLine();
        Console.WriteLine("=== ForEach<IStatusBean> across every archetype with a unique surviving status impl ===");
        beans.ForEach<IStatusBean>(s => {
            Console.WriteLine($"  status on some entity:");
            s.Apply();
        });

        Console.WriteLine();
        Console.WriteLine("=== ForEach<IRenderBean> across every archetype with a unique surviving render impl ===");
        beans.ForEach<IRenderBean>(r => r.Render());
    }

    private static void ReportAndHit(string name, Beans beans, Entity entity, int amount) {
        using var cursor = beans.Peek(entity);
        Console.WriteLine($"  {name}:");
        var id = BeanRegistry<IDamageSystemBean>.Id;
        if (cursor.HasUniqueBeanImpl(id)) {
            var system = cursor.GetBean<IDamageSystemBean>();
            // Cast to see its layers (IStatusBean exposes Apply, IDamageSystemBean exposes Hit;
            // we want both — DamageSystemBean implements both interfaces).
            ((IStatusBean)cursor.GetBean<IDamageSystemBean>()).Apply();
            system.Hit(amount);
        }
        else {
            Console.WriteLine("    (no damage system for this archetype)");
        }
    }

    private static void ReportPosition(string name, Beans beans, Entity entity) {
        using var cursor = beans.Peek(entity);
        Console.Write($"  {name}: ");
        var id = BeanRegistry<IPositionBean>.Id;
        if (cursor.HasUniqueBeanImpl(id)) {
            var pos = cursor.GetBean<IPositionBean>();
            Console.WriteLine($"IPositionBean ({pos.CoordinateSystem}) -> ({pos.X}, {pos.Y})");
        }
        else {
            Console.WriteLine("IPositionBean -> (dropped for this archetype)");
        }
    }

    private static void ReportRender(string name, Beans beans, Entity entity) {
        using var cursor = beans.Peek(entity);
        Console.Write($"  {name}: ");
        var id = BeanRegistry<IRenderBean>.Id;
        if (cursor.HasUniqueBeanImpl(id)) {
            var implType = cursor.GetBean<IRenderBean>().GetType().Name;
            Console.WriteLine($"IRenderBean resolved to {implType}:");
            cursor.GetBean<IRenderBean>().Render();
        }
        else {
            Console.WriteLine($"IRenderBean -> (dropped for this archetype)");
        }
    }
}
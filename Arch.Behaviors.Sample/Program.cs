using Arch.Behaviors;
using Arch.Behaviors.Attributes;
using Arch.Core;

namespace Arch.Behaviors.Sample;

// ────────────────────────────────────────────────────────────────────────────
// Components: plain ECS data.
// ────────────────────────────────────────────────────────────────────────────

public struct GridPosition         { public int X, Y; }
public struct FloatingPosition { public double X, Y; }
public struct Health           { public int Current; }
public struct Shield           { public int Current; }
public struct Poisoned         { public int DamagePerTick; }
public struct Frozen           { public int Turns; }

// ────────────────────────────────────────────────────────────────────────────
// Behavior contracts.
//
// Two of these — IPosition and IDamageable — have MULTIPLE implementations.
// That is the polymorphism the sample demonstrates:
//
//   * IPosition has two impls (Grid / Floating), each gated by [RequiresComponent] onto a
//     different component. Per archetype exactly one survives the [RequiresComponent] gate, so
//     a [FromBehavior] One IPosition resolves to whichever impl matches the entity's
//     component set. The behavior consumer doesn't know which concrete type it got.
//
//   * IDamageable has two impls (Health / Shield) gated by [RequiresComponent]. An entity
//     that carries BOTH Health and Shield has BOTH surviving; a [FromBehavior]
//     IReadOnlyList<IDamageable> (Many) returns every survivor, polymorphically.
//     A [FromBehavior] One IDamageable would be ambiguous on such an archetype
//     (two equally-specific impls, no [BehaviorPriority] tiebreak) — we avoid that and use
//     Many, which is the correct shape for "any number of implementations."
// ────────────────────────────────────────────────────────────────────────────

public interface IPosition : IBehavior {
    int X { get; set; }
    int Y { get; set; }
    string CoordinateSystem { get; }
}

public interface IDamageable : IBehavior {
    string Layer { get; }
    int Current { get; }
    void TakeDamage(int amount);
}

public interface IStatusAction : IBehavior {
    string Name { get; }
    void Apply();
}

public interface IDamageDispatcher : IBehavior {
    void Hit(int amount);
}

public interface IRenderable : IBehavior {
    void Render();
}

// ────────────────────────────────────────────────────────────────────────────
// IPosition — two impls, archetype-driven polymorphism via [RequiresComponent].
// The pipeline picks the one whose required component is on the entity.
// ────────────────────────────────────────────────────────────────────────────

[Behavior]
[RequiresComponent(typeof(GridPosition))]
public sealed partial class GridPositionBehavior : BehaviorBase, IPosition {
    [FromComponent] private ComponentRef<GridPosition> _pos;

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

[Behavior]
[RequiresComponent(typeof(FloatingPosition))]
public sealed partial class FloatingPositionBehavior : BehaviorBase, IPosition {
    [FromComponent] private ComponentRef<FloatingPosition> _pos;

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
// IDamageable — two impls, polymorphic Many aggregation.
// An entity can have either, or both. A damageable-system behavior autowires
// IReadOnlyList<IDamageable> and dispatches into every surviving layer.
// ────────────────────────────────────────────────────────────────────────────

[Behavior]
[RequiresComponent(typeof(Health))]
public sealed partial class HealthDamageableBehavior : BehaviorBase, IDamageable {
    [FromComponent] private ComponentRef<Health> _hp;

    public string Layer => "health";
    public int Current => _hp.Value.Current;
    public void TakeDamage(int amount) => _hp.Value.Current = Math.Max(0, _hp.Value.Current - amount);
}

[Behavior]
[RequiresComponent(typeof(Shield))]
public sealed partial class ShieldDamageableBehavior : BehaviorBase, IDamageable {
    [FromComponent] private ComponentRef<Shield> _sh;

    public string Layer => "shield";
    public int Current => _sh.Value.Current;
    public void TakeDamage(int amount) => _sh.Value.Current = Math.Max(0, _sh.Value.Current - amount);
}

// A system behavior that applies damage across EVERY damageable layer the entity has.
// [FromBehavior] IReadOnlyList<IDamageable> is the Many cardinality: the generator
// emits `graph.GetBehaviors<IDamageable>()`, which returns every surviving impl
// (Array.Empty<>() if none). This is the polymorphic-collection path.
[Behavior]
public sealed partial class DamageDispatcherBehavior : BehaviorBase, IStatusAction, IDamageDispatcher {
    [FromBehavior] private IReadOnlyList<IDamageable> _layers;

    public string Name => "damage";

    public void Apply() {
        Console.Write($"    damage system: entity {Binding.Entity} has {_layers.Count} damageable layer(s):");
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
// IStatusAction — two more impls to demonstrate [BehaviorPriority] tiebreak and [ExcludesComponent] gate.
//
// PoisonStatusBehavior and FrozenStatusBehavior both [RequiresComponent] their respective components,
// so they never compete (different archetypes). But for IRenderable below we use
// [BehaviorPriority] to disambiguate two impls that ARE both viable on the same archetype.
// ────────────────────────────────────────────────────────────────────────────

[Behavior]
[RequiresComponent(typeof(Poisoned))]
public sealed partial class PoisonStatusBehavior : BehaviorBase, IStatusAction {
    [FromComponent] private ComponentRef<Poisoned> _poison;
    [FromBehavior] private IReadOnlyList<IDamageable> _damageables;

    public string Name => "poison";

    public void Apply() {
        var dmg = _poison.Value.DamagePerTick;
        Console.WriteLine($"    poison: tick for {dmg} damage across {_damageables.Count} damageable layer(s)");
        foreach (var layer in _damageables) layer.TakeDamage(dmg);
    }
}

[Behavior]
[RequiresComponent(typeof(Frozen))]
public sealed partial class FrozenStatusBehavior : BehaviorBase, IStatusAction {
    [FromComponent] private ComponentRef<Frozen> _frozen;
    public string Name => "frozen";
    public void Apply() {
        _frozen.Value.Turns = Math.Max(0, _frozen.Value.Turns - 1);
        Console.WriteLine($"    frozen: remaining turns = {_frozen.Value.Turns}");
    }
}

// ────────────────────────────────────────────────────────────────────────────
// IRenderable — two impls that BOTH survive on the same {GridPosition} archetype.
// They are equally specific (same [RequiresComponent]); [BehaviorPriority] breaks the tie.
// The lower-priority impl still emits a visible AmbientRenderBehavior but is never
// selected as the unique IRenderable — HasUniqueBehavior picks the higher one.
//
// Run the sample and observe that GetBehavior<IRenderable>() returns DetailedRenderBehavior
// (priority 10), not AmbientRenderBehavior (priority 0). Switch the priorities and the
// other one wins.
// ────────────────────────────────────────────────────────────────────────────

[Behavior]
[RequiresComponent(typeof(GridPosition))]
[BehaviorPriority(0)]
public sealed partial class AmbientRenderBehavior : BehaviorBase, IRenderable {
    [FromComponent] private ComponentRef<GridPosition> _pos;
    public void Render() => Console.WriteLine($"    [ambient] at ({_pos.Value.X}, {_pos.Value.Y})");
}

[Behavior]
[RequiresComponent(typeof(GridPosition))]
[BehaviorPriority(10)]
public sealed partial class DetailedRenderBehavior : BehaviorBase, IRenderable {
    [FromComponent] private ComponentRef<GridPosition> _pos;
    public void Render() => Console.WriteLine($"    [detailed] at ({_pos.Value.X}, {_pos.Value.Y})");
}

// A render behavior gated by [ExcludesComponent]: it is dropped from any archetype that has Frozen.
// On a frozen entity, this implementation is excluded by its component condition.
[Behavior]
[RequiresComponent(typeof(FloatingPosition))]
[ExcludesComponent(typeof(Frozen))]
public sealed partial class FloatingRenderBehavior : BehaviorBase, IRenderable {
    [FromComponent] private ComponentRef<FloatingPosition> _pos;
    public void Render() => Console.WriteLine($"    [floating] at ({_pos.Value.X:F1}, {_pos.Value.Y:F1})");
}

// ────────────────────────────────────────────────────────────────────────────
// Main.
// ────────────────────────────────────────────────────────────────────────────

internal static class Program {
    private static async Task Main() {
        // ResolutionAmbiguity: fires when two equally-specific, equal-priority impls survive
        // for the same interface on one archetype. In this sample, IDamageable triggers
        // it on the player archetype (Health + Shield both survive, neither has [BehaviorPriority]) —
        // that's expected and harmless for Many-cardinality consumers (GetBehaviors returns
        // both). It only matters for One-cardinality [FromBehavior], where the cascade relies
        // on a unique provider. We log it so the reader can see where the pipeline detects it.
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world);
        runtime.ResolutionAmbiguity += (pool, sig, interfId) =>
            Console.WriteLine($"    [ambiguity] interface id={interfId} has no unique impl on {sig} (harmless for Many consumers)");

        // Player: grid position + health + shield. Both IDamageable impls survive
        // → polymorphic Many. The DetailedRenderBehavior wins the IRenderable slot via [BehaviorPriority].
        var player = world.Create(
            new GridPosition { X = 5, Y = 5 },
            new Health { Current = 100 },
            new Shield { Current = 30 }
        );

        // Wraith: floating position + shield + frozen. Floating render drops because
        // of [ExcludesComponent(typeof(Frozen))]; only ShieldDamageableBehavior survives; the frozen
        // status applies each tick.
        var wraith = world.Create(
            new FloatingPosition { X = 7.5, Y = 1.0 },
            new Shield { Current = 20 },
            new Frozen { Turns = 2 }
        );

        // Cursed critter: grid position + health + poison. PoisonStatusBehavior autowires
        // IReadOnlyList<IDamageable> — only HealthDamageableBehavior survives here,
        // so the poison tick only damages health.
        var cursed = world.Create(
            new GridPosition { X = 0, Y = 0 },
            new Health { Current = 50 },
            new Poisoned { DamagePerTick = 5 }
        );

        Console.WriteLine("=== Polymorphic Many: DamageDispatcherBehavior autowires IReadOnlyList<IDamageable> ===");
        ReportAndHit("player",  runtime, player,  25);
        ReportAndHit("wraith",  runtime, wraith,  10);
        ReportAndHit("cursed",  runtime, cursed,   8);

        Console.WriteLine();
        Console.WriteLine("=== Archetype-driven One: IPosition picks Grid vs Floating per entity ===");
        ReportPosition("player", runtime, player);
        ReportPosition("wraith", runtime, wraith);
        ReportPosition("cursed", runtime, cursed);

        Console.WriteLine();
        Console.WriteLine("=== [BehaviorPriority] tiebreak: IRenderable has two viable impls on {GridPosition} archetypes ===");
        Console.WriteLine("    DetailedRenderBehavior has [BehaviorPriority(10)], AmbientRenderBehavior has [BehaviorPriority(0)] — detailed wins:");
        ReportRender("player", runtime, player);
        ReportRender("cursed", runtime, cursed);
        Console.WriteLine("    FloatingRenderBehavior is gated by [ExcludesComponent(typeof(Frozen))]; on the wraith archetype, it drops.");
        Console.WriteLine("    Ambient/DetailedRenderBehavior require GridPosition (absent on wraith) → also drop.");
        Console.WriteLine("    No IRenderable impl survives on the wraith:");
        ReportRender("wraith", runtime, wraith);

        Console.WriteLine();
        Console.WriteLine("=== [ExcludesComponent] gate: FloatingPosition present but Frozen also present → FloatingRenderBehavior drops ===");
        Console.WriteLine("    (HasUniqueBehavior<IRenderable> is false for wraith — see ReportRender output above.)");

        Console.WriteLine();
        Console.WriteLine("=== ForEach<IStatusAction> across every archetype with a unique surviving status impl ===");
        runtime.ForEach<IStatusAction>(s => {
            Console.WriteLine($"  status on some entity:");
            s.Apply();
        });

        Console.WriteLine();
        Console.WriteLine("=== ForEach<IRenderable> across every archetype with a unique surviving render impl ===");
        runtime.ForEach<IRenderable>(r => r.Render());

        ServiceInjectionDemo.Run();
        await DegradationDemo.RunAsync();
    }

    private static void ReportAndHit(string name, BehaviorRuntime runtime, Entity entity, int amount) {
        using var lease = runtime.Borrow(entity);
        Console.WriteLine($"  {name}:");
        var id = BehaviorContract<IDamageDispatcher>.Id;
        if (lease.HasUniqueBehavior(id)) {
            var system = lease.GetBehavior<IDamageDispatcher>();
            // Cast to see its layers (IStatusAction exposes Apply, IDamageDispatcher exposes Hit;
            // we want both — DamageDispatcherBehavior implements both interfaces).
            ((IStatusAction)lease.GetBehavior<IDamageDispatcher>()).Apply();
            system.Hit(amount);
        }
        else {
            Console.WriteLine("    (no damage system for this archetype)");
        }
    }

    private static void ReportPosition(string name, BehaviorRuntime runtime, Entity entity) {
        using var lease = runtime.Borrow(entity);
        Console.Write($"  {name}: ");
        var id = BehaviorContract<IPosition>.Id;
        if (lease.HasUniqueBehavior(id)) {
            var pos = lease.GetBehavior<IPosition>();
            Console.WriteLine($"IPosition ({pos.CoordinateSystem}) -> ({pos.X}, {pos.Y})");
        }
        else {
            Console.WriteLine("IPosition -> (dropped for this archetype)");
        }
    }

    private static void ReportRender(string name, BehaviorRuntime runtime, Entity entity) {
        using var lease = runtime.Borrow(entity);
        Console.Write($"  {name}: ");
        var id = BehaviorContract<IRenderable>.Id;
        if (lease.HasUniqueBehavior(id)) {
            var implType = lease.GetBehavior<IRenderable>().GetType().Name;
            Console.WriteLine($"IRenderable resolved to {implType}:");
            lease.GetBehavior<IRenderable>().Render();
        }
        else {
            Console.WriteLine($"IRenderable -> (dropped for this archetype)");
        }
    }
}

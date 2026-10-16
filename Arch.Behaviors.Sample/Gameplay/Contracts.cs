namespace Arch.Behaviors.Sample.Gameplay;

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
public interface IDamageDispatcher : IBehavior {
    IPosition Position { get; }
    IReadOnlyList<IDamageable> Layers { get; }
    void Hit(int amount);
}
public interface IStatusAction : IBehavior {
    string Name { get; }
    void Apply();
}
public interface IFrozenStatus : IStatusAction { int RemainingTurns { get; } }
public interface IRenderable : IBehavior { void Render(); }

using Arch.Behaviors.Attributes;

namespace Arch.Behaviors.Sample.Gameplay;

// FromComponent contributes an implicit component requirement. The explicit condition
// also documents the archetype choice to a reader; both use the same normalized rule.
[Behavior(AutoRegister = false), RequiresComponent(typeof(GridPosition))]
public sealed partial class GridPositionBehavior : BehaviorBase, IPosition {
    [FromComponent] private ComponentRef<GridPosition> _position;
    public int X { get => _position.Value.X; set => _position.Value.X = value; }
    public int Y { get => _position.Value.Y; set => _position.Value.Y = value; }
    public string CoordinateSystem => "grid";
}
[Behavior(AutoRegister = false), RequiresComponent(typeof(FloatingPosition))]
public sealed partial class FloatingPositionBehavior : BehaviorBase, IPosition {
    [FromComponent] private ComponentRef<FloatingPosition> _position;
    public int X { get => (int)_position.Value.X; set => _position.Value.X = value; }
    public int Y { get => (int)_position.Value.Y; set => _position.Value.Y = value; }
    public string CoordinateSystem => "floating";
}

using Arch.Behaviors.Attributes;

namespace Arch.Behaviors.Sample.Gameplay;

[Behavior(AutoRegister = false), BehaviorPriority(0)]
public sealed partial class AmbientRenderBehavior : BehaviorBase, IRenderable {
    [FromComponent] private ComponentRef<GridPosition> _position;
    public void Render() => Console.WriteLine($"    ambient render at ({_position.Value.X}, {_position.Value.Y})");
}
[Behavior(AutoRegister = false), BehaviorPriority(10)]
public sealed partial class DetailedRenderBehavior : BehaviorBase, IRenderable {
    [FromComponent] private ComponentRef<GridPosition> _position;
    public void Render() => Console.WriteLine($"    detailed render at ({_position.Value.X}, {_position.Value.Y})");
}
[Behavior(AutoRegister = false), ExcludesComponent(typeof(Frozen))]
public sealed partial class FloatingRenderBehavior : BehaviorBase, IRenderable {
    [FromComponent] private ComponentRef<FloatingPosition> _position;
    public void Render() => Console.WriteLine($"    floating render at ({_position.Value.X:F1}, {_position.Value.Y:F1})");
}

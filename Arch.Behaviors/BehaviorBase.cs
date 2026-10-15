#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public abstract class BehaviorBase : IBehavior {
    protected internal BehaviorBase(BehaviorBindingContext binding) {
        Binding = binding;
    }

    public BehaviorBindingContext Binding { get; }

    protected internal abstract void BindComponents(ref Chunk chunk);
    protected internal abstract void InjectDependencies(BehaviorGraph behaviorGraph);
}

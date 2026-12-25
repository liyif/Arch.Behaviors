#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public abstract class BehaviorBase : IBehaviorInstance {
    protected internal BehaviorBase(BehaviorBindingContext binding) {
        Binding = binding;
    }

    public BehaviorBindingContext Binding { get; }

    void IBehaviorInstance.BindComponents(ref Chunk chunk) => BindComponents(ref chunk);
    void IBehaviorInstance.ResolveExternalDependencies() => ResolveExternalDependencies();
    void IBehaviorInstance.ConnectBehaviors(BehaviorGraph graph) => ConnectBehaviors(graph);

    protected internal abstract void BindComponents(ref Chunk chunk);
    protected internal virtual void ResolveExternalDependencies() { }
    protected internal abstract void ConnectBehaviors(BehaviorGraph behaviorGraph);
}

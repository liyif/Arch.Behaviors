namespace Arch.Behaviors.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public class BehaviorPriorityAttribute(int priority) : Attribute {
    public int Priority { get; } = priority;
}

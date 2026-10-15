namespace Arch.Behaviors.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public class BehaviorPriorityAttribute(int priority) : Attribute {
    public int Priority { get; } = priority;
}

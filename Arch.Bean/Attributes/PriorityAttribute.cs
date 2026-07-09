namespace Arch.Bean.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public class PriorityAttribute(int priority) : Attribute {
    public int Priority { get; } = priority;
}
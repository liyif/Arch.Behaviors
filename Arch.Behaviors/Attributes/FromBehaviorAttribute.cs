namespace Arch.Behaviors.Attributes;

[AttributeUsage(AttributeTargets.Field)]
public sealed class FromBehaviorAttribute : Attribute {
    public bool RequireAll { get; set; }
}

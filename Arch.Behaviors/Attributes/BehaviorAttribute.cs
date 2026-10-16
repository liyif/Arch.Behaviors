namespace Arch.Behaviors.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public class BehaviorAttribute : Attribute {
    /// <summary>When false, only the descriptor is generated; registration is explicit.</summary>
    public bool AutoRegister { get; set; } = true;
}

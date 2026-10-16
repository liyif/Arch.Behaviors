namespace Arch.Behaviors.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public class BehaviorAttribute : Attribute {
    /// <summary>Disables automatic registration; all other generated members remain available.</summary>
    public bool AutoRegister { get; set; } = true;
}

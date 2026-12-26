namespace Arch.Behaviors.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public class BehaviorAttribute : Attribute {
    /// <summary>Enables automatic registration for non-generic concrete classes. Generic implementations always require a closed descriptor or proxy.</summary>
    public bool AutoRegister { get; set; } = true;
}

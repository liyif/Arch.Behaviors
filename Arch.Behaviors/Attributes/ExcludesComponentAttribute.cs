namespace Arch.Behaviors.Attributes;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class ExcludesComponentAttribute(Type type) : Attribute {
    public Type Type { get; } = type;
}

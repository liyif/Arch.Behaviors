namespace Arch.Behaviors.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
public class ExcludesComponentAttribute(Type type) : Attribute {
    public Type Type { get; } = type;
}

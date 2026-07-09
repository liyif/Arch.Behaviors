namespace Arch.Bean.Attributes;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class ExceptAttribute(Type type) : Attribute {
    public Type Type { get; } = type;
}
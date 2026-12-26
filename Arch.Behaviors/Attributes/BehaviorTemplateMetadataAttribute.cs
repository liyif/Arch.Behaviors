namespace Arch.Behaviors.Attributes;

/// <summary>Generator interoperability contract. Authors should use Behavior on inheritable partial classes.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class BehaviorTemplateMetadataAttribute : Attribute {
    public BehaviorTemplateMetadataAttribute(int schemaVersion, Type[] requiredComponents, Type[] excludedComponents,
        bool hasPriority, int priority) {
        SchemaVersion = schemaVersion;
        RequiredComponents = requiredComponents;
        ExcludedComponents = excludedComponents;
        HasPriority = hasPriority;
        Priority = priority;
    }
    public int SchemaVersion { get; }
    public Type[] RequiredComponents { get; }
    public Type[] ExcludedComponents { get; }
    public bool HasPriority { get; }
    public int Priority { get; }
}

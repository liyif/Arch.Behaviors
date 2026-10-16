#region

#endregion

namespace Arch.Behaviors;

/// <summary>Identifies an external injection failure without logging dependency values.</summary>
public sealed class BehaviorInjectionException : InvalidOperationException {
    internal BehaviorInjectionException(Type? implementation, Type? declaringType, string? field,
        DependencySource source, Type dependencyType, string stage, IEnumerable<Type> components, Exception error)
        : base($"{stage}: '{implementation}', field '{declaringType}.{field}', source {source}, requested '{dependencyType}', archetype [{string.Join(", ", components.Select(x => x.FullName))}]: {error.Message}", error) {
        ImplementationType = implementation;
        DeclaringType = declaringType;
        FieldName = field;
        InjectionSource = source;
        DependencyType = dependencyType;
        Stage = stage;
    }
    public Type? ImplementationType { get; }
    public Type? DeclaringType { get; }
    public string? FieldName { get; }
    public DependencySource InjectionSource { get; }
    public Type DependencyType { get; }
    public string Stage { get; }
}

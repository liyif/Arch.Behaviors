#region

#endregion

namespace Arch.Behaviors;

/// <summary>The source of a generated dependency declaration.</summary>
public enum DependencySource {
    Component,
    Behavior,
    Service,
    Resource
}

/// <summary>Declaration metadata for a service or resource field; it does not own the resolved object.</summary>
public sealed record ExternalDependency {
    public required Type DependencyType;
    public required string FieldName;
    public required DependencySource Source;
    public required bool IsOptional;
    public Type? DeclaringType;
}

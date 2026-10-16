#region

#endregion

namespace Arch.Behaviors;

/// <summary>
/// Declares that a behavior implementation requires a specific ECS component to be present on the entity's
/// archetype.
/// <para>
/// During <see cref="BehaviorPlanCompiler"/> every component dependency is checked against the pool's
/// signature; a missing component drops the implementation before interface resolution begins.
/// </para>
/// </summary>
public sealed record ComponentDependency {
    /// <summary>
    /// The required component type. Matched against the archetype signature by
    /// <see cref="RegisteredType.Id"/> (the byte size is irrelevant to the match).
    /// </summary>
    public required RegisteredType ComponentType;

    /// <summary>
    /// The source field name of the component binding.
    /// </summary>
    public required string FieldName;

    /// <summary>The type that declares this field, including inherited template fields.</summary>
    public Type? DeclaringType;
}

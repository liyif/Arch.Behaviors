#region

#endregion

namespace Arch.Behaviors;

/// <summary>
/// Declares that a behavior implementation depends on another behavior, referenced by its interface.
/// <para>
/// Resolved during <see cref="BehaviorPlanCompiler"/> against the interfaces still provided by surviving
/// implementations in the pool. The <see cref="Cardinality"/> governs whether the dependency is
/// mandatory and how it participates in the drop cascade.
/// </para>
/// </summary>
public sealed record BehaviorDependency {


    /// <summary>
    /// Whether this dependency requires exactly one implementation, tolerates its absence, or accepts
    /// a collection. One, RequireAll Many and specialized optional fields without nullable
    /// storage form strong dependencies.
    /// </summary>
    public required DependencyCardinality Cardinality;

    /// <summary>For Many only: all structurally eligible providers must be healthy.</summary>
    public bool RequireAll;

    /// <summary>Zero-based generic parameter bound by this field, or -1 for an interface field.</summary>
    public int ParameterIndex = -1;

    /// <summary>
    /// The behavior interface being depended upon. Its <see cref="RegisteredType.Id"/> is looked up against the
    /// pool's available implementations to determine whether the dependency can be satisfied.
    /// </summary>
    public required RegisteredType InterfaceType;

    /// <summary>
    /// The source field name used for diagnostics and generated assignment identity.
    /// It does not select a named provider.
    /// </summary>
    public required string FieldName;

    /// <summary>The type that declares this field, including inherited template fields.</summary>
    public Type? DeclaringType;
}

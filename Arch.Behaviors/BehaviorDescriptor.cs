#region

#endregion

namespace Arch.Behaviors;

/// <summary>
/// Descriptor for a single concrete behavior implementation.
/// <para>
/// One instance exists per implementation type registered with <see cref="BehaviorRuntime"/>. The descriptor
/// is inspected by <see cref="BehaviorPlanCompiler"/> when a pool is constructed for a given archetype:
/// it decides whether this implementation is viable for that archetype, which interfaces it can
/// satisfy, and — when several implementations compete for the same interface — how the winner is
/// chosen.
/// </para>
/// </summary>
public sealed record BehaviorDescriptor {
    public const int CurrentSchemaVersion = 3;

    /// <summary>Generated metadata schema. Zero denotes a legacy descriptor that must be rebuilt.</summary>
    public int SchemaVersion;

    /// <summary>External dependency declarations used for diagnostics and graph construction.</summary>
    public IReadOnlyList<ExternalDependency> ExternalDependencies = Array.Empty<ExternalDependency>();

    /// <summary>
    /// ECS components that must be present on an entity's archetype for this implementation to be
    /// usable at all.
    /// <para>
    /// During <see cref="BehaviorPlanCompiler"/> every dependency here is matched against the pool's
    /// <see cref="Signature"/> by component id. If any required component is missing from the
    /// archetype, the implementation is dropped before any further resolution takes place.
    /// </para>
    /// </summary>
    public required IReadOnlyList<ComponentDependency> ComponentDependencies;

    /// <summary>
    /// Other behaviors this implementation depends on, expressed against interfaces rather than concrete
    /// types.
    /// <para>
    /// Each dependency carries a <see cref="BehaviorDependency.Cardinality"/>. A
    /// <see cref="DependencyCardinality.One"/> dependency is mandatory: if no surviving
    /// implementation in the pool provides the required interface, this implementation is dropped,
    /// which can cascade to other implementations that depended on it.
    /// <see cref="DependencyCardinality.Optional"/> and
    /// <see cref="DependencyCardinality.Many"/> dependencies are allowed to resolve to
    /// nothing and never cause a drop.
    /// </para>
    /// </summary>
    public required IReadOnlyList<BehaviorDependency> BehaviorDependencies;

    /// <summary>
    /// Constructs an instance of this behavior from a resolved <see cref="BehaviorBindingContext"/>.
    /// <para>
    /// The context supplies the entity, its components, and the dependencies declared in
    /// <see cref="BehaviorDependencies"/>. Invoked when a behavior graph is constructed, including pool prewarming;
    /// the graph can later be rebound to different entities.
    /// </para>
    /// </summary>
    public required Func<BehaviorBindingContext, BehaviorBase> Factory;

    /// <summary>
    /// The behavior interfaces this implementation provides.
    /// <para>
    /// Each entry registers this implementation as a candidate for the corresponding interface id in
    /// the pool's sparse lookup tables (<see cref="ArchetypeBehaviorPool.SparseList"/> for the full candidate set,
    /// <see cref="ArchetypeBehaviorPool.Sparse"/> for the selected winner).
    /// </para>
    /// </summary>
    public required IReadOnlyList<RegisteredType> Contracts;

    /// <summary>
    /// Tie-breaker used during winner selection.
    /// <para>
    /// When two or more viable implementations are equally specific for the same interface (see
    /// <see cref="RequiredComponents"/> and <see cref="ExcludedComponents"/>), the one with the highest priority wins. If the
    /// top candidates also tie on priority, the resolution is ambiguous and the pool raises its
    /// ambiguity event. Higher values take precedence.
    /// </para>
    /// </summary>
    public required int Priority;

    /// <summary>
    /// ECS components that must all be present on the entity's archetype for this implementation to
    /// be considered.
    /// <para>
    /// Evaluated against the pool's signature in the initial drop pass; if any listed component is
    /// missing, the implementation is dropped. Together with <see cref="ExcludedComponents"/>, the number of
    /// declared conditions defines the implementation's specificity — a more heavily constrained
    /// implementation is preferred over a less constrained one for the same interface.
    /// </para>
    /// </summary>
    public required IReadOnlyList<RegisteredType> RequiredComponents;

    /// <summary>
    /// ECS components that must all be absent from the entity's archetype for this implementation to
    /// be considered.
    /// <para>
    /// The mirror of <see cref="RequiredComponents"/>: if any listed component is present, the implementation is
    /// dropped. These entries also count toward the implementation's specificity when selecting a
    /// winner.
    /// </para>
    /// </summary>
    public required IReadOnlyList<RegisteredType> ExcludedComponents;

    /// <summary>
    /// The concrete CLR type of this implementation. Used for identity, diagnostics, and reflection;
    /// it is not part of the resolution algorithm itself.
    /// </summary>
    public required Type Type;
}

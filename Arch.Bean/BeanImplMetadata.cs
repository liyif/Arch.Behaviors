using Arch.Bean;
using Arch.Core;

/// <summary>
/// Immutable descriptor for a single concrete bean implementation.
/// <para>
/// One instance exists per implementation type registered with <see cref="Beans"/>. The metadata
/// is inspected by <see cref="BeanPool.Build"/> when a pool is constructed for a given archetype:
/// it decides whether this implementation is viable for that archetype, which interfaces it can
/// satisfy, and — when several implementations compete for the same interface — how the winner is
/// chosen.
/// </para>
/// </summary>
public sealed record BeanImplMetadata {
    /// <summary>
    /// ECS components that must be present on an entity's archetype for this implementation to be
    /// usable at all.
    /// <para>
    /// During <see cref="BeanPool.Build"/> every dependency here is matched against the pool's
    /// <see cref="Signature"/> by component id. If any required component is missing from the
    /// archetype, the implementation is dropped before any further resolution takes place.
    /// </para>
    /// </summary>
    public required IReadOnlyList<BeanComponentDependency> ComponentDependencies;

    /// <summary>
    /// Other beans this implementation depends on, expressed against interfaces rather than concrete
    /// types.
    /// <para>
    /// Each dependency carries a <see cref="BeanDependency.Cardinality"/>. A
    /// <see cref="BeanDependency.CardinalityEnum.One"/> dependency is mandatory: if no surviving
    /// implementation in the pool provides the required interface, this implementation is dropped,
    /// which can cascade to other implementations that depended on it.
    /// <see cref="BeanDependency.CardinalityEnum.Optional"/> and
    /// <see cref="BeanDependency.CardinalityEnum.Many"/> dependencies are allowed to resolve to
    /// nothing and never cause a drop.
    /// </para>
    /// </summary>
    public required IReadOnlyList<BeanDependency> Dependencies;

    /// <summary>
    /// Constructs an instance of this bean from a resolved <see cref="BeanContext"/>.
    /// <para>
    /// The context supplies the entity, its components, and the dependencies declared in
    /// <see cref="Dependencies"/>. Invoked when a bean graph is materialized for an entity, not
    /// during pool construction.
    /// </para>
    /// </summary>
    public required Func<BeanContext, BeanBase> Factory;

    /// <summary>
    /// The bean interfaces this implementation provides.
    /// <para>
    /// Each entry registers this implementation as a candidate for the corresponding interface id in
    /// the pool's sparse lookup tables (<see cref="BeanPool.SparseList"/> for the full candidate set,
    /// <see cref="BeanPool.Sparse"/> for the selected winner).
    /// </para>
    /// </summary>
    public required IReadOnlyList<TypeId> ImplementedInterfaces;

    /// <summary>
    /// Tie-breaker used during winner selection.
    /// <para>
    /// When two or more viable implementations are equally specific for the same interface (see
    /// <see cref="Require"/> and <see cref="Except"/>), the one with the highest priority wins. If the
    /// top candidates also tie on priority, the resolution is ambiguous and the pool raises its
    /// ambiguity event. Higher values take precedence.
    /// </para>
    /// </summary>
    public required int Priority;

    /// <summary>
    /// Conditions that must all be present for this implementation to be considered.
    /// <para>
    /// Each entry names either an ECS component (matched against the archetype signature) or a bean
    /// interface (matched against the implementations still available in the pool). Every listed
    /// condition must hold; otherwise the implementation is dropped. Together with <see cref="Except"/>,
    /// the number of declared conditions also defines the implementation's specificity — a more
    /// heavily constrained implementation is preferred over a less constrained one for the same
    /// interface.
    /// </para>
    /// </summary>
    public required IReadOnlyList<TypeId> Require;

    /// <summary>
    /// Conditions that must all be absent for this implementation to be considered.
    /// <para>
    /// The mirror of <see cref="Require"/>: each entry names a component or bean interface that must
    /// <em>not</em> be present. If any listed type is present, the implementation is dropped. These
    /// entries also count toward the implementation's specificity when selecting a winner.
    /// </para>
    /// </summary>
    public required IReadOnlyList<TypeId> Except;

    /// <summary>
    /// The concrete CLR type of this implementation. Used for identity, diagnostics, and reflection;
    /// it is not part of the resolution algorithm itself.
    /// </summary>
    public required Type Type;
}

/// <summary>
/// A lightweight, comparable handle for a registered type, pairing the CLR <see cref="Type"/> with a
/// small integer <see cref="Id"/>.
/// <para>
/// The integer id is what the resolution machinery actually uses: it indexes the pool's sparse tables
/// (<see cref="BeanPool.Sparse"/>, <see cref="BeanPool.SparseList"/>, <see cref="BeanPool.SparseUnique"/>)
/// and drives component matching against an archetype signature. Ids come from the appropriate registry
/// depending on whether the type denotes a bean interface or an ECS component. Because bean ids and
/// component ids can share the same integer space, code that resolves a <see cref="TypeId"/> to a
/// presence check keys off the <see cref="Type"/> (e.g. whether it implements <c>IBean</c>) to decide
/// which registry the id belongs to.
/// </para>
/// </summary>
public sealed record TypeId {
    /// <summary>
    /// The registry-assigned integer identifier for <see cref="Type"/>. Used directly as an index and
    /// comparison key throughout resolution; it is not globally unique across the bean and component
    /// registries on its own.
    /// </summary>
    public required int Id;

    /// <summary>
    /// The CLR type this handle refers to — either a bean interface or an ECS component type. Retained
    /// for diagnostics and for disambiguating which registry <see cref="Id"/> was drawn from.
    /// </summary>
    public required Type Type;

    /// <summary>
    /// Creates a <see cref="TypeId"/> for a bean interface, taking the id from the bean registry for
    /// <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The bean interface type.</typeparam>
    public static TypeId FromBean<T>() where T : IBean {
        return new TypeId { Type = typeof(T), Id = BeanRegistry<T>.Id };
    }

    /// <summary>
    /// Creates a <see cref="TypeId"/> for an ECS component, taking the id from the component registry
    /// for <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    public static TypeId FromComponent<T>() {
        return new TypeId { Type = typeof(T), Id = Component<T>.ComponentType.Id };
    }
}

/// <summary>
/// Declares that a bean implementation depends on another bean, referenced by its interface.
/// <para>
/// Resolved during <see cref="BeanPool.Build"/> against the interfaces still provided by surviving
/// implementations in the pool. The <see cref="Cardinality"/> governs whether the dependency is
/// mandatory and how it participates in the drop cascade.
/// </para>
/// </summary>
public sealed record BeanDependency {
    /// <summary>
    /// How many implementations of <see cref="InterfaceType"/> a dependency expects.
    /// </summary>
    public enum CardinalityEnum {
        /// <summary>
        /// Exactly one implementation is required. If none is available in the pool, the dependent
        /// implementation is dropped, which may cascade to further implementations.
        /// </summary>
        One,

        /// <summary>
        /// Zero or one implementation. May resolve to nothing without dropping the dependent.
        /// </summary>
        Optional,

        /// <summary>
        /// Any number of implementations, including zero. Never causes the dependent to be dropped.
        /// </summary>
        Many
    }

    /// <summary>
    /// Whether this dependency requires exactly one implementation, tolerates its absence, or accepts
    /// a collection. Only <see cref="CardinalityEnum.One"/> can force the dependent implementation to
    /// be dropped when unsatisfied.
    /// </summary>
    public required CardinalityEnum Cardinality;

    /// <summary>
    /// The bean interface being depended upon. Its <see cref="TypeId.Id"/> is looked up against the
    /// pool's available implementations to determine whether the dependency can be satisfied.
    /// </summary>
    public required TypeId InterfaceType;

    /// <summary>
    /// A discriminator for this dependency, used to distinguish multiple dependencies on the same
    /// interface (for example, two collaborators of the same type serving different roles) when the
    /// bean is constructed.
    /// </summary>
    public required string Key;
}

/// <summary>
/// Declares that a bean implementation requires a specific ECS component to be present on the entity's
/// archetype.
/// <para>
/// During <see cref="BeanPool.Build"/> every component dependency is checked against the pool's
/// signature; a missing component drops the implementation before interface resolution begins.
/// </para>
/// </summary>
public sealed record BeanComponentDependency {
    /// <summary>
    /// The required component type. Matched against the archetype signature by
    /// <see cref="TypeId.Id"/> (the byte size is irrelevant to the match).
    /// </summary>
    public required TypeId ComponentType;

    /// <summary>
    /// A discriminator for this component dependency, used to distinguish multiple dependencies on the
    /// same component type when the bean is constructed.
    /// </summary>
    public required string Key;
}
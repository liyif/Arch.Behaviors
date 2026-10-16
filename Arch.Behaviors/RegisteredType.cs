#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

/// <summary>
/// A lightweight, comparable handle for a registered type, pairing the CLR <see cref="Type"/> with a
/// small integer <see cref="Id"/>.
/// <para>
/// The integer id is what the resolution machinery actually uses: it indexes the pool's sparse tables
/// (<see cref="ArchetypeBehaviorPool.Sparse"/>, <see cref="ArchetypeBehaviorPool.SparseList"/>, <see cref="ArchetypeBehaviorPool.SparseUnique"/>)
/// and drives component matching against an archetype signature. Ids come from the appropriate registry
/// depending on whether the type denotes a behavior interface or an ECS component. Because behavior ids and
/// component ids can share the same integer space, code that resolves a <see cref="RegisteredType"/> to a
/// presence check keys off the <see cref="Type"/> (e.g. whether it implements <c>IBehavior</c>) to decide
/// which registry the id belongs to.
/// </para>
/// </summary>
public sealed record RegisteredType {
    /// <summary>
    /// The registry-assigned integer identifier for <see cref="Type"/>. Used directly as an index and
    /// comparison key throughout resolution; it is not globally unique across the behavior and component
    /// registries on its own.
    /// </summary>
    public required int Id;

    /// <summary>
    /// The CLR type this handle refers to — either a behavior interface or an ECS component type. Retained
    /// for diagnostics and for disambiguating which registry <see cref="Id"/> was drawn from.
    /// </summary>
    public required Type Type;

    /// <summary>Generated strongly typed, read-only collection construction; no member reflection.</summary>
    public Func<IBehavior[], object>? CollectionFactory;

    /// <summary>
    /// Creates a <see cref="RegisteredType"/> for a behavior interface, taking the id from the behavior registry for
    /// <typeparamref name="TContract"/>.
    /// </summary>
    /// <typeparam name="TContract">The behavior interface type.</typeparam>
    public static RegisteredType FromContract<TContract>() where TContract : IBehavior {
        return new RegisteredType { Type = typeof(TContract), Id = BehaviorContract<TContract>.Id,
            CollectionFactory = BehaviorContract<TContract>.CollectionFactory };
    }

    /// <summary>
    /// Creates a <see cref="RegisteredType"/> for an ECS component, taking the id from the component registry
    /// for <typeparamref name="TComponent"/>.
    /// </summary>
    /// <typeparam name="TComponent">The component type.</typeparam>
    public static RegisteredType FromComponent<TComponent>() {
        return new RegisteredType { Type = typeof(TComponent), Id = Component<TComponent>.ComponentType.Id };
    }
}

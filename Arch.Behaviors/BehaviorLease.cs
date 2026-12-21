#region

using System.Runtime.CompilerServices;
using Arch.Core;

#endregion

namespace Arch.Behaviors;

/// <summary>Borrows a graph until disposed. Copies share the same borrow.</summary>
/// <remarks>
/// Return each borrow exactly once. After any copy is disposed, no copy may be used or disposed again.
/// Access requires a non-default, active lease; lifetime validity is the caller's responsibility.
/// </remarks>
public ref struct BehaviorLease : IDisposable {
    internal ArchetypeBehaviorPool Pool { get; }
    internal BehaviorGraph Graph { readonly get; private set; }

    internal BehaviorLease(ArchetypeBehaviorPool pool, BehaviorGraph graph) {
        Pool = pool;
        Graph = graph;
        graph.BeginLease();
    }

    public void Dispose() {
        var graph = Graph;
        if (graph is null) return;
        graph.EndLease();
        Pool.Buffer.Enqueue(graph);
        Graph = null!;
    }

    public readonly BehaviorAssemblyReport Report => Graph.Report;
    public readonly BehaviorAvailability GetBehaviorStatus(int contractId) => Graph.GetBehaviorStatus(contractId);
    public readonly BehaviorAvailability GetBehaviorStatus<TContract>() where TContract : IBehavior => Graph.GetBehaviorStatus<TContract>();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly bool HasUniqueBehavior(int contractId) {
        return Graph.HasUniqueBehavior(contractId);
    }

    public readonly bool HasUniqueBehavior<TContract>() where TContract : IBehavior => HasUniqueBehavior(BehaviorContract<TContract>.Id);

    public readonly TContract? TryGetBehavior<TContract>() where TContract : IBehavior => Graph.TryGetBehavior<TContract>();

    public readonly bool TryGetBehavior<TContract>([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out TContract? behavior)
        where TContract : class, IBehavior {
        behavior = Graph.TryGetBehavior<TContract>();
        return behavior is not null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly IBehavior GetBehavior(int contractId) {
        return Graph.GetBehavior(contractId);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly TContract GetBehavior<TContract>() where TContract : IBehavior {
        return Graph.GetBehavior<TContract>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly IReadOnlyList<IBehavior> GetBehaviors(int contractId) {
        return Graph.GetBehaviors(contractId);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly IReadOnlyList<TContract> GetBehaviors<TContract>() where TContract : IBehavior {
        return Graph.GetBehaviors<TContract>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly BehaviorLease BindChunk(int chunkIndex) {
        Graph.BindChunk(chunkIndex);
        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly BehaviorLease MoveToIndex(int entityIndex) {
        Graph.MoveToIndex(entityIndex);
        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly BehaviorLease MoveTo(Entity entity) {
        Graph.MoveTo(entity);
        return this;
    }
}

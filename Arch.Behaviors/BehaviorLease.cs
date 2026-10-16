#region

using System.Runtime.CompilerServices;
using Arch.Core;

#endregion

namespace Arch.Behaviors;

public ref struct BehaviorLease : IDisposable {
    private readonly ulong _generation;

    internal ArchetypeBehaviorPool Pool { get; }
    internal BehaviorGraph Graph { get; }

    internal BehaviorLease(ArchetypeBehaviorPool pool, BehaviorGraph graph) {
        Pool = pool;
        Graph = graph;
        _generation = graph.BeginLease();
    }

    public void Dispose() {
        if (Graph is not null && Graph.TryEndLease(_generation)) Pool.Buffer.Enqueue(Graph);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private readonly BehaviorGraph GetActiveGraph() {
        if (Graph is null || !Graph.IsLeaseActive(_generation))
            throw new ObjectDisposedException(nameof(BehaviorLease));
        return Graph;
    }

    public BehaviorAssemblyReport Report => GetActiveGraph().Report;
    public BehaviorAvailability GetBehaviorStatus(int contractId) => GetActiveGraph().GetBehaviorStatus(contractId);
    public BehaviorAvailability GetBehaviorStatus<TContract>() where TContract : IBehavior => GetActiveGraph().GetBehaviorStatus<TContract>();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasUniqueBehavior(int contractId) {
        return GetActiveGraph().HasUniqueBehavior(contractId);
    }

    public bool HasUniqueBehavior<TContract>() where TContract : IBehavior => HasUniqueBehavior(BehaviorContract<TContract>.Id);

    public TContract? TryGetBehavior<TContract>() where TContract : IBehavior => GetActiveGraph().TryGetBehavior<TContract>();

    public bool TryGetBehavior<TContract>([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out TContract? behavior)
        where TContract : class, IBehavior {
        behavior = GetActiveGraph().TryGetBehavior<TContract>();
        return behavior is not null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBehavior GetBehavior(int contractId) {
        return GetActiveGraph().GetBehavior(contractId);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TContract GetBehavior<TContract>() where TContract : IBehavior {
        return GetActiveGraph().GetBehavior<TContract>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<IBehavior> GetBehaviors(int contractId) {
        return GetActiveGraph().GetBehaviors(contractId);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<TContract> GetBehaviors<TContract>() where TContract : IBehavior {
        return GetActiveGraph().GetBehaviors<TContract>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BehaviorLease BindChunk(int chunkIndex) {
        GetActiveGraph().BindChunk(chunkIndex);
        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BehaviorLease MoveToIndex(int entityIndex) {
        GetActiveGraph().MoveToIndex(entityIndex);
        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BehaviorLease MoveTo(Entity entity) {
        GetActiveGraph().MoveTo(entity);
        return this;
    }
}

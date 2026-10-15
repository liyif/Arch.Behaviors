#region

using System.Runtime.CompilerServices;
using Arch.Core;

#endregion

namespace Arch.Behaviors;

public ref struct BehaviorLease : IDisposable {
    internal ArchetypeBehaviorPool Pool { get; }
    internal BehaviorGraph Graph { get; }

    internal BehaviorLease(ArchetypeBehaviorPool pool, BehaviorGraph graph) {
        Pool = pool;
        Graph = graph;
    }

    public void Dispose() {
        Pool.Buffer.Enqueue(Graph);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasUniqueBehavior(int contractId) {
        return Graph.HasUniqueBehavior(contractId);
    }

    // Aligned with Arch's design: no security checks are performed here.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBehavior GetBehavior(int contractId) {
        return Graph.GetBehavior(contractId);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TContract GetBehavior<TContract>() where TContract : IBehavior {
        return Graph.GetBehavior<TContract>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<IBehavior> GetBehaviors(int contractId) {
        return Graph.GetBehaviors(contractId);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<TContract> GetBehaviors<TContract>() where TContract : IBehavior {
        return Graph.GetBehaviors<TContract>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BehaviorLease BindChunk(int chunkIndex) {
        Graph.BindChunk(chunkIndex);
        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BehaviorLease MoveToIndex(int entityIndex) {
        Graph.MoveToIndex(entityIndex);
        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BehaviorLease MoveTo(Entity entity) {
        Graph.MoveTo(entity);
        return this;
    }
}

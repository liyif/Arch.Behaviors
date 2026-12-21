#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public partial class BehaviorRuntime {
    public BehaviorLease Borrow<TContract>(Archetype archetype) where TContract : IBehavior {
        if (TryBorrow<TContract>(archetype, out var lease, out var reason)) return lease;
        throw new InvalidOperationException($"Cannot borrow '{typeof(TContract)}': {reason}.");
    }
    public BehaviorLease Borrow<TContract>(Entity entity) where TContract : IBehavior {
        if (TryBorrow<TContract>(entity, out var lease, out var reason)) return lease;
        throw new InvalidOperationException($"Cannot borrow '{typeof(TContract)}': {reason}.");
    }
    public bool TryBorrow<TContract>(Entity entity, out BehaviorLease lease, out BehaviorBorrowFailure reason) where TContract : IBehavior {
        EnsureAvailable();
        ValidateEntity(World, entity);
        if (!TryBorrow<TContract>(World.GetEntityData(entity).Archetype, out lease, out reason)) return false;
        try { lease.MoveTo(entity); return true; }
        catch { lease.Dispose(); lease = default; throw; }
    }
    public bool TryBorrow<TContract>(Archetype archetype, out BehaviorLease lease, out BehaviorBorrowFailure reason) where TContract : IBehavior {
        var plan = GetResolutionPlan(archetype);
        return TryBorrow(archetype, plan, BehaviorContract<TContract>.Id, out lease, out reason);
    }

    private bool TryBorrow(Archetype archetype, BehaviorResolutionPlan plan, int id,
        out BehaviorLease lease, out BehaviorBorrowFailure reason) {
        lease = default;
        if ((uint)id >= (uint)plan.Sparse.Length || plan.Sparse[id] < 0) { reason = BehaviorBorrowFailure.Missing; return false; }
        if (!plan.SparseUnique[id]) { reason = BehaviorBorrowFailure.Ambiguous; return false; }
        var pool = GetPool(archetype, plan);
        if (pool.Buffer.TryPeek(out var first) && first.GetBehaviorStatus(id) == BehaviorAvailability.Ready) {
            pool.Buffer.Dequeue();
            reason = BehaviorBorrowFailure.None;
            lease = new BehaviorLease(pool, first);
            return true;
        }
        BehaviorGraph? selected = null;
        var count = pool.Buffer.Count;
        for (var i = 0; i < count; i++) {
            var graph = pool.Buffer.Dequeue();
            if (selected is null && graph.GetBehaviorStatus(id) == BehaviorAvailability.Ready) selected = graph;
            else pool.Buffer.Enqueue(graph);
        }
        if (selected is not null) {
            reason = BehaviorBorrowFailure.None;
            lease = new BehaviorLease(pool, selected);
            return true;
        }
        if (count != 0) {
            reason = pool.HasReadyGraph(id)
                ? BehaviorBorrowFailure.Busy : BehaviorBorrowFailure.Unavailable;
            return false;
        }
        if (pool.RequiresAsyncPreparation) {
            reason = pool.HasReadyGraph(id) ? BehaviorBorrowFailure.Busy : BehaviorBorrowFailure.AsyncPreparationRequired;
            return false;
        }
        lease = Rent(pool);
        if (lease.GetBehaviorStatus(id) == BehaviorAvailability.Ready) { reason = BehaviorBorrowFailure.None; return true; }
        lease.Dispose(); lease = default;
        reason = pool.HasReadyGraph(id)
            ? BehaviorBorrowFailure.Busy : BehaviorBorrowFailure.Unavailable;
        return false;
    }
}

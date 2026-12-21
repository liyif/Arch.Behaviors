#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public partial class BehaviorRuntime {
    private bool _operationInProgress;
    private bool _disposed;
    private readonly HashSet<BehaviorBase> _ownedBehaviors = new(ReferenceEqualityComparer.Instance);
    public int ActiveLeaseCount { get; private set; }
    public bool IsDisposed => _disposed;

    internal void EnsureAvailable() {
        if (_disposed) throw new ObjectDisposedException(nameof(BehaviorRuntime));
        if (_operationInProgress) throw new InvalidOperationException("Cannot reenter or concurrently mutate this runtime during graph construction, preparation or cleanup.");
    }
    internal bool TakeOwnership(BehaviorBase behavior) => _ownedBehaviors.Add(behavior);
    internal void ReleaseOwnership(BehaviorBase behavior) => _ownedBehaviors.Remove(behavior);
    internal void LeaseStarted() => ActiveLeaseCount++;
    internal void LeaseEnded() => ActiveLeaseCount--;

    public ArchetypeBehaviorPool GetPool(Archetype archetype) => GetPool(archetype, GetResolutionPlan(archetype));

    private ArchetypeBehaviorPool GetPool(Archetype archetype, BehaviorResolutionPlan plan) {
        if (Pools.TryGetValue(archetype, out var pool)) return pool;
        _operationInProgress = true;
        try {
            pool = new ArchetypeBehaviorPool(this, archetype, plan);
            if (!pool.RequiresAsyncPreparation) Fill(pool, InitialPoolSize);
            Pools.Add(archetype, pool);
            NotifyPool(pool, createdPool: true);
            return pool;
        }
        finally { _operationInProgress = false; }
    }

    internal BehaviorLease Rent(ArchetypeBehaviorPool pool) {
        EnsureAvailable();
        ValidateArchetype(pool.Archetype);
        if (pool.Buffer.TryDequeue(out var graph)) return new BehaviorLease(pool, graph);
        if (pool.RequiresAsyncPreparation)
            throw new InvalidOperationException("This pool requires PrepareAsync before borrowing or after exhaustion.");
        _operationInProgress = true;
        try {
            graph = BehaviorGraph.Create(pool);
            pool.Graphs.Add(graph);
            pool.Buffer.Enqueue(graph);
            NotifyPool(pool, exhausted: true);
        }
        finally { _operationInProgress = false; }
        return new BehaviorLease(pool, pool.Buffer.Dequeue());
    }

    /// <summary>Tops up idle graphs. Node failures produce reports; infrastructure failures roll back the new batch.</summary>
    public BehaviorPreparationReport Prepare(Archetype archetype, int count) {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        var plan = GetResolutionPlan(archetype);
        _operationInProgress = true;
        try {
            var existing = Pools.TryGetValue(archetype, out var pool);
            pool ??= new ArchetypeBehaviorPool(this, archetype, plan);
            if (pool.RequiresAsyncPreparation && pool.AvailableCount < count)
                throw new InvalidOperationException("This pool requires PrepareAsync for async-only behavior cleanup.");
            var created = Fill(pool, count);
            if (!existing) Pools.Add(archetype, pool);
            var notifications = NotifyPool(pool, createdPool: !existing);
            return new BehaviorPreparationReport(plan.Report, created, pool.Buffer.Select(x => x.Report), notifications);
        }
        finally { _operationInProgress = false; }
    }

    public async ValueTask<BehaviorPreparationReport> PrepareAsync(Archetype archetype, int count, CancellationToken cancellationToken = default) {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        var plan = GetResolutionPlan(archetype);
        _operationInProgress = true;
        try {
            var existing = Pools.TryGetValue(archetype, out var pool);
            pool ??= new ArchetypeBehaviorPool(this, archetype, plan);
            var created = new List<BehaviorGraph>();
            try {
                cancellationToken.ThrowIfCancellationRequested();
                while (pool.AvailableCount + created.Count < count) {
                    created.Add(await BehaviorGraph.CreateAsync(pool).ConfigureAwait(false));
                    cancellationToken.ThrowIfCancellationRequested();
                }
            }
            catch (Exception error) {
                var failures = new List<Exception>();
                foreach (var graph in created.AsEnumerable().Reverse()) failures.AddRange(await graph.DestroyAsync().ConfigureAwait(false));
                BehaviorGraph.RethrowWithCleanup(error, failures);
                throw;
            }
            Publish(pool, created);
            if (!existing) Pools.Add(archetype, pool);
            var notifications = NotifyPool(pool, createdPool: !existing);
            return new BehaviorPreparationReport(plan.Report, created.Count, pool.Buffer.Select(x => x.Report), notifications);
        }
        finally { _operationInProgress = false; }
    }

    private static void Publish(ArchetypeBehaviorPool pool, List<BehaviorGraph> created) {
        foreach (var graph in created) { pool.Graphs.Add(graph); pool.Buffer.Enqueue(graph); }
    }

    private static int Fill(ArchetypeBehaviorPool pool, int count) {
        var created = new List<BehaviorGraph>();
        try {
            while (pool.AvailableCount + created.Count < count) created.Add(BehaviorGraph.Create(pool));
        }
        catch (Exception error) {
            var failures = new List<Exception>();
            foreach (var graph in created.AsEnumerable().Reverse()) failures.AddRange(graph.Destroy());
            BehaviorGraph.RethrowWithCleanup(error, failures);
            throw;
        }
        Publish(pool, created);
        return created.Count;
    }

    /// <summary>Check shutdown preconditions without closing any graphs. Useful for owners of multiple runtimes.</summary>
    public void EnsureCanDispose(bool asynchronous = false) {
        if (_operationInProgress) throw new InvalidOperationException("Cannot reenter runtime cleanup.");
        if (_disposed) return;
        if (ActiveLeaseCount != 0)
            throw new InvalidOperationException($"Return all {ActiveLeaseCount} active behavior leases before closing the runtime.");
        if (!asynchronous && Pools.Values.Any(pool => pool.Graphs.Any(graph => graph.RequiresAsyncCleanup)))
            throw new InvalidOperationException("Runtime owns async-only behaviors. Use DisposeAsync.");
    }

    private bool BeginClose(bool asynchronous) {
        EnsureCanDispose(asynchronous);
        if (_disposed) return false;
        _operationInProgress = true;
        _disposed = true;
        return true;
    }

    public void Dispose() {
        if (!BeginClose(false)) return;
        var failures = new List<Exception>();
        try {
            foreach (var pool in Pools.Values)
                for (var i = pool.Graphs.Count - 1; i >= 0; i--) failures.AddRange(pool.Graphs[i].Destroy());
        }
        finally { EndClose(); }
        if (failures.Count != 0) throw new AggregateException("Behavior cleanup failed.", failures);
    }

    public async ValueTask DisposeAsync() {
        if (!BeginClose(true)) return;
        var failures = new List<Exception>();
        try {
            foreach (var pool in Pools.Values)
                for (var i = pool.Graphs.Count - 1; i >= 0; i--)
                    failures.AddRange(await pool.Graphs[i].DestroyAsync().ConfigureAwait(false));
        }
        finally { EndClose(); }
        if (failures.Count != 0) throw new AggregateException("Behavior cleanup failed.", failures);
    }

    private void EndClose() {
        foreach (var pool in Pools.Values) { pool.Buffer.Clear(); pool.Graphs.Clear(); }
        Pools.Clear();
        _plans.Clear();
        _ownedBehaviors.Clear();
        _operationInProgress = false;
    }
}

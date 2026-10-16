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

    public ArchetypeBehaviorPool GetPool(Archetype archetype) {
        var plan = GetResolutionPlan(archetype); // also validates ownership on cache hits
        if (Pools.TryGetValue(archetype, out var pool)) return pool;
        _operationInProgress = true;
        try {
            pool = new ArchetypeBehaviorPool(this, archetype, plan);
            if (!pool.RequiresAsyncPreparation) Fill(pool, InitialPoolSize);
            Pools.Add(archetype, pool);
            return pool;
        }
        finally { _operationInProgress = false; }
    }

    internal BehaviorLease Rent(ArchetypeBehaviorPool pool) {
        EnsureAvailable();
        ValidateArchetype(pool.Archetype);
        if (pool.Buffer.TryDequeue(out var graph)) return new BehaviorLease(pool, graph);
        if (pool.RequiresAsyncPreparation)
            throw new InvalidOperationException("This pool owns async-only behaviors. Call PrepareAsync before borrowing or after exhaustion.");
        _operationInProgress = true;
        try {
            RaisePoolExhausted(pool);
            graph = BehaviorGraph.Create(pool);
            pool.Graphs.Add(graph);
        }
        finally { _operationInProgress = false; }
        return new BehaviorLease(pool, graph);
    }

    /// <summary>Ensures at least count available graphs; zero validates the plan without activating services.</summary>
    public void Prepare(Archetype archetype, int count) {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        var plan = GetResolutionPlan(archetype);
        _operationInProgress = true;
        try {
            var existing = Pools.TryGetValue(archetype, out var pool);
            pool ??= new ArchetypeBehaviorPool(this, archetype, plan);
            if (pool.RequiresAsyncPreparation && pool.AvailableCount < count)
                throw new InvalidOperationException("This pool requires PrepareAsync for async-only behavior cleanup.");
            Fill(pool, count);
            if (!existing) Pools.Add(archetype, pool);
        }
        finally { _operationInProgress = false; }
    }

    public async ValueTask PrepareAsync(Archetype archetype, int count) {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        var plan = GetResolutionPlan(archetype);
        _operationInProgress = true;
        var created = new List<BehaviorGraph>();
        try {
            var existing = Pools.TryGetValue(archetype, out var pool);
            pool ??= new ArchetypeBehaviorPool(this, archetype, plan);
            while (pool.AvailableCount + created.Count < count)
                created.Add(await BehaviorGraph.CreateAsync(pool).ConfigureAwait(false));
            Publish(pool, created);
            if (!existing) Pools.Add(archetype, pool);
        }
        catch (Exception error) {
            var failures = new List<Exception>();
            for (var i = created.Count - 1; i >= 0; i--)
                failures.AddRange(await created[i].DestroyAsync().ConfigureAwait(false));
            if (failures.Count != 0) throw new AggregateException(new[] { error }.Concat(failures));
            throw;
        }
        finally { _operationInProgress = false; }
    }

    private static void Publish(ArchetypeBehaviorPool pool, List<BehaviorGraph> created) {
        foreach (var graph in created) { pool.Graphs.Add(graph); pool.Buffer.Enqueue(graph); }
    }

    private static void Fill(ArchetypeBehaviorPool pool, int count) {
        var created = new List<BehaviorGraph>();
        try {
            while (pool.AvailableCount + created.Count < count) created.Add(BehaviorGraph.Create(pool));
        }
        catch (Exception error) {
            var failures = new List<Exception>();
            for (var i = created.Count - 1; i >= 0; i--) failures.AddRange(created[i].Destroy());
            if (failures.Count != 0) throw new AggregateException(new[] { error }.Concat(failures));
            throw;
        }
        Publish(pool, created);
    }

    private bool BeginClose(bool asynchronous) {
        if (_operationInProgress) throw new InvalidOperationException("Cannot reenter runtime cleanup.");
        if (_disposed) return false;
        EnsureAvailable();
        if (ActiveLeaseCount != 0)
            throw new InvalidOperationException($"Return all {ActiveLeaseCount} active behavior leases before closing the runtime.");
        if (!asynchronous && Pools.Values.Any(pool => pool.Graphs.Count != 0 && pool.RequiresAsyncPreparation))
            throw new InvalidOperationException("Runtime owns async-only behaviors. Use DisposeAsync.");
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

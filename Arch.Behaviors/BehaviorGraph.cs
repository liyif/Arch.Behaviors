#region

using System.Runtime.CompilerServices;
using Arch.Core;

#endregion

namespace Arch.Behaviors;

public class BehaviorGraph {
    private ulong _leaseGeneration;
    private bool _isLeased;

    internal Type? ConstructingImplementation { get; private set; }
    private int _createdCount;
    private bool _canQuery;
    private bool _destroyed;

    private BehaviorGraph(ArchetypeBehaviorPool pool) {
        Pool = pool;
        Binding = new BehaviorBindingContext(this);
        _behaviors = new BehaviorBase[pool.SurvivingDescriptors.Length];
        Behaviors = Array.AsReadOnly(_behaviors);
    }

    internal static BehaviorGraph Create(ArchetypeBehaviorPool pool) {
        var graph = new BehaviorGraph(pool);
        try { graph.Construct(); return graph; }
        catch (Exception error) {
            var failures = graph.Destroy();
            if (failures.Count != 0) throw new AggregateException(new[] { error }.Concat(failures));
            throw;
        }
    }

    internal static async ValueTask<BehaviorGraph> CreateAsync(ArchetypeBehaviorPool pool) {
        var graph = new BehaviorGraph(pool);
        try { graph.Construct(); return graph; }
        catch (Exception error) {
            var failures = await graph.DestroyAsync().ConfigureAwait(false);
            if (failures.Count != 0) throw new AggregateException(new[] { error }.Concat(failures));
            throw;
        }
    }

    private void Construct() {
        Type? implementation = null;
        try {
            foreach (var descriptor in Pool.SurvivingDescriptors) {
                implementation = descriptor.Type;
                ConstructingImplementation = implementation;
                var behavior = descriptor.Factory(Binding);
                if (behavior is null || behavior.GetType() != descriptor.Type)
                    throw new InvalidOperationException("Factory must deliver a non-null instance of its declared concrete type.");
                if (!ReferenceEquals(behavior.Binding, Binding) || !Pool.Runtime.TakeOwnership(behavior))
                    throw new InvalidOperationException("Factory delivered an instance already bound to another graph or already owned.");
                _behaviors[_createdCount++] = behavior;
            }
            BuildCollections();
            _canQuery = true;
            foreach (var behavior in _behaviors) {
                implementation = behavior.GetType();
                ConstructingImplementation = implementation;
                behavior.InjectDependencies(this);
            }
            ConstructingImplementation = null;
        }
        catch (Exception error) {
            throw new BehaviorConstructionException(implementation, Pool.Signature.Components.ToArray().Select(x => x.Type), error);
        }
    }

    internal List<Exception> Destroy() {
        var failures = new List<Exception>();
        if (_destroyed) return failures;
        _destroyed = true;
        _canQuery = false;
        Binding.ClearBinding();
        for (var i = _createdCount - 1; i >= 0; i--) {
            var behavior = _behaviors[i];
            try { (behavior as IDisposable)?.Dispose(); }
            catch (Exception error) { failures.Add(error); }
            finally { Pool.Runtime.ReleaseOwnership(behavior); _behaviors[i] = null!; }
        }
        _collections.Clear();
        _typedCollections.Clear();
        return failures;
    }

    internal async ValueTask<List<Exception>> DestroyAsync() {
        var failures = new List<Exception>();
        if (_destroyed) return failures;
        _destroyed = true;
        _canQuery = false;
        Binding.ClearBinding();
        for (var i = _createdCount - 1; i >= 0; i--) {
            var behavior = _behaviors[i];
            try {
                if (behavior is IAsyncDisposable asyncDisposable) await asyncDisposable.DisposeAsync().ConfigureAwait(false);
                else (behavior as IDisposable)?.Dispose();
            }
            catch (Exception error) { failures.Add(error); }
            finally { Pool.Runtime.ReleaseOwnership(behavior); _behaviors[i] = null!; }
        }
        _collections.Clear();
        _typedCollections.Clear();
        return failures;
    }

    private void EnsureQueryable() {
        if (_destroyed) throw new ObjectDisposedException(nameof(BehaviorGraph));
        if (!_canQuery) throw new InvalidOperationException("Behavior factories cannot query a graph before all instances are created.");
    }

    public ArchetypeBehaviorPool Pool { get; }
    public BehaviorBindingContext Binding { get; }
    private readonly BehaviorBase[] _behaviors;
    private readonly Dictionary<int, object> _typedCollections = new();
    private readonly Dictionary<int, IReadOnlyList<IBehavior>> _collections = new();
    public IReadOnlyList<BehaviorBase> Behaviors { get; }

    internal ulong BeginLease() {
        Binding.ClearBinding();
        Pool.Runtime.LeaseStarted();
        _isLeased = true;
        return ++_leaseGeneration;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsLeaseActive(ulong generation) {
        return _isLeased && _leaseGeneration == generation;
    }

    internal bool TryEndLease(ulong generation) {
        if (!IsLeaseActive(generation)) return false;
        Pool.Runtime.EnsureAvailable();
        Binding.ClearBinding();
        Pool.Runtime.LeaseEnded();
        _isLeased = false;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasUniqueBehavior(int contractId) {
        EnsureQueryable();
        return Pool.HasUniqueBehavior(contractId);
    }

    // Public single-value queries distinguish missing from ambiguous contracts.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBehavior GetBehavior(int contractId) {
        return TryGetBehavior(contractId) ?? throw new InvalidOperationException($"No behavior provides contract ID {contractId}.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBehavior? TryGetBehavior(int contractId) {
        EnsureQueryable();
        if ((uint)contractId < (uint)Pool.Sparse.Length && Pool.Sparse[contractId] != -1) {
            if (!Pool.SparseUnique[contractId])
                throw new InvalidOperationException($"Behavior contract ID {contractId} is ambiguous. Use Explain for candidates or GetBehaviors for all providers.");
            return _behaviors[Pool.Sparse[contractId]];
        }
        return null;
    }

    public TContract? TryGetBehavior<TContract>() where TContract : IBehavior {
        var behavior = TryGetBehavior(BehaviorContract<TContract>.Id);
        return behavior is TContract typedBehavior ? typedBehavior : default;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TContract GetBehavior<TContract>() where TContract : IBehavior {
        return (TContract)GetBehavior(BehaviorContract<TContract>.Id);
    }

    private void BuildCollections() {
        var contracts = Pool.Descriptors.SelectMany(x => x.Contracts).GroupBy(x => x.Id).Select(x => x.First());
        foreach (var contract in contracts) {
            var indices = Pool.SparseList[contract.Id];
            if (indices is null) continue;
            var values = indices.Select(i => (IBehavior)_behaviors[i]).ToArray();
            _collections.Add(contract.Id, Array.AsReadOnly(values));
            _typedCollections.Add(contract.Id, contract.CollectionFactory!(values));
        }
    }

    public IReadOnlyList<IBehavior> GetBehaviors(int contractId) {
        EnsureQueryable();
        return _collections.TryGetValue(contractId, out var values) ? values : Array.Empty<IBehavior>();
    }

    public IReadOnlyList<TContract> GetBehaviors<TContract>() where TContract : IBehavior {
        EnsureQueryable();
        return _typedCollections.TryGetValue(BehaviorContract<TContract>.Id, out var values)
            ? (IReadOnlyList<TContract>)values : Array.Empty<TContract>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BindChunk(int chunkIndex) {
        EnsureQueryable();
        if (!_isLeased) throw new InvalidOperationException("Binding requires an active lease.");
        Binding.ClearBinding();
        Binding.ChunkIndex = chunkIndex;
        Binding.EntityIndex = 0;
        ref var chunk = ref Binding.Archetype.GetChunk(chunkIndex);
        foreach (var behavior in _behaviors) behavior.BindComponents(ref chunk);
        Binding.MarkBound();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MoveToIndex(int entityIndex) {
        Binding.EnsureBound();
        Binding.EntityIndex = entityIndex;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MoveTo(Entity entity) {
        BehaviorRuntime.ValidateEntity(Binding.World, entity);
        var data = Binding.World.GetEntityData(entity);
        if (!ReferenceEquals(data.Archetype, Pool.Archetype))
            throw new ArgumentException("Entity does not belong to this lease's archetype. Borrow a new lease for the entity.", nameof(entity));
        BindChunk(data.Slot.ChunkIndex);
        MoveToIndex(data.Slot.Index);
    }
}

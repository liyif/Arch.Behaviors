#region

using System.Runtime.CompilerServices;
using Arch.Core;

#endregion

namespace Arch.Behaviors;

public class BehaviorGraph {
    private ulong _leaseGeneration;
    private bool _isLeased;

    public BehaviorGraph(ArchetypeBehaviorPool pool) {
        Pool = pool;
        Binding = new BehaviorBindingContext(this);

        // Instantiate only surviving (non-dropped) impls; dropped impls' generated `InjectDependencies` bodies
        // would otherwise call GetBehavior / GetBehaviors on interfaces with no surviving provider and
        // throw IndexOutOfRangeException. Sparse / SparseList indices are dense and line up with
        // the order of `SurvivingDescriptors`.
        _behaviors = pool.SurvivingDescriptors.Select(descriptor => descriptor.Factory(Binding)).ToArray();
        Behaviors = Array.AsReadOnly(_behaviors);
        BuildCollections();
        foreach (var behavior in Behaviors) behavior.InjectDependencies(this);
    }

    public ArchetypeBehaviorPool Pool { get; }
    public BehaviorBindingContext Binding { get; internal set; }
    private readonly BehaviorBase[] _behaviors;
    private readonly Dictionary<int, object> _typedCollections = new();
    private readonly Dictionary<int, IReadOnlyList<IBehavior>> _collections = new();
    public IReadOnlyList<BehaviorBase> Behaviors { get; }

    internal ulong BeginLease() {
        Binding.ClearBinding();
        _isLeased = true;
        return ++_leaseGeneration;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsLeaseActive(ulong generation) {
        return _isLeased && _leaseGeneration == generation;
    }

    internal bool TryEndLease(ulong generation) {
        if (!IsLeaseActive(generation)) return false;
        Binding.ClearBinding();
        _isLeased = false;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasUniqueBehavior(int contractId) {
        return Pool.HasUniqueBehavior(contractId);
    }

    // Public single-value queries distinguish missing from ambiguous contracts.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBehavior GetBehavior(int contractId) {
        return TryGetBehavior(contractId) ?? throw new InvalidOperationException($"No behavior provides contract ID {contractId}.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBehavior? TryGetBehavior(int contractId) {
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

    public IReadOnlyList<IBehavior> GetBehaviors(int contractId) =>
        _collections.TryGetValue(contractId, out var values) ? values : Array.Empty<IBehavior>();

    public IReadOnlyList<TContract> GetBehaviors<TContract>() where TContract : IBehavior =>
        _typedCollections.TryGetValue(BehaviorContract<TContract>.Id, out var values)
            ? (IReadOnlyList<TContract>)values : Array.Empty<TContract>();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BindChunk(int chunkIndex) {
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

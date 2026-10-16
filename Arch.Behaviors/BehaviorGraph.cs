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
        Behaviors = pool.SurvivingDescriptors.Select(descriptor => descriptor.Factory(Binding)).ToArray();
        foreach (var behavior in Behaviors) behavior.InjectDependencies(this);
    }

    public ArchetypeBehaviorPool Pool { get; }
    public BehaviorBindingContext Binding { get; internal set; }
    public BehaviorBase[] Behaviors { get; internal set; }

    internal ulong BeginLease() {
        _isLeased = true;
        return ++_leaseGeneration;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsLeaseActive(ulong generation) {
        return _isLeased && _leaseGeneration == generation;
    }

    internal bool TryEndLease(ulong generation) {
        if (!IsLeaseActive(generation)) return false;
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
            return Behaviors[Pool.Sparse[contractId]];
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<IBehavior> GetBehaviors(int contractId) {
        var list = (uint)contractId < (uint)Pool.SparseList.Length ? Pool.SparseList[contractId] : null;
        if (list is null) return Array.Empty<IBehavior>();
        //TODO use caches.
        return list.Select(i => Behaviors[i]).ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<TContract> GetBehaviors<TContract>() where TContract : IBehavior {
        var contractId = BehaviorContract<TContract>.Id;
        var list = (uint)contractId < (uint)Pool.SparseList.Length ? Pool.SparseList[contractId] : null;
        if (list is null) return Array.Empty<TContract>();
        //TODO use caches.
        return list.Select(i => Behaviors[i]).Cast<TContract>().ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BindChunk(int chunkIndex) {
        Binding.ChunkIndex = chunkIndex;
        Binding.EntityIndex = 0;
        ref var chunk = ref Binding.Archetype.GetChunk(chunkIndex);
        foreach (var behavior in Behaviors) behavior.BindComponents(ref chunk);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MoveToIndex(int entityIndex) {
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

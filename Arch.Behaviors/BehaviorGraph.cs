#region

using System.Runtime.CompilerServices;
using Arch.Core;

#endregion

namespace Arch.Behaviors;

public class BehaviorGraph {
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasUniqueBehavior(int contractId) {
        return Pool.Sparse.Length > contractId && Pool.SparseUnique[contractId] ;
    }

    // Aligned with Arch's design: no security checks are performed here.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBehavior GetBehavior(int contractId) {
        return Behaviors[Pool.Sparse[contractId]];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBehavior? TryGetBehavior(int contractId) {
        if (Pool.Sparse.Length > contractId && Pool.Sparse[contractId] != -1) return Behaviors[Pool.Sparse[contractId]];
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
        var list = Pool.SparseList.Length > contractId ? Pool.SparseList[contractId] : null;
        if (list is null) return Array.Empty<IBehavior>();
        //TODO use caches.
        return list.Select(i => Behaviors[i]).ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<TContract> GetBehaviors<TContract>() where TContract : IBehavior {
        var contractId = BehaviorContract<TContract>.Id;
        var list = Pool.SparseList.Length > contractId ? Pool.SparseList[contractId] : null;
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
        var data = Binding.World.GetEntityData(entity);
        BindChunk(data.Slot.ChunkIndex);
        MoveToIndex(data.Slot.Index);
    }
}

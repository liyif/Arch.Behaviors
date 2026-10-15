#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public class BehaviorRuntime {
    public delegate void BehaviorPoolExhaustedHandler(ArchetypeBehaviorPool pool);
    public delegate void BehaviorAmbiguityHandler(ArchetypeBehaviorPool pool, Signature signature, int interfaceId);

    public BehaviorRuntime(World world,
        IReadOnlyDictionary<Type, object>? resources = null,
        IEnumerable<BehaviorDescriptor>? descriptors = null,
        int initialPoolSize = 8) {
        World = world;
        Resources = resources?? new Dictionary<Type, object>();
        Descriptors = descriptors?.ToArray() ?? BehaviorCatalog.Descriptors;
        Pools = new Dictionary<Archetype, ArchetypeBehaviorPool>();
        InitialPoolSize = initialPoolSize;
    }

    public World World { get; internal set; }
    private Dictionary<Archetype, ArchetypeBehaviorPool> Pools { get; }
    public IReadOnlyList<BehaviorDescriptor> Descriptors { get; }
    public int InitialPoolSize { get; }
    public IReadOnlyDictionary<Type, object> Resources { get; }

    public event BehaviorPoolExhaustedHandler? PoolExhausted;
    public event BehaviorAmbiguityHandler? ResolutionAmbiguity;

    internal void RaisePoolExhausted(ArchetypeBehaviorPool pool) {
        PoolExhausted?.Invoke(pool);
    }

    internal void RaiseResolutionAmbiguity(ArchetypeBehaviorPool pool, Signature signature, int interfaceId) {
        ResolutionAmbiguity?.Invoke(pool, signature, interfaceId);
    }

    public ArchetypeBehaviorPool GetPool(Archetype archetype) {
        if (!Pools.TryGetValue(archetype, out var pool))
            Pools[archetype] = pool = new ArchetypeBehaviorPool(this, archetype, InitialPoolSize);
        return pool;
    }

    public BehaviorLease Borrow(Archetype archetype) {
        return GetPool(archetype).Rent();
    }

    public BehaviorLease Borrow(Entity entity) {
        var data = World.GetEntityData(entity);
        return Borrow(data.Archetype).MoveTo(entity);
    }

    public void ForEach<TContract>(Action<TContract> action) where TContract : IBehavior {
        foreach (var archetype in World.Archetypes.AsSpan()) {
            var pool = GetPool(archetype);
            if (!pool.HasUniqueBehavior(BehaviorContract<TContract>.Id)) continue;
            using var lease = pool.Rent();
            for (var i = 0; i < archetype.ChunkCount; i++) {
                lease.BindChunk(i);
                ref var chunk = ref archetype.Chunks[i];
                for (var j = 0; j < chunk.Count; j++) {
                    lease.MoveToIndex(j);
                    action(lease.GetBehavior<TContract>());
                }
            }
        }
    }
}

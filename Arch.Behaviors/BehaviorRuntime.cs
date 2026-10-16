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
        int initialPoolSize = 8,
        IServiceProvider? services = null) {
        World = world;
        Services = services;
        Resources = resources?? new Dictionary<Type, object>();
        Descriptors = (descriptors ?? BehaviorCatalog.Descriptors).ToArray();
        Pools = new Dictionary<Archetype, ArchetypeBehaviorPool>();
        InitialPoolSize = initialPoolSize;
    }

    public World World { get; internal set; }
    private Dictionary<Archetype, ArchetypeBehaviorPool> Pools { get; }
    public IReadOnlyList<BehaviorDescriptor> Descriptors { get; }
    public int InitialPoolSize { get; }
    public IReadOnlyDictionary<Type, object> Resources { get; }

    /// <summary>Caller-owned service provider. It must remain valid throughout all use of this runtime and its graphs.</summary>
    public IServiceProvider? Services { get; }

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
        ValidateEntity(World, entity);
        var data = World.GetEntityData(entity);
        var lease = Borrow(data.Archetype);
        try {
            return lease.MoveTo(entity);
        }
        catch {
            lease.Dispose();
            throw;
        }
    }

    internal static void ValidateEntity(World world, Entity entity) {
        if (entity.WorldId != world.Id)
            throw new ArgumentException("Entity belongs to a different world.", nameof(entity));
        if (!world.IsAlive(entity))
            throw new ArgumentException("Entity is no longer alive in this world.", nameof(entity));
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

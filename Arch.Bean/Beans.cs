#region

using Arch.Core;

#endregion

namespace Arch.Bean;

public class Beans {
    public delegate void BeanPoolOverflowDelegate(BeanPool pool);
    public delegate void BeanImplAmbiguityDelegate(BeanPool pool, Signature signature, int interfaceId);

    public Beans(World world,
        IReadOnlyDictionary<Type, object>? resources = null,
        IEnumerable<BeanImplMetadata>? beanImpls = null,
        int bufferSize = 8) {
        World = world;
        Resources = resources?? new Dictionary<Type, object>();
        BeanImpls = beanImpls?.ToArray() ?? BeanRegistry.ImplMetadata;
        Pools = new Dictionary<Archetype, BeanPool>();
        BufferSize = bufferSize;
    }

    public World World { get; internal set; }
    private Dictionary<Archetype, BeanPool> Pools { get; }
    public IReadOnlyList<BeanImplMetadata> BeanImpls { get; }
    public int BufferSize { get; }
    public IReadOnlyDictionary<Type, object> Resources { get; }

    public event BeanPoolOverflowDelegate? OnPoolOverflow;
    public event BeanImplAmbiguityDelegate? OnImplAmbiguity;

    internal void InvokeOnPoolOverflow(BeanPool pool) {
        OnPoolOverflow?.Invoke(pool);
    }

    internal void InvokeOnImplAmbiguity(BeanPool pool, Signature signature, int interfaceId) {
        OnImplAmbiguity?.Invoke(pool, signature, interfaceId);
    }

    public BeanPool GetPool(Archetype archetype) {
        if (!Pools.TryGetValue(archetype, out var pool))
            Pools[archetype] = pool = new BeanPool(this, archetype, BufferSize);
        return pool;
    }

    public BeanCursor GetCursor(Archetype archetype) {
        return GetPool(archetype).Rent();
    }

    public BeanCursor Peek(Entity entity) {
        var data = World.GetEntityData(entity);
        return GetCursor(data.Archetype).Locate(entity);
    }

    public void ForEach<TI>(Action<TI> action) where TI : IBean {
        foreach (var archetype in World.Archetypes.AsSpan()) {
            var pool = GetPool(archetype);
            if (!pool.HasUniqueBeanImpl(BeanRegistry<TI>.Id)) continue;
            using var cursor = pool.Rent();
            for (var i = 0; i < archetype.ChunkCount; i++) {
                cursor.Bind(i);
                ref var chunk = ref archetype.Chunks[i];
                for (var j = 0; j < chunk.Count; j++) {
                    cursor.Relocate(j);
                    action(cursor.GetBean<TI>());
                }
            }
        }
    }
}
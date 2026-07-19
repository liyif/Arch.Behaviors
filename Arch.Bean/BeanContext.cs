#region

using Arch.Core;

#endregion

namespace Arch.Bean;

public class BeanContext {
    public ref readonly Entity Entity => ref Archetype.GetChunk(ChunkIndex).Entity(EntityIndex);
    public World World { get; internal set; }
    public Beans Beans { get; internal set; }
    public BeanGraph Graph { get; internal set; }
    public Archetype Archetype { get; internal set; }
    public int ChunkIndex { get; internal set; }
    public int EntityIndex { get; internal set; }

    public BeanContext(BeanGraph graph) {
        World = graph.Pool.World;
        Archetype = graph.Pool.Archetype;
        Beans = graph.Pool.Beans;
        Graph = graph;
        ChunkIndex = 0;
        EntityIndex = 0;
    }

    public T? GetResource<T>() {
        return Beans.Resources.TryGetValue(typeof(T), out var value)  ? (T?)value : default;
    }
}
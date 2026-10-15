#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public class BehaviorBindingContext {
    public ref readonly Entity Entity => ref Archetype.GetChunk(ChunkIndex).Entity(EntityIndex);
    public World World { get; internal set; }
    public BehaviorRuntime Runtime { get; internal set; }
    public BehaviorGraph Graph { get; internal set; }
    public Archetype Archetype { get; internal set; }
    public int ChunkIndex { get; internal set; }
    public int EntityIndex { get; internal set; }

    public BehaviorBindingContext(BehaviorGraph graph) {
        World = graph.Pool.World;
        Archetype = graph.Pool.Archetype;
        Runtime = graph.Pool.Runtime;
        Graph = graph;
        ChunkIndex = 0;
        EntityIndex = 0;
    }

    public T? GetResource<T>() {
        return Runtime.Resources.TryGetValue(typeof(T), out var value)  ? (T?)value : default;
    }
}

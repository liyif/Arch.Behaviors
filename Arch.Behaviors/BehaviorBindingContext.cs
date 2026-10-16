#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public class BehaviorBindingContext {
    private bool _isBound;
    public bool IsBound => _isBound;
    internal void ClearBinding() => _isBound = false;
    internal void MarkBound() => _isBound = true;
    internal void EnsureBound() {
        if (!_isBound) throw new InvalidOperationException("Behavior graph is not bound to an entity. Move the active lease before accessing ECS data.");
    }
    public ref readonly Entity Entity {
        get { EnsureBound(); return ref Archetype.GetChunk(ChunkIndex).Entity(EntityIndex); }
    }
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

    /// <summary>Resolves an optional external service when the graph is created.</summary>
    public T? GetService<T>() {
        var value = Runtime.Services?.GetService(typeof(T));
        return value is null ? default : (T)value;
    }

    /// <summary>Resolves a required external service; a missing registration is a configuration error.</summary>
    public T GetRequiredService<T>() where T : notnull {
        var services = Runtime.Services ?? throw new InvalidOperationException(
            $"No service provider was supplied to BehaviorRuntime while resolving required service '{typeof(T)}'.");
        var value = services.GetService(typeof(T)) ?? throw new InvalidOperationException(
            $"No service for type '{typeof(T)}' has been registered.");
        return (T)value;
    }

    public T? GetResource<T>() {
        return Runtime.Resources.TryGetValue(typeof(T), out var value)  ? (T?)value : default;
    }
}

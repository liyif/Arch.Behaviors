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
        if (!_isBound) throw new InvalidOperationException("InvalidBinding: Behavior graph is not bound to an entity. Move the active lease before accessing ECS data.");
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

    public T? GetService<T>(Type? declaringType = null, string? fieldName = null) =>
        ResolveExternal<T>(DependencySource.Service, true, declaringType, fieldName);

    public T GetRequiredService<T>(Type? declaringType = null, string? fieldName = null) where T : notnull =>
        ResolveExternal<T>(DependencySource.Service, false, declaringType, fieldName)!;

    public T? GetResource<T>(Type? declaringType = null, string? fieldName = null) =>
        ResolveExternal<T>(DependencySource.Resource, true, declaringType, fieldName);

    public T GetRequiredResource<T>(Type? declaringType = null, string? fieldName = null) where T : notnull =>
        ResolveExternal<T>(DependencySource.Resource, false, declaringType, fieldName)!;

    private T? ResolveExternal<T>(DependencySource source, bool optional, Type? declaringType, string? fieldName) {
        if (Runtime.IsDisposed) throw new ObjectDisposedException(nameof(BehaviorRuntime));
        try {
            object? value;
            if (source == DependencySource.Service) value = Runtime.Services?.GetService(typeof(T));
            else Runtime.Resources.TryGetValue(typeof(T), out value);
            if (value is null) {
                if (optional) return default;
                throw new InvalidOperationException($"Required {source} '{typeof(T)}' is missing or null.");
            }
            if (!typeof(T).IsInstanceOfType(value))
                throw new InvalidOperationException($"{source} requested '{typeof(T)}' but received '{value.GetType()}'.");
            return (T)value;
        }
        catch (Exception error) {
            throw new BehaviorInjectionException(Graph.ConstructingImplementation ?? declaringType, declaringType,
                fieldName, source, typeof(T), "GraphConstruction", Graph.Pool.Signature.Components.ToArray().Select(x => x.Type), error);
        }
    }
}

#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public sealed class BehaviorBindingContext {
    private bool _isBound;
    public bool IsBound => _isBound;
    internal void ClearBinding() => _isBound = false;
    internal void MarkBound() => _isBound = true;
    /// <summary>Accesses the current entity. Requires a bound graph and an active lease.</summary>
    public ref readonly Entity Entity => ref Archetype.GetChunk(ChunkIndex).Entity(EntityIndex);
    public World World { get; }
    public BehaviorRuntime Runtime { get; }
    public BehaviorGraph Graph { get; }
    public Archetype Archetype { get; }
    public int ChunkIndex { get; internal set; }
    public int EntityIndex { get; internal set; }

    internal BehaviorBindingContext(BehaviorGraph graph) {
        World = graph.Pool.World;
        Archetype = graph.Pool.Archetype;
        Runtime = graph.Pool.Runtime;
        Graph = graph;
        ChunkIndex = 0;
        EntityIndex = 0;
    }

    /// <summary>Generated open descriptor factory. Valid only during construction.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public IBehaviorInstance CreateSpecialized() => Graph.CreateSpecialized();

    public T? GetService<T>(Type? declaringType = null, string? fieldName = null) =>
        ResolveExternal<T>(DependencySource.Service, true, declaringType, fieldName);

    public T GetRequiredService<T>(Type? declaringType = null, string? fieldName = null) where T : notnull =>
        ResolveExternal<T>(DependencySource.Service, false, declaringType, fieldName)!;

    public T? GetResource<T>(Type? declaringType = null, string? fieldName = null) =>
        ResolveExternal<T>(DependencySource.Resource, true, declaringType, fieldName);

    public T GetRequiredResource<T>(Type? declaringType = null, string? fieldName = null) where T : notnull =>
        ResolveExternal<T>(DependencySource.Resource, false, declaringType, fieldName)!;

    private T? ResolveExternal<T>(DependencySource source, bool optional, Type? declaringType, string? fieldName) =>
        Graph.ResolveExternal<T>(source, optional, declaringType, fieldName);
}

namespace Arch.Behaviors;

/// <summary>Construction settings for the default runtime. Resource values remain caller-owned.</summary>
public class BehaviorOptions {
    internal const int DefaultPoolSize = 1;

    /// <summary>Graphs prewarmed per synchronous pool on first use. Defaults to one. Nested borrows can grow the pool.</summary>
    public int InitialPoolSize { get; init; } = DefaultPoolSize;
    public IReadOnlyDictionary<Type, object>? Resources { get; init; }

    /// <summary>Null selects the automatic catalog. An explicit sequence, even an empty one, replaces it.</summary>
    public IEnumerable<BehaviorDescriptor>? Descriptors { get; init; }
}

/// <summary>Construction settings for one independently registered group.</summary>
public sealed class BehaviorOptions<TGroup> : BehaviorOptions { }

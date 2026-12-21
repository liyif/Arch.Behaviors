#region

using Arch.Core;

#endregion

namespace Arch.Behaviors.DependencyInjection;

/// <summary>Per-runtime settings. The registration callback runs once on first resolution in each scope.</summary>
public sealed class BehaviorOptions {
    internal BehaviorOptions(IServiceProvider services) => Services = services;

    public IServiceProvider Services { get; }
    /// <summary>Defaults to the World resolved from this scope.</summary>
    public World? World { get; set; }
    public int InitialPoolSize { get; set; } = 8;
    public Dictionary<Type, object> Resources { get; } = new();
    /// <summary>Null selects the automatic catalog. An explicit list, even an empty one, replaces it.</summary>
    public List<BehaviorDescriptor>? Descriptors { get; set; }

    /// <summary>The first Add selects explicit registration. Order is preserved.</summary>
    public void Add(BehaviorDescriptor descriptor) => (Descriptors ??= new()).Add(descriptor);
}

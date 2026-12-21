#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

/// <summary>Automatic registrations for one group. Register during startup before constructing runtimes.</summary>
public static class BehaviorCatalog<TGroup> {
    private static readonly List<BehaviorDescriptor> Items = new();
    public static IReadOnlyList<BehaviorDescriptor> Descriptors { get; } = Items.AsReadOnly();
    public static void Register(BehaviorDescriptor descriptor) => Items.Add(descriptor);
}

/// <summary>A runtime with its own plans and pools. Explicit descriptors replace the group's automatic catalog.</summary>
public sealed class BehaviorRuntime<TGroup> : BehaviorRuntime {
    public BehaviorRuntime(World world,
        IReadOnlyDictionary<Type, object>? resources = null,
        IEnumerable<BehaviorDescriptor>? descriptors = null,
        int initialPoolSize = 8,
        IServiceProvider? services = null)
        : base(world, resources, descriptors ?? BehaviorCatalog<TGroup>.Descriptors, initialPoolSize, services, descriptors is null) { }
}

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
    public BehaviorRuntime(World world, IServiceProvider? services = null, BehaviorOptions<TGroup>? options = null)
        : base(world, options?.Resources, options?.Descriptors ?? BehaviorCatalog<TGroup>.Descriptors,
            options?.InitialPoolSize ?? BehaviorOptions.DefaultPoolSize, services, options?.Descriptors is null) { }

    public BehaviorRuntime(World world, IReadOnlyList<BehaviorDescriptor> descriptors,
        IReadOnlyDictionary<Type, object>? resources = null,
        int initialPoolSize = BehaviorOptions.DefaultPoolSize, IServiceProvider? services = null)
        : base(world, resources, descriptors, initialPoolSize, services, false) { }
}

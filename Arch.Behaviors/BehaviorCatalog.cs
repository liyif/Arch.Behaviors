#region

using System.Collections.Concurrent;

#endregion

namespace Arch.Behaviors;

public static class BehaviorCatalog {
    private static int _idCounter;
    private static readonly ConcurrentDictionary<int, Type> _contractTypes = new();
    private static readonly ConcurrentDictionary<int, Func<IBehavior[], object>> _collectionFactories = new();
    private static readonly List<BehaviorDescriptor> _descriptors = new();

    /// <summary>Live, read-only membership view. Register at startup before constructing runtimes.</summary>
    public static IReadOnlyList<BehaviorDescriptor> Descriptors { get; } = _descriptors.AsReadOnly();

    internal static int NextContractId(Type contractType, Func<IBehavior[], object> collectionFactory) {
        var id = Interlocked.Increment(ref _idCounter);
        _contractTypes[id] = contractType;
        _collectionFactories[id] = collectionFactory;
        return id;
    }

    internal static bool MatchesContractIdentity(Type contractType, int id) =>
        _contractTypes.TryGetValue(id, out var actual) && actual == contractType;

    internal static bool MatchesCollectionFactory(int id, Func<IBehavior[], object>? factory) =>
        _collectionFactories.TryGetValue(id, out var canonical) && ReferenceEquals(canonical, factory);

    internal static Type? GetContractType(int id) => _contractTypes.TryGetValue(id, out var type) ? type : null;

    public static void Register(BehaviorDescriptor descriptor) {
        _descriptors.Add(descriptor);
    }
}

#region

using System.Collections.Concurrent;

#endregion

namespace Arch.Behaviors;

public static class BehaviorCatalog {
    private static int _idCounter;
    private static readonly ConcurrentDictionary<int, Type> _contractTypes = new();
    private static readonly List<BehaviorDescriptor> _descriptors;

    static BehaviorCatalog() {
        _descriptors = new List<BehaviorDescriptor>();
    }

    public static IReadOnlyList<BehaviorDescriptor> Descriptors => _descriptors;

    internal static int NextContractId(Type contractType) {
        var id = Interlocked.Increment(ref _idCounter);
        _contractTypes[id] = contractType;
        return id;
    }

    internal static bool MatchesContractIdentity(Type contractType, int id) =>
        _contractTypes.TryGetValue(id, out var actual) && actual == contractType;

    public static void Register(BehaviorDescriptor descriptor) {
        _descriptors.Add(descriptor);
    }
}

#region

#endregion

namespace Arch.Behaviors;

public static class BehaviorCatalog {
    private static int _idCounter;
    private static readonly List<BehaviorDescriptor> _descriptors;

    static BehaviorCatalog() {
        _descriptors = new List<BehaviorDescriptor>();
    }

    public static IReadOnlyList<BehaviorDescriptor> Descriptors => _descriptors;

    internal static int NextContractId() {
        return Interlocked.Increment(ref _idCounter);
    }

    public static void Register(BehaviorDescriptor descriptor) {
        _descriptors.Add(descriptor);
    }
}

#region

#endregion

namespace Arch.Bean;

public static class BeanRegistry {
    private static int _idCounter;
    private static readonly List<BeanImplMetadata> _implMetadata;

    static BeanRegistry() {
        _implMetadata = new List<BeanImplMetadata>();
    }

    public static IReadOnlyList<BeanImplMetadata> ImplMetadata => _implMetadata;

    internal static int NextId() {
        return Interlocked.Increment(ref _idCounter);
    }

    public static void RegisterBeanImpl(BeanImplMetadata metadata) {
        _implMetadata.Add(metadata);
    }
}

public static class BeanRegistry<TI> where TI : IBean {
    // ReSharper disable once StaticMemberInGenericType
    public static int Id { get; } = BeanRegistry.NextId();
}
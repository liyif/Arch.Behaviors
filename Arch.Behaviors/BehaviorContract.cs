#region

#endregion

namespace Arch.Behaviors;

public static class BehaviorContract<TContract> where TContract : IBehavior {
    internal static readonly Func<IBehavior[], object> CollectionFactory = values =>
        Array.AsReadOnly(values.Cast<TContract>().ToArray());

    // ReSharper disable once StaticMemberInGenericType
    public static int Id { get; } = BehaviorCatalog.NextContractId(typeof(TContract), CollectionFactory);
}

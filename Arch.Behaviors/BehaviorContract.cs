#region

#endregion

namespace Arch.Behaviors;

public static class BehaviorContract<TContract> where TContract : IBehavior {
    // ReSharper disable once StaticMemberInGenericType
    public static int Id { get; } = BehaviorCatalog.NextContractId(typeof(TContract));
}

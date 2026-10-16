#region

#endregion

namespace Arch.Behaviors;

/// <summary>Execution tables remain private to runtime consumers; reports expose no executable metadata.</summary>
internal sealed class BehaviorResolutionPlan {
    internal BehaviorResolutionPlan(FrozenBehaviorDescriptor[] survivors, int[] sparse, bool[] unique,
        int[]?[] lists, BehaviorResolutionReport report) {
        Survivors = survivors;
        Sparse = sparse;
        SparseUnique = unique;
        SparseList = lists;
        Report = report;
    }

    internal FrozenBehaviorDescriptor[] Survivors { get; }
    internal int[] Sparse { get; }
    internal bool[] SparseUnique { get; }
    internal int[]?[] SparseList { get; }
    internal BehaviorResolutionReport Report { get; }
}

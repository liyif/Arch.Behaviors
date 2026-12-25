#region

#endregion

namespace Arch.Behaviors;

/// <summary>Execution tables remain private to runtime consumers; reports expose no executable metadata.</summary>
internal sealed class BehaviorResolutionPlan {
    internal BehaviorResolutionPlan(FrozenBehaviorDescriptor[] survivors, int[] sparse, bool[] unique,
        int[]?[] lists, BehaviorResolutionReport report, int[] valueConnectionOrder) {
        ValueConnectionOrder = valueConnectionOrder;
        Survivors = survivors;
        Sparse = sparse;
        SparseUnique = unique;
        SparseList = lists;
        Report = report;
        var byType = survivors.Select((d, i) => (d.Type, Index: i)).ToDictionary(x => x.Type, x => x.Index);
        TypeIndices = byType;
        ReverseStrongEdges = Enumerable.Range(0, survivors.Length).Select(_ => new List<int>()).ToArray();
        foreach (var edge in report.StrongDependencies)
            ReverseStrongEdges[byType[edge.ProviderType]].Add(byType[edge.ConsumerType]);
        StaticUnavailable = new bool[survivors.Length];
        foreach (var issue in report.StaticIssues) StaticUnavailable[byType[issue.ImplementationType]] = true;
        Propagate(StaticUnavailable);
    }

    internal int[] ValueConnectionOrder { get; }
    internal IReadOnlyDictionary<Type, int> TypeIndices { get; }
    internal List<int>[] ReverseStrongEdges { get; }
    internal bool[] StaticUnavailable { get; }
    internal void Propagate(bool[] unavailable) {
        var queue = new Queue<int>(Enumerable.Range(0, unavailable.Length).Where(i => unavailable[i]));
        while (queue.TryDequeue(out var provider))
            foreach (var consumer in ReverseStrongEdges[provider])
                if (!unavailable[consumer]) { unavailable[consumer] = true; queue.Enqueue(consumer); }
    }

    internal FrozenBehaviorDescriptor[] Survivors { get; }
    internal int[] Sparse { get; }
    internal bool[] SparseUnique { get; }
    internal int[]?[] SparseList { get; }
    internal BehaviorResolutionReport Report { get; }
}

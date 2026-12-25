#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public sealed class ArchetypeBehaviorPool {
    internal ArchetypeBehaviorPool(
        BehaviorRuntime runtime,
        Archetype archetype, BehaviorResolutionPlan plan) {
        Report = plan.Report;
        Runtime = runtime;
        World = runtime.World;
        Archetype = archetype;
        Signature = archetype.Signature;
        Buffer = new Queue<BehaviorGraph>();
        Descriptors = runtime.FrozenDescriptors;

        Plan = plan;
        Sparse = plan.Sparse;
        SparseList = plan.SparseList;
        SparseUnique = plan.SparseUnique;
        SurvivingDescriptors = plan.Survivors;
    }

    internal BehaviorResolutionPlan Plan { get; }
    public BehaviorResolutionReport Report { get; }
    public BehaviorRuntime Runtime { get; }
    public World World { get; }
    public Signature Signature { get; }
    public Archetype Archetype { get; }
    internal Queue<BehaviorGraph> Buffer { get; }

    internal int[] Sparse { get; }
    internal bool[] SparseUnique { get; }
    internal int[]?[] SparseList { get; }
    internal IReadOnlyList<FrozenBehaviorDescriptor> Descriptors { get; }

    /// <summary>
    /// Surviving (non-dropped) impls in dense order. <see cref="BehaviorGraph"/> instantiates exactly
    /// these — never dropped impls — so the generated <c>ConnectBehaviors</c> bodies of dropped impls never
    /// run. Indices stored in <see cref="Sparse"/>/<see cref="SparseList"/> refer to slots in this
    /// array, not in <see cref="Descriptors"/>.
    /// </summary>
    internal FrozenBehaviorDescriptor[] SurvivingDescriptors { get; }


    internal List<BehaviorGraph> Graphs { get; } = new();
    internal bool RequiresAsyncPreparation => SurvivingDescriptors.Where((_, i) => !Plan.StaticUnavailable[i]).Any(x =>
        typeof(IAsyncDisposable).IsAssignableFrom(x.Type) && !typeof(IDisposable).IsAssignableFrom(x.Type));

    public IReadOnlyList<BehaviorAssemblyReport> AssemblyReports => Array.AsReadOnly(Graphs.Select(x => x.Report).ToArray());

    internal bool HasReadyGraph(int contractId) {
        foreach (var graph in Graphs)
            if (graph.GetBehaviorStatus(contractId) == BehaviorAvailability.Ready) return true;
        return false;
    }

    public int AvailableCount => Buffer.Count;
    public BehaviorLease Rent() => Runtime.Rent(this);

    internal void Return(BehaviorGraph graph) {
        graph.EndLease();
        Buffer.Enqueue(graph);
    }

    public bool HasUniqueCandidate(int contractId) {
        return (uint)contractId < (uint)SparseUnique.Length && SparseUnique[contractId];
    }
}

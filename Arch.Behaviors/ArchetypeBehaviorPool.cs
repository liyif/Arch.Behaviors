#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public class ArchetypeBehaviorPool {
    public ArchetypeBehaviorPool(
        BehaviorRuntime runtime,
        Archetype archetype,
        int initialPoolSize) {
        Runtime = runtime;
        World = runtime.World;
        Archetype = archetype;
        Signature = archetype.Signature;
        Buffer = new Queue<BehaviorGraph>(initialPoolSize);
        Descriptors = runtime.FrozenDescriptors;

        var plan = runtime.GetResolutionPlan(archetype);
        if (!plan.Report.CanInstantiate)
            throw new InvalidOperationException("Invalid behavior plan: " + string.Join("; ", plan.Report.Problems));
        Sparse = plan.Sparse;
        SparseList = plan.SparseList;
        SparseUnique = plan.SparseUnique;
        SurvivingDescriptors = plan.Survivors;
        foreach (var contract in plan.Report.Contracts)
            if (contract.Status == BehaviorResolutionStatus.Ambiguous) {
                var contractId = Descriptors.SelectMany(x => x.Contracts).First(x => x.Type == contract.ContractType).Id;
                Runtime.RaiseResolutionAmbiguity(this, Signature, contractId);
            }

        for (var i = 0; i < initialPoolSize; i++) Buffer.Enqueue(new BehaviorGraph(this));
    }

    public BehaviorRuntime Runtime { get; }
    public World World { get; internal set; }
    public Signature Signature { get; internal set; }
    public Archetype Archetype { get; internal set; }
    internal Queue<BehaviorGraph> Buffer { get; }

    internal int[] Sparse { get; private set; }
    internal bool[] SparseUnique { get; private set; }
    internal int[]?[] SparseList { get; private set; }
    internal IReadOnlyList<FrozenBehaviorDescriptor> Descriptors { get; }

    /// <summary>
    /// Surviving (non-dropped) impls in dense order. <see cref="BehaviorGraph"/> instantiates exactly
    /// these — never dropped impls — so the generated <c>InjectDependencies</c> bodies of dropped impls never
    /// run. Indices stored in <see cref="Sparse"/>/<see cref="SparseList"/> refer to slots in this
    /// array, not in <see cref="Descriptors"/>.
    /// </summary>
    internal FrozenBehaviorDescriptor[] SurvivingDescriptors { get; private set; } = Array.Empty<FrozenBehaviorDescriptor>();


    public BehaviorLease Rent() {
        if (Buffer.TryDequeue(out var graph)) return new BehaviorLease(this, graph);
        Runtime.RaisePoolExhausted(this);
        return new BehaviorLease(this, new BehaviorGraph(this));
    }

    public bool HasUniqueBehavior(int contractId) {
        return (uint)contractId < (uint)SparseUnique.Length && SparseUnique[contractId];
    }
}

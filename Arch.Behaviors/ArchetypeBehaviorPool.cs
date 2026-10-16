#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public class ArchetypeBehaviorPool {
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

        if (!plan.Report.CanInstantiate)
            throw new InvalidOperationException("Invalid behavior plan: " + string.Join("; ", plan.Report.Problems));
        runtime.ValidateResourceRequirements(plan);
        Sparse = plan.Sparse;
        SparseList = plan.SparseList;
        SparseUnique = plan.SparseUnique;
        SurvivingDescriptors = plan.Survivors;
        foreach (var contract in plan.Report.Contracts)
            if (contract.Status == BehaviorResolutionStatus.Ambiguous) {
                var contractId = Descriptors.SelectMany(x => x.Contracts).First(x => x.Type == contract.ContractType).Id;
                Runtime.RaiseResolutionAmbiguity(this, Signature, contractId);
            }


    }

    internal BehaviorResolutionReport Report { get; }
    public BehaviorRuntime Runtime { get; }
    public World World { get; }
    public Signature Signature { get; }
    public Archetype Archetype { get; }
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


    internal List<BehaviorGraph> Graphs { get; } = new();
    internal bool RequiresAsyncPreparation => SurvivingDescriptors.Any(x =>
        typeof(IAsyncDisposable).IsAssignableFrom(x.Type) && !typeof(IDisposable).IsAssignableFrom(x.Type));

    public int AvailableCount => Buffer.Count;
    public BehaviorLease Rent() => Runtime.Rent(this);

    public bool HasUniqueBehavior(int contractId) {
        return (uint)contractId < (uint)SparseUnique.Length && SparseUnique[contractId];
    }
}

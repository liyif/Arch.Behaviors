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
        Descriptors = runtime.Descriptors;

        Sparse = [];
        SparseList = [];
        SparseUnique = [];

        Build();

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
    internal IReadOnlyList<BehaviorDescriptor> Descriptors { get; }

    /// <summary>
    /// Surviving (non-dropped) impls in dense order. <see cref="BehaviorGraph"/> instantiates exactly
    /// these — never dropped impls — so the generated <c>InjectDependencies</c> bodies of dropped impls never
    /// run. Indices stored in <see cref="Sparse"/>/<see cref="SparseList"/> refer to slots in this
    /// array, not in <see cref="Descriptors"/>.
    /// </summary>
    internal BehaviorDescriptor[] SurvivingDescriptors { get; private set; } = Array.Empty<BehaviorDescriptor>();


    internal void Build() {
        var allDescriptors = Runtime.Descriptors;
        var dropped = new bool[allDescriptors.Count];

        // Everything RequiredComponents/ExcludedComponents and ComponentDependencies test against is fixed:
        // the set of component ids in this archetype's signature.
        var presentComponents = new HashSet<int>();
        foreach (var component in Signature.Components) presentComponents.Add(component.Id);

        // Initial pass: component dependencies must be present, every RequiredComponents component
        // must be present, and every ExcludedComponents component must be absent. All static, so a
        // single pass suffices — nothing here can change during the cascade below.
        for (var i = 0; i < allDescriptors.Count; i++) {
            var impl = allDescriptors[i];

            var componentsSatisfied =
                impl.ComponentDependencies.All(dep => presentComponents.Contains(dep.ComponentType.Id)) &&
                impl.RequiredComponents.All(t => presentComponents.Contains(t.Id)) &&
                impl.ExcludedComponents.All(t => !presentComponents.Contains(t.Id));

            if (!componentsSatisfied) dropped[i] = true;
        }

        var dict = new Dictionary<int, List<int>>();
        for (var i = 0; i < allDescriptors.Count; i++) {
            var impl = allDescriptors[i];
            foreach (var interf in impl.Contracts) {
                var interfId = interf.Id;
                if (!dict.TryGetValue(interfId, out var list)) dict[interfId] = list = [];
                list.Add(i);
            }
        }

        if (dict.Count == 0) {
            SurvivingDescriptors = BuildSurvivingDescriptors(allDescriptors, dropped, null);
            return;
        }

        // Fixed-point pass: drop impls whose mandatory (One) behavior dependencies can no
        // longer be satisfied. Behavior availability is the only thing that changes here.
        var changed = true;
        while (changed) {
            changed = false;
            for (var i = 0; i < allDescriptors.Count; i++) {
                if (dropped[i]) continue;
                var impl = allDescriptors[i];
                var depsAvailable = impl.BehaviorDependencies.All(dep =>
                    dep.Cardinality != DependencyCardinality.One ||
                    (dict.TryGetValue(dep.InterfaceType.Id, out var list) && list.Any(j => !dropped[j])));
                if (!depsAvailable) {
                    dropped[i] = true;
                    changed = true;
                }
            }
        }


        var implementationToDenseIndex = new int[allDescriptors.Count];
        SurvivingDescriptors = BuildSurvivingDescriptors(allDescriptors, dropped, implementationToDenseIndex);


        var maxInterfaceId = dict.Keys.Max();
        Sparse = new int[maxInterfaceId + 1];
        Array.Fill(Sparse, -1);
        SparseList = new int[]?[maxInterfaceId + 1];
        SparseUnique = new bool[maxInterfaceId + 1];

        foreach (var interfId in dict.Keys) {
            var acceptableImplIds = dict[interfId].Where(j => !dropped[j]).ToArray();
            if (acceptableImplIds.Length == 0) {
                SparseList[interfId] = null;
                continue;
            }

            SparseList[interfId] = acceptableImplIds.Select(id => implementationToDenseIndex[id]).ToArray();

            var ambiguous = HasAmbiguityOn(acceptableImplIds, out var bestId);
            SparseUnique[interfId] = !ambiguous;
            Sparse[interfId] = implementationToDenseIndex[bestId];
            if (ambiguous) Runtime.RaiseResolutionAmbiguity(this, Signature, interfId);
        }
    }

    private bool HasAmbiguityOn(int[] candidates, out int bestId) {
        bestId = -1;
        var bestSpecificity = int.MinValue;
        var bestPriority = int.MinValue;
        var tieCount = 0;

        foreach (var id in candidates) {
            var impl = Descriptors[id];
            var specificity = impl.RequiredComponents.Count + impl.ExcludedComponents.Count;
            var priority = impl.Priority;

            // Most specific first, then highest priority.
            var cmp = specificity != bestSpecificity
                ? specificity.CompareTo(bestSpecificity)
                : priority.CompareTo(bestPriority);

            if (cmp > 0) {
                bestSpecificity = specificity;
                bestPriority = priority;
                bestId = id;
                tieCount = 1;
            }
            else if (cmp == 0) {
                tieCount++;
            }
        }

        // Ambiguous only when the top candidates tie on both specificity and priority.
        return tieCount > 1;
    }

    /// <summary>
    /// Builds the dense array of surviving (non-dropped) impls, in declaration order. When
    /// <paramref name="implementationToDenseIndex"/> is non-null, also fills it with each survivor's dense
    /// index so the sparse-table construction can remap original-list indices to dense slots.
    /// </summary>
    private static BehaviorDescriptor[] BuildSurvivingDescriptors(
        IReadOnlyList<BehaviorDescriptor> allDescriptors,
        bool[] dropped,
        int[]? implementationToDenseIndex) {
        var dense = new List<BehaviorDescriptor>(allDescriptors.Count);
        for (var i = 0; i < allDescriptors.Count; i++) {
            if (dropped[i]) continue;
            if (implementationToDenseIndex != null) implementationToDenseIndex[i] = dense.Count;
            dense.Add(allDescriptors[i]);
        }
        return dense.ToArray();
    }



    public BehaviorLease Rent() {
        if (Buffer.TryDequeue(out var graph)) return new BehaviorLease(this, graph);
        Runtime.RaisePoolExhausted(this);
        return new BehaviorLease(this, new BehaviorGraph(this));
    }

    public bool HasUniqueBehavior(int contractId) {
        return (uint)contractId < (uint)SparseUnique.Length && SparseUnique[contractId];
    }
}

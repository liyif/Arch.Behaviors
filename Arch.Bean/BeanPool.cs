#region

using Arch.Core;

#endregion

namespace Arch.Bean;

public class BeanPool {
    public BeanPool(
        Beans beans,
        Archetype archetype,
        int bufferSize) {
        Beans = beans;
        World = beans.World;
        Archetype = archetype;
        Signature = archetype.Signature;
        Buffer = new Queue<BeanGraph>(bufferSize);
        ImplMetadata = beans.BeanImpls;
        
        Sparse = [];
        SparseList = [];
        SparseUnique = [];

        Build();

        for (var i = 0; i < bufferSize; i++) Buffer.Enqueue(new BeanGraph(this));
    }

    public Beans Beans { get; }
    public World World { get; internal set; }
    public Signature Signature { get; internal set; }
    public Archetype Archetype { get; internal set; }
    internal Queue<BeanGraph> Buffer { get; }

    internal int[] Sparse { get; private set; }
    internal bool[] SparseUnique { get; private set; }
    internal int[]?[] SparseList { get; private set; }
    internal IReadOnlyList<BeanImplMetadata> ImplMetadata { get; }

    /// <summary>
    /// Surviving (non-dropped) impls in dense order. <see cref="BeanGraph"/> instantiates exactly
    /// these — never dropped impls — so the generated <c>Wire</c> bodies of dropped impls never
    /// run. Indices stored in <see cref="Sparse"/>/<see cref="SparseList"/> refer to slots in this
    /// array, not in <see cref="ImplMetadata"/>.
    /// </summary>
    internal BeanImplMetadata[] DenseImplMetadata { get; private set; } = Array.Empty<BeanImplMetadata>();


    internal void Build() {
        var allImpls = Beans.BeanImpls;
        var dropped = new bool[allImpls.Count];

        // Everything Require/Except and ComponentDependencies test against is fixed:
        // the set of component ids in this archetype's signature.
        var presentComponents = new HashSet<int>();
        foreach (var component in Signature.Components) presentComponents.Add(component.Id);

        // Initial pass: component dependencies must be present, every Require component
        // must be present, and every Except component must be absent. All static, so a
        // single pass suffices — nothing here can change during the cascade below.
        for (var i = 0; i < allImpls.Count; i++) {
            var impl = allImpls[i];

            var componentsSatisfied =
                impl.ComponentDependencies.All(dep => presentComponents.Contains(dep.ComponentType.Id)) &&
                impl.Require.All(t => presentComponents.Contains(t.Id)) &&
                impl.Except.All(t => !presentComponents.Contains(t.Id));

            if (!componentsSatisfied) dropped[i] = true;
        }

        var dict = new Dictionary<int, List<int>>();
        for (var i = 0; i < allImpls.Count; i++) {
            var impl = allImpls[i];
            foreach (var interf in impl.ImplementedInterfaces) {
                var interfId = interf.Id;
                if (!dict.TryGetValue(interfId, out var list)) dict[interfId] = list = [];
                list.Add(i);
            }
        }

        if (dict.Count == 0) {
            DenseImplMetadata = BuildDenseImpls(allImpls, dropped, null);
            return;
        }

        // Fixed-point pass: drop impls whose mandatory (One) bean dependencies can no
        // longer be satisfied. Bean availability is the only thing that changes here.
        var changed = true;
        while (changed) {
            changed = false;
            for (var i = 0; i < allImpls.Count; i++) {
                if (dropped[i]) continue;
                var impl = allImpls[i];
                var depsAvailable = impl.Dependencies.All(dep =>
                    dep.Cardinality != BeanDependency.CardinalityEnum.One ||
                    (dict.TryGetValue(dep.InterfaceType.Id, out var list) && list.Any(j => !dropped[j])));
                if (!depsAvailable) {
                    dropped[i] = true;
                    changed = true;
                }
            }
        }


        var implIdToDense = new int[allImpls.Count];
        DenseImplMetadata = BuildDenseImpls(allImpls, dropped, implIdToDense);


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

            SparseList[interfId] = acceptableImplIds.Select(id => implIdToDense[id]).ToArray();

            var ambiguous = HasAmbiguityOn(acceptableImplIds, out var bestId);
            SparseUnique[interfId] = !ambiguous;
            Sparse[interfId] = implIdToDense[bestId];
            if (ambiguous) Beans.InvokeOnImplAmbiguity(this, Signature, interfId);
        }
    }
    
    private bool HasAmbiguityOn(int[] candidates, out int bestId) {
        bestId = -1;
        var bestSpecificity = int.MinValue;
        var bestPriority = int.MinValue;
        var tieCount = 0;

        foreach (var id in candidates) {
            var impl = ImplMetadata[id];
            var specificity = impl.Require.Count + impl.Except.Count;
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
    /// <paramref name="implIdToDense"/> is non-null, also fills it with each survivor's dense
    /// index so the sparse-table construction can remap original-list indices to dense slots.
    /// </summary>
    private static BeanImplMetadata[] BuildDenseImpls(
        IReadOnlyList<BeanImplMetadata> allImpls,
        bool[] dropped,
        int[]? implIdToDense) {
        var dense = new List<BeanImplMetadata>(allImpls.Count);
        for (var i = 0; i < allImpls.Count; i++) {
            if (dropped[i]) continue;
            if (implIdToDense != null) implIdToDense[i] = dense.Count;
            dense.Add(allImpls[i]);
        }
        return dense.ToArray();
    }



    public BeanCursor Rent() {
        if (Buffer.TryDequeue(out var graph)) return new BeanCursor(this, graph);
        Beans.InvokeOnPoolOverflow(this);
        return new BeanCursor(this, new BeanGraph(this));
    }

    public bool HasUniqueBeanImpl(int beanId) {
        return Sparse.Length > beanId && Sparse[beanId] != -1;
    }
}
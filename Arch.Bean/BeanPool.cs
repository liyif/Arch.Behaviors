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


    internal void Build() {
        var allImpls = Beans.BeanImpls;
        var dropped = new bool[allImpls.Count];

        var componentTypeComparer = EqualityComparer<ComponentType>.Create((l, r) => l.Id.Equals(r.Id));
        for (var i = 0; i < allImpls.Count; i++) {
            var impl = allImpls[i];
            if (!impl.ComponentDependencies.All(dep => Signature.Components.Contains(
                    new ComponentType(dep.ComponentType.Id, 0 // dummy byteSize
                    ), componentTypeComparer
                )))
                dropped[i] = true;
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
            Sparse = [];
            SparseList = [];
            SparseUnique = [];
            return;
        }

        var presentComponents = new HashSet<int>();
        foreach (var component in Signature.Components) presentComponents.Add(component.Id);

        bool InterfaceAvailable(int id) =>
            dict.TryGetValue(id, out var list) && list.Any(j => !dropped[j]);

        bool IsPresent(TypeId type) =>
            typeof(IBean).IsAssignableFrom(type.Type)
                ? InterfaceAvailable(type.Id)
                : presentComponents.Contains(type.Id);

        var changed = true;
        while (changed) {
            changed = false;
            for (var i = 0; i < allImpls.Count; i++) {
                if (dropped[i]) continue;
                var impl = allImpls[i];

                // Require/Except must both hold, evaluated against the current survivor set.
                var conditionsMet =
                    impl.Require.All(IsPresent) &&
                    impl.Except.All(t => !IsPresent(t));

                var depsAvailable = impl.Dependencies.All(dep =>
                    dep.Cardinality != BeanDependency.CardinalityEnum.One ||
                    InterfaceAvailable(dep.InterfaceType.Id));

                if (!conditionsMet || !depsAvailable) {
                    dropped[i] = true;
                    changed = true;
                }
            }
        }

        var maxInterfaceId = dict.Keys.Max();
        Sparse = new int[maxInterfaceId + 1];
        Array.Fill(Sparse, -1);
        SparseList = new int[]?[maxInterfaceId + 1];
        SparseUnique = new bool[maxInterfaceId + 1];

        List<BeanImplMetadata> denseImpl = new();
        var implIdToDense = new int[allImpls.Count];
        for (var i = 0; i < allImpls.Count; i++) {
            if (dropped[i]) continue;
            var impl = allImpls[i];
            implIdToDense[i] = denseImpl.Count;
            denseImpl.Add(impl);
        }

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

    private bool HasAmbiguityOn(int interfaceId, IEnumerable<int> acceptableImplIds, out int bestId) {
        //var ids = acceptableImplIds.ToArray();
        throw new NotImplementedException();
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
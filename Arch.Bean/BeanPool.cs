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

        Build();

        for (var i = 0; i < bufferSize; i++) Buffer.Enqueue(new BeanGraph(this));
    }

    public Beans Beans { get; }
    public World World { get; internal set; }
    public Signature Signature { get; internal set; }
    public Archetype Archetype { get; internal set; }
    internal Queue<BeanGraph> Buffer { get; }

    internal int[] Sparse { get; private set; }
    internal int[]?[] SparseList { get; private set; }
    internal BeanImplMetadata[] ImplMetadata { get; }


    internal void Build() {
        var allImpls = Beans.BeanImpls;
        var dropped = new bool[allImpls.Count];

        //TODO do fixed-point enumeration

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
            return;
        }

        var outerChanged = true;
        while (outerChanged) {
            outerChanged = false;
            var innerChanged = true;
            while (innerChanged) {
                innerChanged = false;
                for (var i = 0; i < allImpls.Count; i++) {
                    if (dropped[i]) continue;
                    var impl = allImpls[i];
                    var available = impl.Dependencies.All(dep =>
                        dep.Cardinality != BeanDependency.CardinalityEnum.One ||
                        (dict.TryGetValue(dep.InterfaceType.Id, out var list) && list.Any(j => !dropped[j])));
                    if (!available) {
                        dropped[i] = true;
                        innerChanged = true;
                    }
                }
            }

            for (var i = 0; i < allImpls.Count; i++) {
                if (dropped[i]) continue;
                var impl = allImpls[i];
                var available = impl.Dependencies.All(dep =>
                    dep.Cardinality == BeanDependency.CardinalityEnum.Many ||
                    !HasAmbiguityOn(dep.InterfaceType.Id,
                        (dict.TryGetValue(dep.InterfaceType.Id, out var list) ? list : []).Where(j => !dropped[j]),
                        out _));
                if (!available) {
                    dropped[i] = true;
                    outerChanged = true;
                }
            }
        }

        var maxInterfaceId = dict.Keys.Max();
        Sparse = new int[maxInterfaceId + 1];
        Array.Fill(Sparse, -1);
        SparseList = new int[]?[maxInterfaceId + 1];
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
            if (acceptableImplIds.Length == 0)
                SparseList[interfId] = null;
            else
                SparseList[interfId] = acceptableImplIds.Select(id => implIdToDense[id]).ToArray();

            if (!HasAmbiguityOn(interfId, acceptableImplIds, out var bestId))
                Sparse[interfId] = implIdToDense[bestId];
            else Sparse[interfId] = -1;
        }
    }

    private bool HasAmbiguityOn(int interfaceId, IEnumerable<int> acceptableImplIds, out int bestId) {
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
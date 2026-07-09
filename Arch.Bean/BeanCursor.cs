#region

using System.Runtime.CompilerServices;
using Arch.Core;

#endregion

namespace Arch.Bean;

public ref struct BeanCursor : IDisposable {
    internal BeanPool Pool { get; }
    internal BeanGraph Graph { get; }

    internal BeanCursor(BeanPool pool, BeanGraph graph) {
        Pool = pool;
        Graph = graph;
    }

    public void Dispose() {
        Pool.Buffer.Enqueue(Graph);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasUniqueBeanImpl(int beanId) {
        return Graph.HasUniqueBeanImpl(beanId);
    }

    // Aligned with Arch's design: no security checks are performed here.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBean GetBean(int beanId) {
        return Graph.GetBean(beanId);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TBean GetBean<TBean>() where TBean : IBean {
        return Graph.GetBean<TBean>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<IBean> GetBeanList(int beanId) {
        return Graph.GetBeanList(beanId);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<TBean> GetBeanList<TBean>() where TBean : IBean {
        return Graph.GetBeanList<TBean>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BeanCursor Bind(int chunkIndex) {
        Graph.Bind(chunkIndex);
        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BeanCursor Relocate(int entityIndex) {
        Graph.Relocate(entityIndex);
        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BeanCursor Locate(Entity entity) {
        Graph.Locate(entity);
        return this;
    }
}
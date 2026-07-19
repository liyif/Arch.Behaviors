#region

using System.Runtime.CompilerServices;
using Arch.Core;

#endregion

namespace Arch.Bean;

public class BeanGraph {
    public BeanGraph(BeanPool pool) {
        Pool = pool;
        Context = new BeanContext(this);

        // Instantiate only surviving (non-dropped) impls; dropped impls' generated `Wire` bodies
        // would otherwise call GetBean / GetBeanList on interfaces with no surviving provider and
        // throw IndexOutOfRangeException. Sparse / SparseList indices are dense and line up with
        // the order of `DenseImplMetadata`.
        Beans = pool.DenseImplMetadata.Select(metadata => metadata.Factory(Context)).ToArray();
        foreach (var bean in Beans) bean.Wire(this);
    }

    public BeanPool Pool { get; }
    public BeanContext Context { get; internal set; }
    public BeanBase[] Beans { get; internal set; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasUniqueBeanImpl(int beanId) {
        return Pool.Sparse.Length > beanId && Pool.SparseUnique[beanId] ;
    }

    // Aligned with Arch's design: no security checks are performed here.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBean GetBean(int beanId) {
        return Beans[Pool.Sparse[beanId]];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IBean? TryGetBean(int beanId) {
        if (Pool.Sparse.Length > beanId && Pool.Sparse[beanId] != -1) return Beans[Pool.Sparse[beanId]];
        return null;
    }

    public TBean? TryGetBean<TBean>() where TBean : IBean {
        var bean = TryGetBean(BeanRegistry<TBean>.Id);
        return bean is TBean bean1 ? bean1 : default;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TBean GetBean<TBean>() where TBean : IBean {
        return (TBean)GetBean(BeanRegistry<TBean>.Id);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<IBean> GetBeanList(int beanId) {
        var list = Pool.SparseList.Length > beanId ? Pool.SparseList[beanId] : null;
        if (list is null) return Array.Empty<IBean>();
        //TODO use caches. 
        return list.Select(i => Beans[i]).ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<TBean> GetBeanList<TBean>() where TBean : IBean {
        var beanId = BeanRegistry<TBean>.Id;
        var list = Pool.SparseList.Length > beanId ? Pool.SparseList[beanId] : null;
        if (list is null) return Array.Empty<TBean>();
        //TODO use caches. 
        return list.Select(i => Beans[i]).Cast<TBean>().ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Bind(int chunkIndex) {
        Context.ChunkIndex = chunkIndex;
        Context.EntityIndex = 0;
        ref var chunk = ref Context.Archetype.GetChunk(chunkIndex);
        foreach (var bean in Beans) bean.Bind(ref chunk);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Relocate(int entityIndex) {
        Context.EntityIndex = entityIndex;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Locate(Entity entity) {
        var data = Context.World.GetEntityData(entity);
        Bind(data.Slot.ChunkIndex);
        Relocate(data.Slot.Index);
    }
}
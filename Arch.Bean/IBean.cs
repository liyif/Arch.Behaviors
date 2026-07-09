#region

using Arch.Core;

#endregion

namespace Arch.Bean;

public interface IBean {
    BeanContext Context { get; }

#if CSHARP_11_OR_GREATER
    static abstract BeanImplMetadata Metadata { get; }
#endif
}

public abstract class BeanBase : IBean {
    protected internal BeanBase(BeanContext context) {
        Context = context;
    }

    public BeanContext Context { get; }

    protected internal abstract void Bind(ref Chunk chunk);
    protected internal abstract void Relocate(int slot);
    protected internal abstract void Wire(BeanGraph beanGraph);
}
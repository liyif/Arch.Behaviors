#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public interface IBehavior {
    BehaviorBindingContext Binding { get; }

#if CSHARP_11_OR_GREATER
    static abstract BehaviorDescriptor Descriptor { get; }
#endif
}

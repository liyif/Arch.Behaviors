#region

#endregion

namespace Arch.Behaviors;

public struct ComponentRef<TComponent> {
    private TComponent[] _array;
    private BehaviorBindingContext _binding;

    public ComponentRef(TComponent[] array, BehaviorBindingContext binding) {
        _array = array;
        _binding = binding;
    }

    public ref TComponent Value => ref _array[_binding.EntityIndex];
}

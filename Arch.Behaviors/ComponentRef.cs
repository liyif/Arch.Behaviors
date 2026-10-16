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

    public ref TComponent Value {
        get {
            if (_binding is null) throw new InvalidOperationException("InvalidBinding: Component reference has not been bound.");
            _binding.EnsureBound();
            return ref _array[_binding.EntityIndex];
        }
    }
}

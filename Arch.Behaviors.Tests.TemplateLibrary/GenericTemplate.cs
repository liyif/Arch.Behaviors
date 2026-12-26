using Arch.Behaviors.Attributes;

namespace Arch.Behaviors.Tests.TemplateLibrary;

public interface IValue<T> : IBehavior {
    ref T Value { get; }
}

[Behavior, BehaviorPriority(6), ExcludesComponent(typeof(ExternalExcludedComponent))]
public abstract partial class ValueTemplate<T> : BehaviorBase where T : struct {
    [FromComponent] private ComponentRef<T> _component;
    public ref T Value => ref _component.Value;
}

public abstract class ValueUtility<T> : ValueTemplate<T>, IValue<T> where T : struct {
    protected ValueUtility(BehaviorBindingContext context) : base(context) { }
}

[Behavior]
public partial class ValueBehavior<T> : ValueUtility<T> where T : struct { }

public interface IValueReader<T> : IBehavior {
    T Read();
    bool Connected { get; }
}

[Behavior]
public sealed partial class ReaderBehavior<T, TResource> : BehaviorBase, IValueReader<T>
    where T : struct where TResource : class {
    [FromBehavior] private IValue<T> _value;
    [FromBehavior] private IValue<T>? _optional;
    [FromBehavior] private IReadOnlyList<IValue<T>> _many;
    [FromResource] private TResource _resource;
    [FromService] private IComparer<T> _comparer;
    public T Read() => _value.Value;
    public bool Connected => _optional == _value && _many.Count == 1 && _many[0] == _value
        && _resource != null && _comparer != null;
}

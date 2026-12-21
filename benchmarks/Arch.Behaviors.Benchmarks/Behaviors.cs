using Arch.Behaviors.Attributes;

namespace Arch.Behaviors.Benchmarks;

public struct Value { public int X; }
public struct Auxiliary { public int X; }
public struct Tag0; public struct Tag1; public struct Tag2; public struct Tag3; public struct Tag4;
public struct Tag5; public struct Tag6; public struct Tag7; public struct Tag8;
public interface IProbe : IBehavior { void Touch(); }
public interface ILeaf : IBehavior { int Step { get; } }
public interface IEffect : IBehavior;
public interface IAbsent : IBehavior { int Step { get; } }
public sealed class Counters { public int Created, Disposed, ProviderCalls; }
public sealed class Options { public int Delta = 1; }
public sealed class Service { public int Delta = 1; }
public sealed class Provider(Counters counters, int delta = 1) : IServiceProvider {
    public object? GetService(Type type) { counters.ProviderCalls++; return type == typeof(Service) ? new Service { Delta = delta } : null; }
}

[Behavior(AutoRegister = false)]
public sealed partial class ProbeBehavior : BehaviorBase, IProbe, IDisposable {
    [FromComponent] private ComponentRef<Value> _value;
    public Counters? Counters { get; set; }
    public void Touch() => _value.Value.X++;
    public void Dispose() { if (Counters is { } counters) counters.Disposed++; }
}
[Behavior(AutoRegister = false)]
public abstract partial class ResourceTemplate : BehaviorBase {
    [FromResource] private Options _options;
    [FromService] private Service _service;
    protected Options Options => _options;
    protected Service Service => _service;
    protected int Delta => _options.Delta + _service.Delta;
}
[Behavior(AutoRegister = false)]
public abstract partial class PositionedTemplate : ResourceTemplate {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
    protected void Advance(int delta) { _value.Value.X += delta; _auxiliary.Value.X++; }
}
[Behavior(AutoRegister = false)]
public sealed partial class CompositeBehavior : PositionedTemplate, IProbe {
    [FromBehavior] private ILeaf _one;
    [FromBehavior] private IAbsent? _optional;
    [FromBehavior] private IReadOnlyList<IEffect> _many;
    [FromBehavior(RequireAll = true)] private IReadOnlyList<IEffect> _all;
    public void Touch() => Advance(Delta + _one.Step + (_optional?.Step ?? 0) + _many.Count + _all.Count);
    // References remain valid only while the caller holds this graph's lease.
    internal CompositeArchQuery CreateArchQuery() => new(Options, Service, (LeafBehavior)_one, _optional,
        _many.ToArray(),
        _all.ToArray());
}
[Behavior(AutoRegister = false)]
public sealed partial class LeafBehavior : BehaviorBase, ILeaf { public int Step => 1; }
[Behavior(AutoRegister = false)]
public sealed partial class FirstEffectBehavior : BehaviorBase, IEffect;
[Behavior(AutoRegister = false)]
public sealed partial class SecondEffectBehavior : BehaviorBase, IEffect;
[Behavior(AutoRegister = false)]
public sealed partial class AsyncBehavior : BehaviorBase, IProbe, IAsyncDisposable {
    public Counters? Counters { get; set; }
    public void Touch() { }
    public ValueTask DisposeAsync() { if (Counters is { } counters) counters.Disposed++; return default; }
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding1Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding2Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding3Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding4Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding5Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding6Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding7Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding8Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding9Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding10Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding11Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding12Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding13Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding14Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}
[Behavior(AutoRegister = false)]
public sealed partial class Binding15Behavior : BehaviorBase, IEffect {
    [FromComponent] private ComponentRef<Value> _value;
    [FromComponent] private ComponentRef<Auxiliary> _auxiliary;
}

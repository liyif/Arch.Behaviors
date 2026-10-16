#region

using Arch.Behaviors.Attributes;
using Arch.Core;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

internal struct ComponentA { public int V; }
internal struct ComponentB { public int V; }
internal struct ComponentC { public int V; }
internal struct ComponentD { public int V; }

internal interface ITestBehaviorA : IBehavior;
internal interface ITestBehaviorB : IBehavior;
internal interface ITestBehaviorC : IBehavior;
internal interface IComponentValue : IBehavior { int V { get; } }

internal interface IAmbiguousBehavior : IBehavior;

// Ambiguity scenario: two equally-specific impls of IAmbiguousBehavior, no priority tiebreak.
[Behavior]
[RequiresComponent(typeof(ComponentA))]
internal sealed partial class FirstAmbiguousBehavior : BehaviorBase, IAmbiguousBehavior;

[Behavior]
[RequiresComponent(typeof(ComponentA))]
internal sealed partial class SecondAmbiguousBehavior : BehaviorBase, IAmbiguousBehavior;

// Cascade scenario: A depends One on B; B requires ComponentB; B drops → A drops.
[Behavior]
internal sealed partial class CascadeDependentBehavior : BehaviorBase, ITestBehaviorA {
    [FromBehavior] private ITestBehaviorB _dep;
}

[Behavior]
[RequiresComponent(typeof(ComponentB))]
internal sealed partial class CascadeProviderBehavior : BehaviorBase, ITestBehaviorB;

// Optional / Many never drop.
internal interface IUnprovidedBehavior : IBehavior;

[Behavior]
internal sealed partial class OptionalConsumerBehavior : BehaviorBase, ITestBehaviorA {
    [FromBehavior] private IUnprovidedBehavior? _opt;
}

[Behavior]
internal sealed partial class CollectionConsumerBehavior : BehaviorBase, ITestBehaviorB {
    [FromBehavior] private IReadOnlyList<IUnprovidedBehavior> _many;
}

// Specificity: ComponentSpecificBehavior requires ComponentC (specificity 1); UnconstrainedBehavior has no [RequiresComponent] (specificity 0).
// Both survive on a {ComponentC} archetype; ComponentSpecificBehavior wins on specificity.
[Behavior]
[RequiresComponent(typeof(ComponentC))]
[BehaviorPriority(0)]
internal sealed partial class ComponentSpecificBehavior : BehaviorBase, ITestBehaviorC;

[Behavior]
[BehaviorPriority(0)]
internal sealed partial class UnconstrainedBehavior : BehaviorBase, ITestBehaviorC;

// Priority scenario: two equally-specific impls, priority 0 vs 5.
internal interface IPrioritizedBehavior : IBehavior;

[Behavior]
[RequiresComponent(typeof(ComponentA))]
[BehaviorPriority(0)]
internal sealed partial class LowPriorityBehavior : BehaviorBase, IPrioritizedBehavior;

[Behavior]
[RequiresComponent(typeof(ComponentA))]
[BehaviorPriority(5)]
internal sealed partial class HighPriorityBehavior : BehaviorBase, IPrioritizedBehavior;

// Multiple-aggregation: two [RequiresComponent] attributes that both must be present.
[Behavior]
[RequiresComponent(typeof(ComponentC))]
[RequiresComponent(typeof(ComponentD))]
internal sealed partial class MultipleRequirementsBehavior : BehaviorBase, ITestBehaviorC;

// Through-behavior: a [FromComponent] behavior exposes the bound value via its interface.
[Behavior]
[RequiresComponent(typeof(ComponentA))]
internal sealed partial class ComponentValueBehavior : BehaviorBase, IComponentValue {
    [FromComponent] private ComponentRef<ComponentA> _a;
    public int V => _a.Value.V;
}

internal interface IRegistrationProbe : IBehavior;

[Behavior]
internal sealed partial class RegistrationProbeBehavior : BehaviorBase, IRegistrationProbe;

internal interface IParentValue : IBehavior { int V { get; } }
internal interface IChildValue : IParentValue;
internal interface IParentValueReader : IBehavior { int Read(); }

[Behavior]
internal sealed partial class ChildValueBehavior : BehaviorBase, IChildValue {
    [FromComponent] private ComponentRef<ComponentA> _value;
    public int V => _value.Value.V;
}

[Behavior]
internal sealed partial class ParentValueReaderBehavior : BehaviorBase, IParentValueReader {
    [FromBehavior] private IParentValue _parent;
    public int Read() => _parent.V;
}

internal interface ILeftValue : IParentValue;
internal interface IRightValue : IParentValue;
internal interface IDiamondValue : ILeftValue, IRightValue;

[Behavior]
internal sealed partial class DiamondValueBehavior : BehaviorBase, IDiamondValue, IParentValue {
    [FromComponent] private ComponentRef<ComponentA> _value;
    public int V => _value.Value.V;
}


[Behavior(AutoRegister = false)]
internal sealed partial class LateRegistrationProbeBehavior : BehaviorBase, IRegistrationProbe;

internal struct RegistrationComponent;
internal struct OtherRegistrationComponent;

#region

using Arch.Behaviors.Attributes;
using Arch.Core;

#endregion

namespace Arch.Behaviors.Tests.Fixtures;

internal struct TestTile { public int X; }

internal struct ExcludedComponent { public int Y; }

internal sealed class TestResource(int value) { public int Value => value; }

internal interface IPlainBehavior : IBehavior;
internal interface IComponentBindingShape : IBehavior { int C { get; } }
internal interface ISingleInjectionShape : IBehavior;
internal interface ICollectionInjectionShape : IBehavior;
internal interface IResourceInjectionShape : IBehavior {
    int? RNotNull { get; }
    int? ROpt { get; }
}

// Plain. Carrier for the [ExcludesComponent] discriminator (Q20 in the spec: [ExcludesComponent] rides on the plain impl).
[Behavior]
[ExcludesComponent(typeof(ExcludedComponent))]
internal sealed partial class PlainBehavior : BehaviorBase, IPlainBehavior;

// [FromComponent] + folded [BehaviorPriority] + folded [RequiresComponent].
[Behavior]
[RequiresComponent(typeof(TestTile))]
[BehaviorPriority(7)]
internal sealed partial class ComponentBoundBehavior : BehaviorBase, IComponentBindingShape {
    [FromComponent] private ComponentRef<TestTile> _c;
    public int C => _c.Value.X;
}

// [FromBehavior] One.
[Behavior]
internal sealed partial class RequiredDependencyBehavior : BehaviorBase, ISingleInjectionShape {
    [FromBehavior] private IComponentBindingShape _dep;
}

// [FromBehavior] Optional. Same interface IComponentBindingShape — Optional means zero or one.
[Behavior]
internal sealed partial class OptionalDependencyBehavior : BehaviorBase, ISingleInjectionShape {
    [FromBehavior] private IComponentBindingShape? _depOpt;
}

// [FromBehavior] Many / IReadOnlyList<T>.
[Behavior]
internal sealed partial class ListDependencyBehavior : BehaviorBase, ICollectionInjectionShape {
    [FromBehavior] private IReadOnlyList<IComponentBindingShape> _deps;
}

// [FromBehavior] Many / T[] — distinct generated InjectDependencies code (Enumerable.ToArray wrap).
[Behavior]
internal sealed partial class ArrayDependencyBehavior : BehaviorBase, ICollectionInjectionShape {
    [FromBehavior] private IComponentBindingShape[] _depsArr;
}

// [FromBehavior] Many / IReadOnlyList<T>? — pins the spec-gap behavior: the ? on a collection
// is silently ignored and the field is classified as Cardinality.Many exactly like its
// non-nullable counterpart. Generator emits `graph.GetBehaviors<TContract>()` (Array.Empty<TContract>() when
// no provider), so the field is never assigned null operationally.
[Behavior]
internal sealed partial class NullableListDependencyBehavior : BehaviorBase, ICollectionInjectionShape {
    [FromBehavior] private IReadOnlyList<IComponentBindingShape>? _depsNullable;
}

// [FromBehavior] Many / T[]? — same Many pinning as the nullable-list variant; fields are
// classified Cardinality.Many and the ? is operationally meaningless. Kept as a separate
// impl from the list variant because the generated InjectDependencies body (Enumerable.ToArray wrap)
// is a distinct code path.
[Behavior]
internal sealed partial class NullableArrayDependencyBehavior : BehaviorBase, ICollectionInjectionShape {
    [FromBehavior] private IComponentBindingShape[]? _depsArrNullable;
}

// [FromResource] non-nullable + nullable variant on a single behavior.
[Behavior]
[RequiresComponent(typeof(ResourceTestComponent))]
internal sealed partial class ResourceInjectedBehavior : BehaviorBase, IResourceInjectionShape {
    [FromResource] private TestResource _r;
    [FromResource] private TestResource? _rOpt;
    public int? RNotNull => _r?.Value;
    public int? ROpt => _rOpt?.Value;
}

internal struct ResourceTestComponent;

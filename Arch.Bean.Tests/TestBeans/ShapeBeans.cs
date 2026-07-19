#region

using Arch.Bean.Attributes;
using Arch.Core;

#endregion

namespace Arch.Bean.Tests.TestBeans;

internal struct Tile { public int X; }

internal struct Discard { public int Y; }

internal sealed class R(int value) { public int Value => value; }

internal interface IPlain : IBean;
internal interface IComponentShape : IBean { int C { get; } }
internal interface IOneShape : IBean;
internal interface IManyShape : IBean;
internal interface IResourceShape : IBean {
    int? RNotNull { get; }
    int? ROpt { get; }
}

// Plain. Carrier for the [Except] discriminator (Q20 in the spec: [Except] rides on the plain impl).
[Bean]
[Except(typeof(Discard))]
internal sealed partial class PlainBean : BeanBase, IPlain;

// [Component] + folded [Priority] + folded [Require].
[Bean]
[Require(typeof(Tile))]
[Priority(7)]
internal sealed partial class ComponentBean : BeanBase, IComponentShape {
    [Component] private Ref<Tile> _c;
    public int C => _c.Value.X;
}

// [Autowired] One.
[Bean]
internal sealed partial class AutowiredOneBean : BeanBase, IOneShape {
    [Autowired] private IComponentShape _dep;
}

// [Autowired] Optional. Same interface IComponentShape — Optional means zero or one.
[Bean]
internal sealed partial class AutowiredOptionalBean : BeanBase, IOneShape {
    [Autowired] private IComponentShape? _depOpt;
}

// [Autowired] Many / IReadOnlyList<T>.
[Bean]
internal sealed partial class AutowiredManyListBean : BeanBase, IManyShape {
    [Autowired] private IReadOnlyList<IComponentShape> _deps;
}

// [Autowired] Many / T[] — distinct generated Wire code (Enumerable.ToArray wrap).
[Bean]
internal sealed partial class AutowiredManyArrayBean : BeanBase, IManyShape {
    [Autowired] private IComponentShape[] _depsArr;
}

// [Autowired] Many / IReadOnlyList<T>? — pins the spec-gap behavior: the ? on a collection
// is silently ignored and the field is classified as Cardinality.Many exactly like its
// non-nullable counterpart. Generator emits `graph.GetBeanList<TI>()` (Array.Empty<TI>() when
// no provider), so the field is never assigned null operationally.
[Bean]
internal sealed partial class AutowiredManyNullableListBean : BeanBase, IManyShape {
    [Autowired] private IReadOnlyList<IComponentShape>? _depsNullable;
}

// [Autowired] Many / T[]? — same Many pinning as the nullable-list variant; fields are
// classified Cardinality.Many and the ? is operationally meaningless. Kept as a separate
// impl from the list variant because the generated Wire body (Enumerable.ToArray wrap)
// is a distinct code path.
[Bean]
internal sealed partial class AutowiredManyNullableArrayBean : BeanBase, IManyShape {
    [Autowired] private IComponentShape[]? _depsArrNullable;
}

// [Resource] non-nullable + nullable variant on a single bean.
[Bean]
internal sealed partial class ResourceBean : BeanBase, IResourceShape {
    [Resource] private R _r;
    [Resource] private R? _rOpt;
    public int? RNotNull => _r?.Value;
    public int? ROpt => _rOpt?.Value;
}
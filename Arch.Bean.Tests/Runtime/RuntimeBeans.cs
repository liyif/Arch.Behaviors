#region

using Arch.Bean.Attributes;
using Arch.Core;

#endregion

namespace Arch.Bean.Tests.Runtime;

internal struct CompA { public int V; }
internal struct CompB { public int V; }
internal struct CompC { public int V; }
internal struct CompD { public int V; }

internal interface IBeanA : IBean;
internal interface IBeanB : IBean;
internal interface IBeanC : IBean;
internal interface ICompABean : IBean { int V { get; } }

internal interface IAmb : IBean;

// Ambiguity scenario: two equally-specific impls of IAmb, no priority tiebreak.
[Bean]
[Require(typeof(CompA))]
internal sealed partial class AmbSiblingOne : BeanBase, IAmb;

[Bean]
[Require(typeof(CompA))]
internal sealed partial class AmbSiblingTwo : BeanBase, IAmb;

// Cascade scenario: A depends One on B; B requires CompB; B drops → A drops.
[Bean]
internal sealed partial class CascadeA : BeanBase, IBeanA {
    [Autowired] private IBeanB _dep;
}

[Bean]
[Require(typeof(CompB))]
internal sealed partial class CascadeB : BeanBase, IBeanB;

// Optional / Many never drop.
internal interface IAbs : IBean;

[Bean]
internal sealed partial class HasOptional : BeanBase, IBeanA {
    [Autowired] private IAbs? _opt;
}

[Bean]
internal sealed partial class HasMany : BeanBase, IBeanB {
    [Autowired] private IReadOnlyList<IAbs> _many;
}

// Specificity: SpecificC requires CompC (specificity 1); GenericC has no [Require] (specificity 0).
// Both survive on a {CompC} archetype; SpecificC wins on specificity.
[Bean]
[Require(typeof(CompC))]
[Priority(0)]
internal sealed partial class SpecificC : BeanBase, IBeanC;

[Bean]
[Priority(0)]
internal sealed partial class GenericC : BeanBase, IBeanC;

// Priority scenario: two equally-specific impls, priority 0 vs 5.
internal interface IPrioBean : IBean;

[Bean]
[Require(typeof(CompA))]
[Priority(0)]
internal sealed partial class PrioLow : BeanBase, IPrioBean;

[Bean]
[Require(typeof(CompA))]
[Priority(5)]
internal sealed partial class PrioHigh : BeanBase, IPrioBean;

// Multiple-aggregation: two [Require] attributes that both must be present.
[Bean]
[Require(typeof(CompC))]
[Require(typeof(CompD))]
internal sealed partial class RequireAggregator : BeanBase, IBeanC;

// Through-behavior: a [Component] bean exposes the bound value via its interface.
[Bean]
[Require(typeof(CompA))]
internal sealed partial class CompABean : BeanBase, ICompABean {
    [Component] private Ref<CompA> _a;
    public int V => _a.Value.V;
}
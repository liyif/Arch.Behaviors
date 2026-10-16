#region

using Arch.Behaviors.Tests.Fixtures;
using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Generator;

/// <summary>
/// Per the spec: "verify that valid Behavior types are generated and registered."
/// Each shape gets two clauses: (i) registered — BehaviorCatalog has an entry whose Type matches;
/// (ii) right shape — the discriminator fields on Descriptor that distinguish this shape.
///</summary>
public class BehaviorGenerationTests {
    private static BehaviorDescriptor DescriptorFor<T>() where T : IBehavior =>
        BehaviorCatalog.Descriptors.Single(m => m.Type == typeof(T));

    // ── Plain ──────────────────────────────────────────────────────────────────
    [Fact]
    public void Plain_behavior_is_registered_with_default_descriptor() {
        var m = DescriptorFor<PlainBehavior>();
        m.Factory.Should().NotBeNull();
        m.Priority.Should().Be(0);
        m.BehaviorDependencies.Should().BeEmpty();
        m.ComponentDependencies.Should().BeEmpty();
        m.Contracts.Should().ContainSingle()
            .Which.Id.Should().Be(BehaviorContract<IPlainBehavior>.Id);
        // [ExcludesComponent] folded onto Plain (spec §"Class-level attributes folded").
        m.ExcludedComponents.Should().ContainSingle()
            .Which.Should().Be(new RegisteredType { Type = typeof(ExcludedComponent), Id = Component<ExcludedComponent>.ComponentType.Id });
        m.RequiredComponents.Should().BeEmpty();
    }

    // ── [FromComponent] ────────────────────────────────────────────────────────────
    // [BehaviorPriority(7)] and [RequiresComponent(typeof(TestTile))] are folded onto this same impl.
    [Fact]
    public void Component_behavior_binds_ComponentRef_T_via_ComponentDependencies() {
        var m = DescriptorFor<ComponentBoundBehavior>();
        m.ComponentDependencies.Should().ContainSingle()
            .Which.Should().Match<ComponentDependency>(d =>
                d.FieldName == "_c" &&
                d.ComponentType.Type == typeof(TestTile));
        // Folded [BehaviorPriority] discriminator.
        m.Priority.Should().Be(7);
        // Folded [RequiresComponent] discriminator.
        m.RequiredComponents.Should().ContainSingle()
            .Which.Should().Be(new RegisteredType { Type = typeof(TestTile), Id = Component<TestTile>.ComponentType.Id });
    }

    // ── [FromBehavior] One ─────────────────────────────────────────────────────────
    [Fact]
    public void BehaviorInjection_One_dependency_emits_cardinality_one() {
        var m = DescriptorFor<RequiredDependencyBehavior>();
        var dep = m.BehaviorDependencies.Should().ContainSingle().Which;
        dep.Cardinality.Should().Be(DependencyCardinality.One);
        dep.InterfaceType.Id.Should().Be(BehaviorContract<IComponentBindingShape>.Id);
        dep.FieldName.Should().Be("_dep");
    }

    // ── [FromBehavior] Optional ────────────────────────────────────────────────────
    [Fact]
    public void BehaviorInjection_Optional_dependency_emits_cardinality_optional() {
        var m = DescriptorFor<OptionalDependencyBehavior>();
        m.BehaviorDependencies.Should().ContainSingle()
            .Which.Cardinality.Should().Be(DependencyCardinality.Optional);
    }

    // ── [FromBehavior] Many / IReadOnlyList ────────────────────────────────────────
    [Fact]
    public void BehaviorInjection_Many_IList_dependency_emits_cardinality_many() {
        var m = DescriptorFor<ListDependencyBehavior>();
        var dep = m.BehaviorDependencies.Should().ContainSingle().Which;
        dep.Cardinality.Should().Be(DependencyCardinality.Many);
        dep.InterfaceType.Id.Should().Be(BehaviorContract<IComponentBindingShape>.Id);
    }

    // ── [FromBehavior] Many / array ─────────────────────────────────────────────────
    // Same Descriptor shape as Many-list; separate test because the generated InjectDependencies body differs
    // (Enumerable.ToArray wrap). A regression in the array wrapping is otherwise invisible.
    [Fact]
    public void BehaviorInjection_Many_Array_dependency_emits_cardinality_many() {
        var m = DescriptorFor<ArrayDependencyBehavior>();
        var dep = m.BehaviorDependencies.Should().ContainSingle().Which;
        dep.Cardinality.Should().Be(DependencyCardinality.Many);
        dep.InterfaceType.Id.Should().Be(BehaviorContract<IComponentBindingShape>.Id);
    }

    // ── [FromResource] ──────────────────────────────────────────────────────────────
    // Discriminator: Resource fields emit InjectDependencies body content, not Descriptor. Assert by constructing
    // the behavior via the Factory + InjectDependencies path and reading the field back through the behavior's property.
    [Fact]
    public void Resource_behavior_picks_up_resource_from_Runtime_resources() {
        var world = World.Create();
        var runtime = new BehaviorRuntime(world,
            resources: new Dictionary<Type, object> { [typeof(TestResource)] = new TestResource(42) },
            descriptors: [ResourceInjectedBehavior.Descriptor]);
        var entity = world.Create(new ResourceTestComponent());
        using var lease = runtime.Borrow(entity);
        var behavior = lease.GetBehavior<IResourceInjectionShape>();
        behavior.RNotNull.Should().Be(42);
        behavior.ROpt.Should().Be(42);
    }

    [Fact]
    public void Required_resource_missing_fails_before_construction() {
        var world = World.Create();
        var runtime = new BehaviorRuntime(world,
            resources: new Dictionary<Type, object>(),
            descriptors: [ResourceInjectedBehavior.Descriptor]);
        var entity = world.Create(new ResourceTestComponent());
        using var lease = runtime.Borrow(entity);
        lease.GetBehaviorStatus<IResourceInjectionShape>().Should().Be(BehaviorAvailability.Unavailable);
        lease.Report.Issues.Should().Contain(x => x.Kind == BehaviorIssueKind.MissingResource && x.DependencyType == typeof(TestResource));
    }

    // ── [FromBehavior] Many / IReadOnlyList<T>? — spec-gap pin (the ? on a collection is silently
    // ignored; the field is classified as Cardinality.Many exactly like IReadOnlyList<TContract>).
    // See AGENTS.md §"Authoring contract".
    [Fact]
    public void BehaviorInjection_Many_nullable_IReadOnlyList_dependency_emits_cardinality_many() {
        var m = DescriptorFor<NullableListDependencyBehavior>();
        var dep = m.BehaviorDependencies.Should().ContainSingle().Which;
        dep.Cardinality.Should().Be(DependencyCardinality.Many);
        dep.InterfaceType.Id.Should().Be(BehaviorContract<IComponentBindingShape>.Id);
        dep.FieldName.Should().Be("_depsNullable");
    }

    // ── [FromBehavior] Many / T[]? — same Many pinning as the nullable-list variant; kept separate
    // because the generated InjectDependencies body (Enumerable.ToArray wrap) is a distinct code path.
    [Fact]
    public void BehaviorInjection_Many_nullable_array_dependency_emits_cardinality_many() {
        var m = DescriptorFor<NullableArrayDependencyBehavior>();
        var dep = m.BehaviorDependencies.Should().ContainSingle().Which;
        dep.Cardinality.Should().Be(DependencyCardinality.Many);
        dep.InterfaceType.Id.Should().Be(BehaviorContract<IComponentBindingShape>.Id);
        dep.FieldName.Should().Be("_depsArrNullable");
    }
}

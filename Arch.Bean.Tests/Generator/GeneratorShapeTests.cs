#region

using Arch.Bean.Tests.TestBeans;
using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Bean.Tests.Generator;

/// <summary>
/// Per the spec: "verify that valid Bean types are generated and registered."
/// Each shape gets two clauses: (i) registered — BeanRegistry has an entry whose Type matches;
/// (ii) right shape — the discriminator fields on Metadata that distinguish this shape.
///</summary>
public class GeneratorShapeTests {
    private static BeanImplMetadata MetadataFor<T>() where T : IBean =>
        BeanRegistry.ImplMetadata.Single(m => m.Type == typeof(T));

    // ── Plain ──────────────────────────────────────────────────────────────────
    [Fact]
    public void Plain_bean_is_registered_with_default_metadata() {
        var m = MetadataFor<PlainBean>();
        m.Factory.Should().NotBeNull();
        m.Priority.Should().Be(0);
        m.Dependencies.Should().BeEmpty();
        m.ComponentDependencies.Should().BeEmpty();
        m.ImplementedInterfaces.Should().ContainSingle()
            .Which.Id.Should().Be(BeanRegistry<IPlain>.Id);
        // [Except] folded onto Plain (spec §"Class-level attributes folded").
        m.Except.Should().ContainSingle()
            .Which.Should().Be(new TypeId { Type = typeof(Discard), Id = Component<Discard>.ComponentType.Id });
        m.Require.Should().BeEmpty();
    }

    // ── [Component] ────────────────────────────────────────────────────────────
    // [Priority(7)] and [Require(typeof(Tile))] are folded onto this same impl.
    [Fact]
    public void Component_bean_binds_Ref_T_via_ComponentDependencies() {
        var m = MetadataFor<ComponentBean>();
        m.ComponentDependencies.Should().ContainSingle()
            .Which.Should().Match<BeanComponentDependency>(d =>
                d.Key == "_c" &&
                d.ComponentType.Type == typeof(Tile));
        // Folded [Priority] discriminator.
        m.Priority.Should().Be(7);
        // Folded [Require] discriminator.
        m.Require.Should().ContainSingle()
            .Which.Should().Be(new TypeId { Type = typeof(Tile), Id = Component<Tile>.ComponentType.Id });
    }

    // ── [Autowired] One ─────────────────────────────────────────────────────────
    [Fact]
    public void Autowired_One_dependency_emits_cardinality_one() {
        var m = MetadataFor<AutowiredOneBean>();
        var dep = m.Dependencies.Should().ContainSingle().Which;
        dep.Cardinality.Should().Be(BeanDependency.CardinalityEnum.One);
        dep.InterfaceType.Id.Should().Be(BeanRegistry<IComponentShape>.Id);
        dep.Key.Should().Be("_dep");
    }

    // ── [Autowired] Optional ────────────────────────────────────────────────────
    [Fact]
    public void Autowired_Optional_dependency_emits_cardinality_optional() {
        var m = MetadataFor<AutowiredOptionalBean>();
        m.Dependencies.Should().ContainSingle()
            .Which.Cardinality.Should().Be(BeanDependency.CardinalityEnum.Optional);
    }

    // ── [Autowired] Many / IReadOnlyList ────────────────────────────────────────
    [Fact]
    public void Autowired_Many_IList_dependency_emits_cardinality_many() {
        var m = MetadataFor<AutowiredManyListBean>();
        var dep = m.Dependencies.Should().ContainSingle().Which;
        dep.Cardinality.Should().Be(BeanDependency.CardinalityEnum.Many);
        dep.InterfaceType.Id.Should().Be(BeanRegistry<IComponentShape>.Id);
    }

    // ── [Autowired] Many / array ─────────────────────────────────────────────────
    // Same Metadata shape as Many-list; separate test because the generated Wire body differs
    // (Enumerable.ToArray wrap). A regression in the array wrapping is otherwise invisible.
    [Fact]
    public void Autowired_Many_Array_dependency_emits_cardinality_many() {
        var m = MetadataFor<AutowiredManyArrayBean>();
        var dep = m.Dependencies.Should().ContainSingle().Which;
        dep.Cardinality.Should().Be(BeanDependency.CardinalityEnum.Many);
        dep.InterfaceType.Id.Should().Be(BeanRegistry<IComponentShape>.Id);
    }

    // ── [Resource] ──────────────────────────────────────────────────────────────
    // Discriminator: Resource fields emit Wire body content, not Metadata. Assert by constructing
    // the bean via the Factory + Wire path and reading the field back through the bean's property.
    [Fact]
    public void Resource_bean_picks_up_resource_from_Beans_resources() {
        var world = World.Create();
        var beans = new Beans(world,
            resources: new Dictionary<Type, object> { [typeof(R)] = new R(42) },
            beanImpls: [ResourceBean.Metadata]);
        var entity = world.Create();
        using var cursor = beans.Peek(entity);
        var bean = cursor.GetBean<IResourceShape>();
        bean.RNotNull.Should().Be(42);
        bean.ROpt.Should().Be(42);
    }

    [Fact]
    public void Resource_is_null_when_resource_absent() {
        var world = World.Create();
        var beans = new Beans(world,
            resources: new Dictionary<Type, object>(),
            beanImpls: [ResourceBean.Metadata]);
        var entity = world.Create();
        using var cursor = beans.Peek(entity);
        var bean = cursor.GetBean<IResourceShape>();
        bean.RNotNull.Should().BeNull();
        bean.ROpt.Should().BeNull();
    }

    // ── [Autowired] Many / IReadOnlyList<T>? — spec-gap pin (the ? on a collection is silently
    // ignored; the field is classified as Cardinality.Many exactly like IReadOnlyList<TI>).
    // See AGENTS.md §"Authoring contract".
    [Fact]
    public void Autowired_Many_nullable_IReadOnlyList_dependency_emits_cardinality_many() {
        var m = MetadataFor<AutowiredManyNullableListBean>();
        var dep = m.Dependencies.Should().ContainSingle().Which;
        dep.Cardinality.Should().Be(BeanDependency.CardinalityEnum.Many);
        dep.InterfaceType.Id.Should().Be(BeanRegistry<IComponentShape>.Id);
        dep.Key.Should().Be("_depsNullable");
    }

    // ── [Autowired] Many / T[]? — same Many pinning as the nullable-list variant; kept separate
    // because the generated Wire body (Enumerable.ToArray wrap) is a distinct code path.
    [Fact]
    public void Autowired_Many_nullable_array_dependency_emits_cardinality_many() {
        var m = MetadataFor<AutowiredManyNullableArrayBean>();
        var dep = m.Dependencies.Should().ContainSingle().Which;
        dep.Cardinality.Should().Be(BeanDependency.CardinalityEnum.Many);
        dep.InterfaceType.Id.Should().Be(BeanRegistry<IComponentShape>.Id);
        dep.Key.Should().Be("_depsArrNullable");
    }
}
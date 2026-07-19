#region

using Arch.Bean.Tests.Runtime;
using Arch.Bean.Tests.TestBeans;
using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Bean.Tests.Runtime;

/// <summary>
/// Per spec §"BeanPool.Build": assert pool resolution outcomes via the public
/// <c>BeanPool.HasUniqueBeanImpl(int)</c> surface and the <c>OnImplAmbiguity</c> event. Tests
/// treat the test project as a genuine external consumer — no InternalsVisibleTo from
/// <c>Arch.Bean</c>, so internal <c>Sparse</c>/<c>SparseUnique</c>/<c>SparseList</c> tables are
/// not read directly. Real Arch World per test; explicit <c>beanImpls:</c> subset when a test
/// needs few impls.
/// </summary>
public class BeanPoolBuildTests {
    private static BeanPool PoolFor(Beans beans, Entity entity) {
        var data = beans.World.GetEntityData(entity);
        return beans.GetPool(data.Archetype);
    }

    // ── Empty impl list ────────────────────────────────────────────────────────
    [Fact]
    public void Empty_impl_list_reports_no_unique_impl_for_any_id() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: Array.Empty<BeanImplMetadata>());
        var entity = world.Create();
        var pool = PoolFor(beans, entity);
        // No impls → Sparse is empty → HasUniqueBeanImpl(any) is false.
        pool.HasUniqueBeanImpl(0).Should().BeFalse();
        pool.HasUniqueBeanImpl(int.MaxValue).Should().BeFalse();
    }

    // ── Require missing vs present ──────────────────────────────────────────────
    [Fact]
    public void Require_missing_drops_impl_so_interface_has_no_unique_impl() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [CascadeB.Metadata]);
        var entity = world.Create(); // empty archetype — has neither CompB nor anything else.
        var pool = PoolFor(beans, entity);
        var id = BeanRegistry<IBeanB>.Id;
        pool.HasUniqueBeanImpl(id).Should().BeFalse();
    }

    [Fact]
    public void Require_present_survives_and_resolves_to_impl() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [CascadeB.Metadata]);
        var entity = world.Create(new CompA { V = 1 }, new CompB { V = 7 });
        var pool = PoolFor(beans, entity);
        var id = BeanRegistry<IBeanB>.Id;
        pool.HasUniqueBeanImpl(id).Should().BeTrue();
    }

    // ── Except present vs absent ─────────────────────────────────────────────────
    [Fact]
    public void Except_present_drops_impl() {
        var id = BeanRegistry<IPlain>.Id;

        // No Discard component present → PlainBean survives.
        using var world1 = World.Create();
        var beans1 = new Beans(world1, beanImpls: [PlainBean.Metadata]);
        var entity1 = world1.Create();
        var pool1 = PoolFor(beans1, entity1);
        pool1.HasUniqueBeanImpl(id).Should().BeTrue();

        // Discard component present → PlainBean drops (its [Except(typeof(Discard))] excludes it).
        using var world2 = World.Create();
        var beans2 = new Beans(world2, beanImpls: [PlainBean.Metadata]);
        var entity2 = world2.Create(new TestBeans.Discard { Y = 9 });
        var pool2 = PoolFor(beans2, entity2);
        pool2.HasUniqueBeanImpl(id).Should().BeFalse();
    }

    // ── Multiple [Require] aggregate (and-driven) ───────────────────────────────
    [Fact]
    public void Multiple_require_aggregates_both_must_be_present() {
        // RequireAggregator declares [Require(typeof(CompC))] [Require(typeof(CompD))].
        var id = BeanRegistry<IBeanC>.Id;

        // Only CompC present — missing CompD → drops.
        using var world1 = World.Create();
        var beans1 = new Beans(world1, beanImpls: [RequireAggregator.Metadata]);
        var e1 = world1.Create(new CompC { V = 1 });
        PoolFor(beans1, e1).HasUniqueBeanImpl(id).Should().BeFalse();

        // Only CompD present — missing CompC → drops.
        using var world2 = World.Create();
        var beans2 = new Beans(world2, beanImpls: [RequireAggregator.Metadata]);
        var e2 = world2.Create(new CompD { V = 2 });
        PoolFor(beans2, e2).HasUniqueBeanImpl(id).Should().BeFalse();

        // Both CompC and CompD present → survives.
        using var world3 = World.Create();
        var beans3 = new Beans(world3, beanImpls: [RequireAggregator.Metadata]);
        var e3 = world3.Create(new CompC { V = 1 }, new CompD { V = 2 });
        PoolFor(beans3, e3).HasUniqueBeanImpl(id).Should().BeTrue();
    }

    // ── ComponentDependencies gate (no [Require] needed) ─────────────────────────
    [Fact]
    public void ComponentDependencies_gate_impl_when_component_absent() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [CompABean.Metadata]);
        var entity = world.Create(); // no CompA
        var pool = PoolFor(beans, entity);
        var id = BeanRegistry<ICompABean>.Id;
        pool.HasUniqueBeanImpl(id).Should().BeFalse();
    }

    // ── Cascade: A → B (One), B drops via Require → A drops too ──────────────────
    // Build's fixed-point cascade drops A when its mandatory `One IBeanB` dep has no surviving
    // provider. BeanPool.ctor then enqueues `bufferSize` BeanGraphs, each of which instantiates
    // only surviving impls (`BeanPool.DenseImplMetadata`), so CascadeA is never constructed and
    // never Wires — its generated `graph.GetBean<IBeanB>()` body never runs. Verifies both the
    // build-time cascade AND the P0 fix that filters dropped impls out of BeanGraph.Beans.
    [Fact]
    public void Mandatory_one_dependency_cascade_drops_dependent() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [
            CascadeA.Metadata,
            CascadeB.Metadata
        ]);
        // Empty archetype: CompB absent → CascadeB drops via [Require]; CascadeA then drops via
        // the fixed-point cascade because IBeanB has no surviving provider.
        var entity = world.Create();
        var pool = PoolFor(beans, entity);

        var idA = BeanRegistry<IBeanA>.Id;
        var idB = BeanRegistry<IBeanB>.Id;
        pool.HasUniqueBeanImpl(idA).Should().BeFalse();
        pool.HasUniqueBeanImpl(idB).Should().BeFalse();
    }

    [Fact]
    public void Cascade_recovers_when_dependency_satisfied() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [
            CascadeA.Metadata,
            CascadeB.Metadata
        ]);
        var entity = world.Create(new CompA { V = 1 }, new CompB { V = 2 });
        var pool = PoolFor(beans, entity);
        var idA = BeanRegistry<IBeanA>.Id;
        pool.HasUniqueBeanImpl(idA).Should().BeTrue();
    }

    // ── Optional / Many never drop ────────────────────────────────────────────────
    [Fact]
    public void Optional_dependency_does_not_drop_impl_when_unsatisfied() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [HasOptional.Metadata]);
        var entity = world.Create();
        var pool = PoolFor(beans, entity);
        var id = BeanRegistry<IBeanA>.Id;
        pool.HasUniqueBeanImpl(id).Should().BeTrue();
    }

    [Fact]
    public void Many_dependency_does_not_drop_impl_when_unsatisfied() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [HasMany.Metadata]);
        // Empty archetype: IAbs has no registered impl at all (HasMany consumes IReadOnlyList<IAbs>,
        // no bean produces it). Build must NOT drop HasMany — Many never drops — and BeanGraph.Wire
        // must resolve IAbs to Array.Empty<IAbs>() via the `SparseList[IAbs.Id] is null` path. This
        // exercises the second half of the P0 fix: extending SparseList to cover BeanRegistry.MaxId
        // keeps `IAbs.Id` in-bounds, so the null check in GetBeanList returns empty instead of going
        // out-of-bounds and throwing.
        var entity = world.Create();
        var pool = PoolFor(beans, entity);

        var idB = BeanRegistry<IBeanB>.Id;
        pool.HasUniqueBeanImpl(idB).Should().BeTrue();

        // PoolFor above constructed `bufferSize` BeanGraphs, each running Wire on HasMany. If Wire
        // had thrown, GetPool would have surfaced the exception here. Re-rent and read the bean to
        // prove the runtime path is safe end-to-end.
        using var cursor = beans.Peek(entity);
        cursor.GetBean<IBeanB>().GetType().Should().Be(typeof(HasMany));
    }

    // ── Most-specific wins ────────────────────────────────────────────────────────
    [Fact]
    public void Most_specific_impl_wins() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [
            SpecificC.Metadata,
            GenericC.Metadata
        ]);
        // SpecificC has [Require(CompC)] (specificity 1); GenericC has no [Require] (specificity 0).
        // Both survive on a {CompC} archetype; SpecificC wins on specificity.
        var entity = world.Create(new CompC { V = 1 });
        var pool = PoolFor(beans, entity);
        var id = BeanRegistry<IBeanC>.Id;
        pool.HasUniqueBeanImpl(id).Should().BeTrue();
        using var cursor = beans.Peek(entity);
        cursor.GetBean<IBeanC>().GetType().Should().Be(typeof(SpecificC));
    }

    // ── Priority tiebreak: equally-specific, different priority ───────────────────
    [Fact]
    public void Priority_breaks_specificity_tie() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [
            PrioLow.Metadata,
            PrioHigh.Metadata
        ]);
        var entity = world.Create(new CompA { V = 1 });
        var pool = PoolFor(beans, entity);
        var id = BeanRegistry<IPrioBean>.Id;
        pool.HasUniqueBeanImpl(id).Should().BeTrue();
        using var cursor = beans.Peek(entity);
        cursor.GetBean<IPrioBean>().GetType().Should().Be(typeof(PrioHigh));
    }

    // ── Unresolvable tie raises OnImplAmbiguity ───────────────────────────────────
    [Fact]
    public void Unresolvable_tie_raises_OnImplAmbiguity_once() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [
            AmbSiblingOne.Metadata,
            AmbSiblingTwo.Metadata
        ]);
        var ambiguityId = BeanRegistry<IAmb>.Id;

        var invocations = new List<(BeanPool pool, Signature sig, int interfId)>();
        beans.OnImplAmbiguity += (pool, sig, interfId) => invocations.Add((pool, sig, interfId));

        var entity = world.Create(new CompA { V = 1 });
        var pool = PoolFor(beans, entity);

        invocations.Should().ContainSingle()
            .Which.Should().Match<(BeanPool p, Signature s, int id)>(x =>
                x.id == ambiguityId && ReferenceEquals(x.p, pool));
    }

    // ── Build does not mutate its inputs ──────────────────────────────────────────
    [Fact]
    public void Build_does_not_mutate_input_BeanImpls() {
        using var world = World.Create();
        var beanImpls = new[] { CascadeB.Metadata };
        var beans = new Beans(world, beanImpls: beanImpls);
        var entity = world.Create(new CompB { V = 1 });
        _ = PoolFor(beans, entity);
        // BeanImpls is constructed via ToArray() so it's a separate instance — verify contents match.
        beans.BeanImpls.Should().Equal(beanImpls);
    }
}

/// <summary>
/// Per spec §"BeanGraph": through-behavior positive path + GetBeanList-empty-on-absent. The
/// TryGetBean-absent test was dropped because <c>BeanCursor.TryGetBean</c> is not forwarded
/// (only <c>BeanGraph.TryGetBean</c> exists, and <c>cursor.Graph</c> is internal — unreachable
/// from a genuine external consumer).
/// </summary>
public class BeanGraphTests {
    [Fact]
    public void Bind_Relocate_GetBean_through_behavior_returns_bound_component_value() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [CompABean.Metadata]);
        var entity = world.Create(new CompA { V = 99 });
        using var cursor = beans.Peek(entity);
        var bean = cursor.GetBean<ICompABean>();
        bean.V.Should().Be(99);
    }

    [Fact]
    public void GetBeanList_returns_empty_when_interface_absent() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [CompABean.Metadata]);
        var entity = world.Create(new CompA { V = 1 });
        using var cursor = beans.Peek(entity);
        var id = BeanRegistry<IBeanB>.Id;
        cursor.GetBeanList<IBeanB>().Should().BeEmpty();
    }
}

/// <summary>
/// Per spec §"BeanPool.Rent": within-buffer rent succeeds; overflow raises OnPoolOverflow once;
/// Dispose returns the graph to the buffer.
/// </summary>
public class BeanPoolRentTests {
    [Fact]
    public void Rent_within_buffer_returns_working_graphs() {
        using var world = World.Create();
        var beans = new Beans(world,
            beanImpls: [CompABean.Metadata],
            bufferSize: 2);
        var entity = world.Create(new CompA { V = 5 });
        using var c1 = beans.Peek(entity);
        c1.GetBean<ICompABean>().V.Should().Be(5);
    }

    [Fact]
    public void Overflow_rent_raises_OnPoolOverflow_and_still_returns_working_cursor() {
        using var world = World.Create();
        var beans = new Beans(world,
            beanImpls: [CompABean.Metadata],
            bufferSize: 1);
        var entity = world.Create(new CompA { V = 11 });

        var overflows = 0;
        beans.OnPoolOverflow += _ => overflows++;

        // Rent #1 — within buffer.
        var c1 = beans.Peek(entity);
        // Rent #2 — overflow.
        var archetype = world.GetEntityData(entity).Archetype;
        var c2 = beans.GetPool(archetype).Rent();

        overflows.Should().Be(1);
        c2.Locate(entity);
        c2.GetBean<ICompABean>().V.Should().Be(11);
        c2.Dispose();
        c1.Dispose();
    }

    [Fact]
    public void Dispose_returns_graph_to_buffer() {
        using var world = World.Create();
        var beans = new Beans(world,
            beanImpls: [CompABean.Metadata],
            bufferSize: 1);
        var entity = world.Create(new CompA { V = 3 });

        var rent1 = beans.GetPool(world.GetEntityData(entity).Archetype).Rent();
        rent1.Dispose();
        // After Dispose, the graph re-enters the buffer — next Rent doesn't overflow.
        var overflows = 0;
        beans.OnPoolOverflow += _ => overflows++;
        var rent2 = beans.GetPool(world.GetEntityData(entity).Archetype).Rent();
        overflows.Should().Be(0);
        rent2.Dispose();
    }
}

/// <summary>
/// Per spec §"BeanRegistry": process-global — every [Bean] test impl in the assembly is registered
/// at module-load time. One membership check.
/// </summary>
public class BeanRegistryTests {
    [Fact]
    public void All_test_beans_are_registered_globally() {
        var registered = BeanRegistry.ImplMetadata.Select(m => m.Type).ToHashSet();
        // Generator per-shape impls (flat TestBeans).
        registered.Should().Contain(typeof(PlainBean));
        registered.Should().Contain(typeof(ComponentBean));
        registered.Should().Contain(typeof(AutowiredOneBean));
        registered.Should().Contain(typeof(AutowiredOptionalBean));
        registered.Should().Contain(typeof(AutowiredManyListBean));
        registered.Should().Contain(typeof(AutowiredManyArrayBean));
        // Nullable-collection variants — pinned as Cardinality.Many per AGENTS.md.
        registered.Should().Contain(typeof(AutowiredManyNullableListBean));
        registered.Should().Contain(typeof(AutowiredManyNullableArrayBean));
        registered.Should().Contain(typeof(ResourceBean));
        // Runtime scenario impls.
        registered.Should().Contain(typeof(AmbSiblingOne));
        registered.Should().Contain(typeof(AmbSiblingTwo));
        registered.Should().Contain(typeof(CascadeA));
        registered.Should().Contain(typeof(CascadeB));
        registered.Should().Contain(typeof(HasOptional));
        registered.Should().Contain(typeof(HasMany));
        registered.Should().Contain(typeof(SpecificC));
        registered.Should().Contain(typeof(GenericC));
        registered.Should().Contain(typeof(PrioLow));
        registered.Should().Contain(typeof(PrioHigh));
        registered.Should().Contain(typeof(CompABean));
        registered.Should().Contain(typeof(RequireAggregator));
    }
}

/// <summary>
/// Per spec §"BeanContext.GetResource": present/absent — exercised through the public
/// <c>IResourceShape</c> bean (which reads its <c>[Resource]</c> field via the generated
/// <c>Wire</c> body). <c>BeanContext.GetResource</c> itself is public, but reaching
/// <c>cursor.Graph.Context</c> requires <c>InternalsVisibleTo</c>; this reroute tests the
/// same code path via the public surface.
/// </summary>
public class BeanContextResourceTests {
    [Fact]
    public void Present_resource_is_visible_through_ResourceBean() {
        using var world = World.Create();
        var beans = new Beans(world,
            resources: new Dictionary<Type, object> { [typeof(TestBeans.R)] = new TestBeans.R(7) },
            beanImpls: [ResourceBean.Metadata]);
        var entity = world.Create();
        using var cursor = beans.Peek(entity);
        cursor.GetBean<IResourceShape>().RNotNull.Should().Be(7);
    }

    [Fact]
    public void Absent_resource_is_null_through_ResourceBean() {
        using var world = World.Create();
        var beans = new Beans(world,
            resources: new Dictionary<Type, object>(),
            beanImpls: [ResourceBean.Metadata]);
        var entity = world.Create();
        using var cursor = beans.Peek(entity);
        var bean = cursor.GetBean<IResourceShape>();
        bean.RNotNull.Should().BeNull();
        bean.ROpt.Should().BeNull();
    }
}

/// <summary>
/// Per spec §"Beans.GetPool": memoizing — same archetype twice returns same BeanPool.
/// </summary>
public class BeansGetPoolTests {
    [Fact]
    public void Same_archetype_returns_same_pool_instance() {
        using var world = World.Create();
        var beans = new Beans(world, beanImpls: [PlainBean.Metadata]);
        var entity = world.Create();
        var archetype = world.GetEntityData(entity).Archetype;
        ReferenceEquals(beans.GetPool(archetype), beans.GetPool(archetype)).Should().BeTrue();
    }
}
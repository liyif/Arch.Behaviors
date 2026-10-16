#region

using Arch.Behaviors.Tests.Runtime;
using Arch.Behaviors.Tests.Fixtures;
using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

/// <summary>
/// Per spec §"ArchetypeBehaviorPool.Build": assert pool resolution outcomes via the public
/// <c>ArchetypeBehaviorPool.HasUniqueCandidate(int)</c> surface and the <c>ResolutionAmbiguity</c> event. Tests assert public consumer behavior rather than reading the internal
/// <c>Sparse</c>/<c>SparseUnique</c>/<c>SparseList</c> tables directly. Real Arch World per test; explicit <c>descriptors:</c> subset when a test
/// needs few impls.
/// </summary>
public class BehaviorResolutionTests {
    private static ArchetypeBehaviorPool PoolFor(BehaviorRuntime runtime, Entity entity) {
        var data = runtime.World.GetEntityData(entity);
        return runtime.GetPool(data.Archetype);
    }

    // ── Empty impl list ────────────────────────────────────────────────────────
    [Fact]
    public void Empty_impl_list_reports_no_unique_impl_for_any_id() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: Array.Empty<BehaviorDescriptor>());
        var entity = world.Create();
        var pool = PoolFor(runtime, entity);
        // No impls → Sparse is empty → HasUniqueCandidate(any) is false.
        pool.HasUniqueCandidate(0).Should().BeFalse();
        pool.HasUniqueCandidate(int.MaxValue).Should().BeFalse();
    }

    // ── RequiredComponents missing vs present ──────────────────────────────────────────────
    [Fact]
    public void Require_missing_drops_impl_so_interface_has_no_unique_impl() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [CascadeProviderBehavior.Descriptor]);
        var entity = world.Create(); // empty archetype — has neither ComponentB nor anything else.
        var pool = PoolFor(runtime, entity);
        var id = BehaviorContract<ITestBehaviorB>.Id;
        pool.HasUniqueCandidate(id).Should().BeFalse();
    }

    [Fact]
    public void Require_present_survives_and_resolves_to_impl() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [CascadeProviderBehavior.Descriptor]);
        var entity = world.Create(new ComponentA { V = 1 }, new ComponentB { V = 7 });
        var pool = PoolFor(runtime, entity);
        var id = BehaviorContract<ITestBehaviorB>.Id;
        pool.HasUniqueCandidate(id).Should().BeTrue();
    }

    // ── ExcludedComponents present vs absent ─────────────────────────────────────────────────
    [Fact]
    public void Except_present_drops_impl() {
        var id = BehaviorContract<IPlainBehavior>.Id;

        // No ExcludedComponent component present → PlainBehavior survives.
        using var world1 = World.Create();
        var runtime1 = new BehaviorRuntime(world1, descriptors: [PlainBehavior.Descriptor]);
        var entity1 = world1.Create();
        var pool1 = PoolFor(runtime1, entity1);
        pool1.HasUniqueCandidate(id).Should().BeTrue();

        // ExcludedComponent component present → PlainBehavior drops (its [ExcludesComponent(typeof(ExcludedComponent))] excludes it).
        using var world2 = World.Create();
        var runtime2 = new BehaviorRuntime(world2, descriptors: [PlainBehavior.Descriptor]);
        var entity2 = world2.Create(new Fixtures.ExcludedComponent { Y = 9 });
        var pool2 = PoolFor(runtime2, entity2);
        pool2.HasUniqueCandidate(id).Should().BeFalse();
    }

    // ── Multiple [RequiresComponent] aggregate (and-driven) ───────────────────────────────
    [Fact]
    public void Multiple_require_aggregates_both_must_be_present() {
        // MultipleRequirementsBehavior declares [RequiresComponent(typeof(ComponentC))] [RequiresComponent(typeof(ComponentD))].
        var id = BehaviorContract<ITestBehaviorC>.Id;

        // Only ComponentC present — missing ComponentD → drops.
        using var world1 = World.Create();
        var runtime1 = new BehaviorRuntime(world1, descriptors: [MultipleRequirementsBehavior.Descriptor]);
        var e1 = world1.Create(new ComponentC { V = 1 });
        PoolFor(runtime1, e1).HasUniqueCandidate(id).Should().BeFalse();

        // Only ComponentD present — missing ComponentC → drops.
        using var world2 = World.Create();
        var runtime2 = new BehaviorRuntime(world2, descriptors: [MultipleRequirementsBehavior.Descriptor]);
        var e2 = world2.Create(new ComponentD { V = 2 });
        PoolFor(runtime2, e2).HasUniqueCandidate(id).Should().BeFalse();

        // Both ComponentC and ComponentD present → survives.
        using var world3 = World.Create();
        var runtime3 = new BehaviorRuntime(world3, descriptors: [MultipleRequirementsBehavior.Descriptor]);
        var e3 = world3.Create(new ComponentC { V = 1 }, new ComponentD { V = 2 });
        PoolFor(runtime3, e3).HasUniqueCandidate(id).Should().BeTrue();
    }

    // ── ComponentDependencies gate (no [RequiresComponent] needed) ─────────────────────────
    [Fact]
    public void ComponentDependencies_gate_impl_when_component_absent() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        var entity = world.Create(); // no ComponentA
        var pool = PoolFor(runtime, entity);
        var id = BehaviorContract<IComponentValue>.Id;
        pool.HasUniqueCandidate(id).Should().BeFalse();
    }

    // ── Cascade: A → B (One), B drops via RequiredComponents → A drops too ──────────────────
    // Build's fixed-point cascade drops A when its mandatory `One ITestBehaviorB` dep has no surviving
    // provider. ArchetypeBehaviorPool.ctor then enqueues `initialPoolSize` BehaviorGraphs, each of which instantiates
    // only surviving impls (`ArchetypeBehaviorPool.SurvivingDescriptors`), so CascadeDependentBehavior is never constructed and
    // never Wires — its generated `graph.GetBehavior<ITestBehaviorB>()` body never runs. Verifies both the
    // build-time cascade AND the P0 fix that filters dropped impls out of BehaviorGraph.BehaviorRuntime.
    [Fact]
    public void Mandatory_one_dependency_cascade_drops_dependent() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            CascadeDependentBehavior.Descriptor,
            CascadeProviderBehavior.Descriptor
        ]);
        // Empty archetype: ComponentB absent → CascadeProviderBehavior drops via [RequiresComponent]; CascadeDependentBehavior then drops via
        // the fixed-point cascade because ITestBehaviorB has no surviving provider.
        var entity = world.Create();
        var pool = PoolFor(runtime, entity);

        var idA = BehaviorContract<ITestBehaviorA>.Id;
        var idB = BehaviorContract<ITestBehaviorB>.Id;
        pool.HasUniqueCandidate(idA).Should().BeFalse();
        pool.HasUniqueCandidate(idB).Should().BeFalse();
    }

    [Fact]
    public void Cascade_recovers_when_dependency_satisfied() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            CascadeDependentBehavior.Descriptor,
            CascadeProviderBehavior.Descriptor
        ]);
        var entity = world.Create(new ComponentA { V = 1 }, new ComponentB { V = 2 });
        var pool = PoolFor(runtime, entity);
        var idA = BehaviorContract<ITestBehaviorA>.Id;
        pool.HasUniqueCandidate(idA).Should().BeTrue();
    }

    // ── Optional / Many never drop ────────────────────────────────────────────────
    [Fact]
    public void Optional_dependency_does_not_drop_impl_when_unsatisfied() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [OptionalConsumerBehavior.Descriptor]);
        var entity = world.Create();
        var pool = PoolFor(runtime, entity);
        var id = BehaviorContract<ITestBehaviorA>.Id;
        pool.HasUniqueCandidate(id).Should().BeTrue();
    }

    [Fact]
    public void Many_dependency_does_not_drop_impl_when_unsatisfied() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [CollectionConsumerBehavior.Descriptor]);
        // Empty archetype: IUnprovidedBehavior has no registered impl at all (CollectionConsumerBehavior consumes IReadOnlyList<IUnprovidedBehavior>,
        // no behavior produces it). Build must NOT drop CollectionConsumerBehavior — Many never drops — and BehaviorGraph.InjectDependencies
        // must resolve IUnprovidedBehavior to Array.Empty<IUnprovidedBehavior>() via the `SparseList[IUnprovidedBehavior.Id] is null` path. This
        // exercises the second half of the P0 fix: extending SparseList to cover BehaviorCatalog.MaxId
        // keeps `IUnprovidedBehavior.Id` in-bounds, so the null check in GetBehaviors returns empty instead of going
        // out-of-bounds and throwing.
        var entity = world.Create();
        var pool = PoolFor(runtime, entity);

        var idB = BehaviorContract<ITestBehaviorB>.Id;
        pool.HasUniqueCandidate(idB).Should().BeTrue();

        // PoolFor above constructed `initialPoolSize` BehaviorGraphs, each running InjectDependencies on CollectionConsumerBehavior. If InjectDependencies
        // had thrown, GetPool would have surfaced the exception here. Re-rent and read the behavior to
        // prove the runtime path is safe end-to-end.
        using var lease = runtime.Borrow(entity);
        lease.GetBehavior<ITestBehaviorB>().GetType().Should().Be(typeof(CollectionConsumerBehavior));
    }

    // ── Most-specific wins ────────────────────────────────────────────────────────
    [Fact]
    public void Most_specific_impl_wins() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            ComponentSpecificBehavior.Descriptor,
            UnconstrainedBehavior.Descriptor
        ]);
        // ComponentSpecificBehavior has [RequiresComponent(ComponentC)] (specificity 1); UnconstrainedBehavior has no [RequiresComponent] (specificity 0).
        // Both survive on a {ComponentC} archetype; ComponentSpecificBehavior wins on specificity.
        var entity = world.Create(new ComponentC { V = 1 });
        var pool = PoolFor(runtime, entity);
        var id = BehaviorContract<ITestBehaviorC>.Id;
        pool.HasUniqueCandidate(id).Should().BeTrue();
        using var lease = runtime.Borrow(entity);
        lease.GetBehavior<ITestBehaviorC>().GetType().Should().Be(typeof(ComponentSpecificBehavior));
    }

    // ── Priority tiebreak: equally-specific, different priority ───────────────────
    [Fact]
    public void Priority_breaks_specificity_tie() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            LowPriorityBehavior.Descriptor,
            HighPriorityBehavior.Descriptor
        ]);
        var entity = world.Create(new ComponentA { V = 1 });
        var pool = PoolFor(runtime, entity);
        var id = BehaviorContract<IPrioritizedBehavior>.Id;
        pool.HasUniqueCandidate(id).Should().BeTrue();
        using var lease = runtime.Borrow(entity);
        lease.GetBehavior<IPrioritizedBehavior>().GetType().Should().Be(typeof(HighPriorityBehavior));
    }

    // ── Unresolvable tie raises ResolutionAmbiguity ───────────────────────────────────
    [Fact]
    public void Unresolvable_tie_raises_ResolutionAmbiguity_once() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            FirstAmbiguousBehavior.Descriptor,
            SecondAmbiguousBehavior.Descriptor
        ]);
        var ambiguityId = BehaviorContract<IAmbiguousBehavior>.Id;

        var invocations = new List<(ArchetypeBehaviorPool pool, Signature sig, int interfId)>();
        runtime.ResolutionAmbiguity += (pool, sig, interfId) => invocations.Add((pool, sig, interfId));

        var entity = world.Create(new ComponentA { V = 1 });
        var pool = PoolFor(runtime, entity);

        invocations.Should().ContainSingle()
            .Which.Should().Match<(ArchetypeBehaviorPool p, Signature s, int id)>(x =>
                x.id == ambiguityId && ReferenceEquals(x.p, pool));
    }

    // ── Build does not mutate its inputs ──────────────────────────────────────────
    [Fact]
    public void Build_does_not_mutate_input_Descriptors() {
        using var world = World.Create();
        var descriptors = new[] { CascadeProviderBehavior.Descriptor };
        var runtime = new BehaviorRuntime(world, descriptors: descriptors);
        var entity = world.Create(new ComponentB { V = 1 });
        _ = PoolFor(runtime, entity);
        // The public export is detached from execution metadata; compare declaration values.
        runtime.Descriptors.Should().BeEquivalentTo(descriptors);
    }
}

/// <summary>
/// Per spec §"BehaviorGraph": through-behavior positive path + GetBehaviors-empty-on-absent. The
/// TryGetBehavior-absent test was dropped because <c>BehaviorLease.TryGetBehavior</c> is not forwarded
/// (only <c>BehaviorGraph.TryGetBehavior</c> exists, and <c>lease.Graph</c> is internal — unreachable
/// from a genuine external consumer).
/// </summary>
public class BehaviorBindingTests {
    [Fact]
    public void BindChunk_MoveToIndex_GetBehavior_through_behavior_returns_bound_component_value() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        var entity = world.Create(new ComponentA { V = 99 });
        using var lease = runtime.Borrow(entity);
        var behavior = lease.GetBehavior<IComponentValue>();
        behavior.V.Should().Be(99);
    }

    [Fact]
    public void GetBehaviors_returns_empty_when_interface_absent() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        var entity = world.Create(new ComponentA { V = 1 });
        using var lease = runtime.Borrow(entity);
        var id = BehaviorContract<ITestBehaviorB>.Id;
        lease.GetBehaviors<ITestBehaviorB>().Should().BeEmpty();
    }
}

/// <summary>
/// Per spec §"ArchetypeBehaviorPool.Rent": within-buffer rent succeeds; overflow raises PoolExhausted once;
/// Dispose returns the graph to the buffer.
/// </summary>
public class BehaviorPoolLeaseTests {
    [Fact]
    public void Rent_within_buffer_returns_working_graphs() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world,
            descriptors: [ComponentValueBehavior.Descriptor],
            initialPoolSize: 2);
        var entity = world.Create(new ComponentA { V = 5 });
        using var c1 = runtime.Borrow(entity);
        c1.GetBehavior<IComponentValue>().V.Should().Be(5);
    }

    [Fact]
    public void Overflow_rent_raises_PoolExhausted_and_still_returns_working_cursor() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world,
            descriptors: [ComponentValueBehavior.Descriptor],
            initialPoolSize: 1);
        var entity = world.Create(new ComponentA { V = 11 });

        var overflows = 0;
        runtime.PoolExhausted += _ => overflows++;

        // Rent #1 — within buffer.
        var c1 = runtime.Borrow(entity);
        // Rent #2 — overflow.
        var archetype = world.GetEntityData(entity).Archetype;
        var c2 = runtime.GetPool(archetype).Rent();

        overflows.Should().Be(1);
        c2.MoveTo(entity);
        c2.GetBehavior<IComponentValue>().V.Should().Be(11);
        c2.Dispose();
        c1.Dispose();
    }

    [Fact]
    public void Dispose_returns_graph_to_buffer() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world,
            descriptors: [ComponentValueBehavior.Descriptor],
            initialPoolSize: 1);
        var entity = world.Create(new ComponentA { V = 3 });

        var rent1 = runtime.GetPool(world.GetEntityData(entity).Archetype).Rent();
        rent1.Dispose();
        // After Dispose, the graph re-enters the buffer — next Rent doesn't overflow.
        var overflows = 0;
        runtime.PoolExhausted += _ => overflows++;
        var rent2 = runtime.GetPool(world.GetEntityData(entity).Archetype).Rent();
        overflows.Should().Be(0);
        rent2.Dispose();
    }
}

/// <summary>
/// Per spec §"BehaviorCatalog": process-global — every [Behavior] test impl in the assembly is registered
/// at module-load time. One membership check.
/// </summary>
public class BehaviorRegistrationTests {
    [Fact]
    public void All_test_runtime_are_registered_globally() {
        var registered = BehaviorCatalog.Descriptors.Select(m => m.Type).ToHashSet();
        // Generator per-shape impls (flat Fixtures).
        registered.Should().Contain(typeof(PlainBehavior));
        registered.Should().Contain(typeof(ComponentBoundBehavior));
        registered.Should().Contain(typeof(RequiredDependencyBehavior));
        registered.Should().Contain(typeof(OptionalDependencyBehavior));
        registered.Should().Contain(typeof(ListDependencyBehavior));
        registered.Should().Contain(typeof(ArrayDependencyBehavior));
        // Nullable-collection variants — pinned as Cardinality.Many per AGENTS.md.
        registered.Should().Contain(typeof(NullableListDependencyBehavior));
        registered.Should().Contain(typeof(NullableArrayDependencyBehavior));
        registered.Should().Contain(typeof(ResourceInjectedBehavior));
        // Runtime scenario impls.
        registered.Should().Contain(typeof(FirstAmbiguousBehavior));
        registered.Should().Contain(typeof(SecondAmbiguousBehavior));
        registered.Should().Contain(typeof(CascadeDependentBehavior));
        registered.Should().Contain(typeof(CascadeProviderBehavior));
        registered.Should().Contain(typeof(OptionalConsumerBehavior));
        registered.Should().Contain(typeof(CollectionConsumerBehavior));
        registered.Should().Contain(typeof(ComponentSpecificBehavior));
        registered.Should().Contain(typeof(UnconstrainedBehavior));
        registered.Should().Contain(typeof(LowPriorityBehavior));
        registered.Should().Contain(typeof(HighPriorityBehavior));
        registered.Should().Contain(typeof(ComponentValueBehavior));
        registered.Should().Contain(typeof(MultipleRequirementsBehavior));
    }
}

/// <summary>
/// Per spec §"BehaviorBindingContext.GetResource": present/absent — exercised through the public
/// <c>IResourceInjectionShape</c> behavior (which reads its <c>[FromResource]</c> field via the generated
/// <c>InjectDependencies</c> body). <c>BehaviorBindingContext.GetResource</c> itself is public, but reaching
/// <c>lease.Graph.Binding</c> requires <c>InternalsVisibleTo</c>; this reroute tests the
/// same code path via the public surface.
/// </summary>
public class BehaviorResourceTests {
    [Fact]
    public void Present_resource_is_visible_through_ResourceInjectedBehavior() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world,
            resources: new Dictionary<Type, object> { [typeof(Fixtures.TestResource)] = new Fixtures.TestResource(7) },
            descriptors: [ResourceInjectedBehavior.Descriptor]);
        var entity = world.Create(new ResourceTestComponent());
        using var lease = runtime.Borrow(entity);
        lease.GetBehavior<IResourceInjectionShape>().RNotNull.Should().Be(7);
    }

    [Fact]
    public void Absent_required_resource_is_reported_as_local_static_unavailability() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world,
            resources: new Dictionary<Type, object>(),
            descriptors: [ResourceInjectedBehavior.Descriptor]);
        var entity = world.Create(new ResourceTestComponent());
        using var lease = runtime.Borrow(entity);
        lease.GetBehaviorStatus<IResourceInjectionShape>().Should().Be(BehaviorAvailability.Unavailable);
        lease.Report.Issues.Should().Contain(x => x.Kind == BehaviorIssueKind.MissingResource && x.DependencyType == typeof(Fixtures.TestResource));
    }
}

/// <summary>
/// Per spec §"BehaviorRuntime.GetPool": memoizing — same archetype twice returns same ArchetypeBehaviorPool.
/// </summary>
public class BehaviorPoolCachingTests {
    [Fact]
    public void Same_archetype_returns_same_pool_instance() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [PlainBehavior.Descriptor]);
        var entity = world.Create();
        var archetype = world.GetEntityData(entity).Archetype;
        ReferenceEquals(runtime.GetPool(archetype), runtime.GetPool(archetype)).Should().BeTrue();
    }
}

#region

using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class BehaviorOptimizationTests {
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void Capability_borrow_selects_first_ready_and_preserves_remaining_queue_order(int firstReady) {
        using var world = World.Create();
        var entity = world.Create(new ComponentA { V = 42 });
        var created = 0;
        var original = ComponentValueBehavior.Descriptor;
        using var runtime = new BehaviorRuntime(world, descriptors: [original with {
            Factory = binding => created++ < firstReady
                ? throw new InvalidOperationException("Unavailable prefix") : original.Factory(binding)
        }], initialPoolSize: 5);
        var pool = runtime.GetPool(world.GetArchetype(entity));
        var reports = pool.AssemblyReports;
        using (var selected = runtime.Borrow<IComponentValue>(entity)) {
            selected.Report.Should().BeSameAs(reports[firstReady]);
            selected.GetBehavior<IComponentValue>().V.Should().Be(42);
        }
        foreach (var index in Enumerable.Range(0, 5).Where(x => x != firstReady).Append(firstReady)) {
            using var ordinary = runtime.Borrow(entity);
            ordinary.Report.Should().BeSameAs(reports[index]);
        }
        created.Should().Be(5);
        pool.AvailableCount.Should().Be(5);
        runtime.ActiveLeaseCount.Should().Be(0);
    }

    [Fact]
    public void Same_signature_in_another_world_is_rejected_by_every_archetype_entrypoint() {
        using var world = World.Create();
        using var other = World.Create();
        var own = world.Create(new ComponentA());
        var foreign = other.Create(new ComponentA());
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 0);
        runtime.Explain(world.GetArchetype(own));
        AssertRejected(runtime, other.GetArchetype(foreign));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cached_archetype_and_pool_are_rejected_after_world_clear(bool recreateSignature) {
        using var world = World.Create();
        var entity = world.Create(new ComponentA());
        var old = world.GetArchetype(entity);
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 1);
        var pool = runtime.GetPool(old);
        world.Clear();
        if (recreateSignature) {
            var replacement = world.Create(new ComponentA { V = 7 });
            world.GetArchetype(replacement).Should().NotBeSameAs(old);
            using var valid = runtime.Borrow<IComponentValue>(replacement);
            valid.GetBehavior<IComponentValue>().V.Should().Be(7);
        }
        AssertRejected(runtime, old);
        Action rent = () => { using var lease = pool.Rent(); };
        rent.Should().Throw<ArgumentException>();
        runtime.ActiveLeaseCount.Should().Be(0);
    }

    [Fact]
    public void Empty_archetype_removed_by_trim_is_rejected_even_with_a_cached_pool() {
        using var world = World.Create();
        var entity = world.Create(new ComponentA());
        var old = world.GetArchetype(entity);
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 1);
        var pool = runtime.GetPool(old);
        world.Destroy(entity);
        world.TrimExcess();
        world.Archetypes.AsSpan().ToArray().Should().NotContain(x => ReferenceEquals(x, old));
        AssertRejected(runtime, old);
        Action rent = () => { using var lease = pool.Rent(); };
        rent.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Warm_matching_iteration_allocation_is_independent_of_archetype_count() {
        static long Allocated(int count) {
            using var world = World.Create();
            var tags = new[] { Component<OptimizationTag0>.ComponentType, Component<OptimizationTag1>.ComponentType,
                Component<OptimizationTag2>.ComponentType, Component<OptimizationTag3>.ComponentType,
                Component<OptimizationTag4>.ComponentType, Component<OptimizationTag5>.ComponentType };
            for (var i = 0; i < count; i++)
                world.Create(new[] { Component<ComponentA>.ComponentType }.Concat(tags.Where((_, bit) => (i & (1 << bit)) != 0)).ToArray());
            using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 1);
            Action<IComponentValue> read = static value => { _ = value.V; };
            for (var i = 0; i < 1000; i++) runtime.ForEach(read);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100; i++) runtime.ForEach(read);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        var single = Allocated(1);
        var many = Allocated(64);
        single.Should().BeGreaterThan(0, "each call returns its own immutable report");
        many.Should().Be(single);
    }

    [Fact]
    public void Nested_iterations_and_borrows_keep_outer_bindings_and_reports_independent() {
        using var world = World.Create();
        world.Create(new ComponentA { V = 2 });
        world.Create(new ComponentA { V = 3 }, new ComponentB());
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 3);
        var innerVisits = 0;
        var outer = runtime.ForEach<IComponentValue>(value => {
            var expected = value.V;
            var entity = ((BehaviorBase)value).Binding.Entity;
            var inner = runtime.ForEach<IComponentValue>(nested => { innerVisits++; nested.V.Should().BeOneOf(2, 3); });
            inner.ProcessedEntityCount.Should().Be(2);
            inner.SkippedArchetypes.Should().BeEmpty();
            using var borrowed = runtime.Borrow<IComponentValue>(entity);
            borrowed.GetBehavior<IComponentValue>().V.Should().Be(expected);
            value.V.Should().Be(expected);
        });
        outer.ProcessedEntityCount.Should().Be(2);
        innerVisits.Should().Be(4);
        runtime.ActiveLeaseCount.Should().Be(0);
        outer.SkippedArchetypes.Should().BeEmpty();
    }

    [Fact]
    public void Iteration_snapshot_defers_new_archetypes_until_the_next_call() {
        using var world = World.Create();
        world.Create(new ComponentA { V = 2 });
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 1);
        var first = runtime.ForEach<IComponentValue>(value => {
            value.V.Should().Be(2);
            world.Create(new ComponentA { V = 3 }, new ComponentB());
        });
        first.ProcessedEntityCount.Should().Be(1);
        first.SkippedArchetypes.Should().BeEmpty();
        var values = new List<int>();
        var second = runtime.ForEach<IComponentValue>(value => values.Add(value.V));
        second.ProcessedEntityCount.Should().Be(2);
        values.Should().BeEquivalentTo(new[] { 2, 3 });
        runtime.ActiveLeaseCount.Should().Be(0);
    }

    [Fact]
    public void Throwing_iteration_returns_leases_and_allows_reusing_snapshots() {
        using var world = World.Create();
        world.Create(new ComponentA { V = 11 });
        world.Create(new ComponentA { V = 12 }, new ComponentB());
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 1);
        var expected = new InvalidOperationException("Business fault");
        for (var i = 0; i < 64; i++) {
            Action iterate = () => runtime.ForEach<IComponentValue>(_ => throw expected);
            iterate.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(expected);
            runtime.ActiveLeaseCount.Should().Be(0);
        }
        var report = runtime.ForEach<IComponentValue>(value => value.V.Should().BeOneOf(11, 12));
        report.ProcessedEntityCount.Should().Be(2);
        report.SkippedArchetypes.Should().BeEmpty();
        foreach (var archetype in world.Archetypes.AsSpan()) runtime.GetPool(archetype).AvailableCount.Should().Be(1);
    }

    [Fact]
    public void Saved_skip_report_is_immutable_and_unchanged_by_later_iterations() {
        using var world = World.Create();
        world.Create(new ComponentA());
        var missing = world.Create(new ComponentB());
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 1);
        var first = runtime.ForEach<IComponentValue>(_ => { });
        var skip = first.SkippedArchetypes.Should().ContainSingle().Subject;
        skip.Archetype.Should().BeSameAs(world.GetArchetype(missing));
        skip.Reason.Should().Be(BehaviorBorrowFailure.Missing);
        world.Create(new ComponentC());
        var second = runtime.ForEach<IComponentValue>(_ => { });
        second.SkippedArchetypes.Should().HaveCount(2);
        first.SkippedArchetypes.Should().ContainSingle().Which.Should().BeSameAs(skip);
        Action mutate = () => ((IList<BehaviorIterationSkip>)first.SkippedArchetypes).Clear();
        mutate.Should().Throw<NotSupportedException>();
    }

    private static void AssertRejected(BehaviorRuntime runtime, Archetype archetype) {
        Action[] operations = [
            () => runtime.Explain(archetype),
            () => runtime.GetPool(archetype),
            () => runtime.Prepare(archetype, 0),
            () => runtime.PrepareAsync(archetype, 0).GetAwaiter().GetResult(),
            () => runtime.RepairAsync(archetype).GetAwaiter().GetResult(),
            () => { using var lease = runtime.Borrow(archetype); },
            () => { using var lease = runtime.Borrow<IComponentValue>(archetype); },
            () => { runtime.TryBorrow<IComponentValue>(archetype, out var lease, out _); lease.Dispose(); }
        ];
        foreach (var operation in operations) operation.Should().Throw<ArgumentException>();
    }
}

internal struct OptimizationTag0;
internal struct OptimizationTag1;
internal struct OptimizationTag2;
internal struct OptimizationTag3;
internal struct OptimizationTag4;
internal struct OptimizationTag5;

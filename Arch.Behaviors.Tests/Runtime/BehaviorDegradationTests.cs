#region

using Arch.Behaviors.Attributes;
using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class BehaviorDegradationTests {
    [Fact]
    public void A_failed_many_element_preserves_its_consumer_and_independent_abilities() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [
            FirstAmbiguousBehavior.Descriptor with { Factory = _ => throw new InvalidOperationException("broken effect") },
            SecondAmbiguousBehavior.Descriptor, StrictManyBehavior.Descriptor, ComponentValueBehavior.Descriptor
        ], initialPoolSize: 1);
        var entity = world.Create(new ComponentA { V = 7 });
        using var lease = runtime.Borrow(entity);
        lease.GetBehavior<IStrictMany>().Count.Should().Be(1);
        lease.GetBehaviors<IAmbiguousBehavior>().Should().ContainSingle().Which.Should().BeOfType<SecondAmbiguousBehavior>();
        lease.GetBehavior<IComponentValue>().V.Should().Be(7);
    }
    [Fact]
    public void Preparation_observes_each_graph_and_zero_does_not_claim_service_readiness() {
        using var world = World.Create();
        var descriptor = ComponentValueBehavior.Descriptor;
        var attempts = 0;
        using var runtime = new BehaviorRuntime(world, descriptors: [descriptor with {
            Factory = binding => ++attempts == 1 ? throw new InvalidOperationException("transient") : descriptor.Factory(binding)
        }], initialPoolSize: 0);
        var entity = world.Create(new ComponentA());
        var archetype = world.GetEntityData(entity).Archetype;
        var zero = runtime.Prepare(archetype, 0);
        zero.HasObservations.Should().BeFalse();
        Action validate = () => zero.RequireReady<IComponentValue>();
        validate.Should().Throw<InvalidOperationException>();
        var report = runtime.Prepare(archetype, 2);
        report.CreatedCount.Should().Be(2);
        report.Graphs.Select(x => x.GetBehaviorStatus<IComponentValue>()).Should().Equal(
            BehaviorAvailability.Unavailable, BehaviorAvailability.Ready);
        runtime.TryBorrow<IComponentValue>(entity, out var lease, out var reason).Should().BeTrue();
        using (lease) lease.GetBehavior<IComponentValue>().Should().NotBeNull();
        reason.Should().Be(BehaviorBorrowFailure.None);
        attempts.Should().Be(2);
    }

    [Fact]
    public async Task Explicit_repair_restores_a_failed_capability_without_query_time_retries() {
        using var world = World.Create();
        var descriptor = ComponentValueBehavior.Descriptor;
        var broken = true;
        var calls = 0;
        await using var runtime = new BehaviorRuntime(world, descriptors: [descriptor with {
            Factory = binding => { calls++; return broken ? throw new InvalidOperationException("temporarily broken") : descriptor.Factory(binding); }
        }], initialPoolSize: 1);
        var entity = world.Create(new ComponentA { V = 11 });
        var archetype = world.GetEntityData(entity).Archetype;
        using (var lease = runtime.Borrow(entity)) {
            lease.TryGetBehavior<IComponentValue>(out _).Should().BeFalse();
            lease.GetBehaviorStatus<IComponentValue>().Should().Be(BehaviorAvailability.Unavailable);
            lease.Report.Health.Should().Be(BehaviorHealth.Degraded);
        }
        broken = false;
        runtime.TryBorrow<IComponentValue>(entity, out var unavailable, out _).Should().BeFalse();
        unavailable.Dispose();
        calls.Should().Be(1);
        var repaired = await runtime.RepairAsync(archetype);
        repaired.ReplacedCount.Should().Be(1);
        using (var lease = runtime.Borrow<IComponentValue>(entity)) lease.GetBehavior<IComponentValue>().V.Should().Be(11);
        calls.Should().Be(2);
    }

    [Fact]
    public void A_failed_winner_is_not_replaced_by_a_healthy_lower_priority_provider() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [
            FirstAmbiguousBehavior.Descriptor with { Priority = 10, Factory = _ => throw new InvalidOperationException("winner failed") },
            SecondAmbiguousBehavior.Descriptor, StrictOneBehavior.Descriptor
        ], initialPoolSize: 1);
        var entity = world.Create(new ComponentA());
        using var lease = runtime.Borrow(entity);
        lease.GetBehaviorStatus<IAmbiguousBehavior>().Should().Be(BehaviorAvailability.Unavailable);
        lease.TryGetBehavior<IAmbiguousBehavior>(out _).Should().BeFalse();
        lease.GetBehaviorStatus<IStrictConsumer>().Should().Be(BehaviorAvailability.Unavailable);
        lease.GetBehaviors<IAmbiguousBehavior>().Should().ContainSingle().Which.Should().BeOfType<SecondAmbiguousBehavior>();
        lease.Report.Issues.Should().Contain(x => x.Kind == BehaviorIssueKind.StrongDependency);
        Exception? failure = null;
        try { lease.GetBehavior<IAmbiguousBehavior>(); } catch (Exception error) { failure = error; }
        failure.Should().BeOfType<BehaviorQueryException>().Which.Availability.Should().Be(BehaviorAvailability.Unavailable);
    }

    [Fact]
    public void A_static_ambiguity_cycle_keeps_healthy_peers_without_reselecting_or_constructing_blocked_nodes() {
        using var world = World.Create();
        var calls = 0;
        using var runtime = new BehaviorRuntime(world, descriptors: [
            StrictCycleABehavior.Descriptor with { Factory = _ => { calls++; throw new Exception("must not execute"); } },
            StrictCycleBBehavior.Descriptor with { Factory = _ => { calls++; throw new Exception("must not execute"); } },
            StrictCycleXBehavior.Descriptor, StrictCycleYBehavior.Descriptor
        ], initialPoolSize: 1);
        var entity = world.Create();
        using var lease = runtime.Borrow(entity);
        calls.Should().Be(0);
        lease.GetBehaviorStatus<IStrictCycleA>().Should().Be(BehaviorAvailability.Ambiguous);
        lease.TryGetBehavior<IStrictCycleA>(out _).Should().BeFalse();
        lease.GetBehaviors<IStrictCycleA>().Should().ContainSingle().Which.Should().BeOfType<StrictCycleXBehavior>();
        lease.GetBehaviors<IStrictCycleB>().Should().ContainSingle().Which.Should().BeOfType<StrictCycleYBehavior>();
        lease.Report.ReadyImplementations.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Strong_cycles_fail_together_while_unrelated_objects_survive(bool reverse) {
        using var world = World.Create();
        BehaviorDescriptor[] descriptors = [StrictCycleABehavior.Descriptor,
            StrictCycleBBehavior.Descriptor with { Factory = _ => throw new InvalidOperationException("cycle failure") },
            ComponentValueBehavior.Descriptor];
        using var runtime = new BehaviorRuntime(world, descriptors: reverse ? descriptors.Reverse().ToArray() : descriptors, initialPoolSize: 1);
        var entity = world.Create(new ComponentA { V = 19 });
        using var lease = runtime.Borrow(entity);
        lease.GetBehaviorStatus<IStrictCycleA>().Should().Be(BehaviorAvailability.Unavailable);
        lease.GetBehaviorStatus<IStrictCycleB>().Should().Be(BehaviorAvailability.Unavailable);
        lease.GetBehavior<IComponentValue>().V.Should().Be(19);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mixed_cycles_propagate_failure_only_across_the_strong_edge(bool failConsumer) {
        using var world = World.Create();
        var a = WeakCycleABehavior.Descriptor;
        var b = WeakCycleBBehavior.Descriptor;
        using var runtime = new BehaviorRuntime(world, descriptors: [
            failConsumer ? a with { Factory = _ => throw new InvalidOperationException("A failed") } : a,
            failConsumer ? b : b with { Factory = _ => throw new InvalidOperationException("B failed") }
        ], initialPoolSize: 1);
        var entity = world.Create();
        using var lease = runtime.Borrow(entity);
        lease.GetBehaviorStatus<IWeakCycleB>().Should().Be(BehaviorAvailability.Unavailable);
        if (failConsumer) lease.GetBehaviorStatus<IWeakCycleA>().Should().Be(BehaviorAvailability.Unavailable);
        else lease.GetBehavior<IWeakCycleA>().Others.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RequireAll_is_strong_for_planned_providers_but_an_empty_set_is_complete(bool includeBrokenProvider) {
        using var world = World.Create();
        var strict = RequireAllBehavior.Descriptor;
        BehaviorDescriptor[] descriptors = includeBrokenProvider
            ? [strict, WeakCycleABehavior.Descriptor, WeakCycleBBehavior.Descriptor with { Factory = _ => throw new InvalidOperationException("B failed") }]
            : [strict];
        using var runtime = new BehaviorRuntime(world, descriptors: descriptors, initialPoolSize: 1);
        var entity = world.Create();
        using var lease = runtime.Borrow(entity);
        if (includeBrokenProvider) lease.GetBehaviorStatus<IRequireAll>().Should().Be(BehaviorAvailability.Unavailable);
        else {
            lease.GetBehavior<IRequireAll>().Count.Should().Be(0);
            lease.Report.Health.Should().Be(BehaviorHealth.Complete);
        }
    }

    [Fact]
    public async Task Repair_keeps_old_instances_when_the_candidate_loses_an_existing_capability() {
        using var world = World.Create();
        var improving = false;
        var a = WeakCycleABehavior.Descriptor;
        var c = ComponentValueBehavior.Descriptor;
        await using var runtime = new BehaviorRuntime(world, descriptors: [
            a with { Factory = b => improving ? throw new InvalidOperationException("regression") : a.Factory(b) },
            c with { Factory = b => improving ? c.Factory(b) : throw new InvalidOperationException("initial failure") }
        ], initialPoolSize: 1);
        var entity = world.Create(new ComponentA());
        IWeakCycleA original;
        using (var lease = runtime.Borrow(entity)) original = lease.GetBehavior<IWeakCycleA>();
        improving = true;
        var report = await runtime.RepairAsync(world.GetEntityData(entity).Archetype);
        report.ReplacedCount.Should().Be(0);
        report.RetainedCount.Should().Be(1);
        using (var lease = runtime.Borrow(entity)) {
            lease.GetBehavior<IWeakCycleA>().Should().BeSameAs(original);
            lease.GetBehaviorStatus<IComponentValue>().Should().Be(BehaviorAvailability.Unavailable);
        }
    }

    [Fact]
    public async Task Repair_does_not_trade_a_resolved_optional_service_for_a_new_behavior() {
        using var world = World.Create();
        var improve = false;
        var c = ComponentValueBehavior.Descriptor;
        var provider = new SwitchingProvider(() => improve ? null : new ServiceStamp());
        await using var runtime = new BehaviorRuntime(world, descriptors: [OptionalServiceBehavior.Descriptor,
            c with { Factory = b => improve ? c.Factory(b) : throw new InvalidOperationException("initial failure") }
        ], services: provider, initialPoolSize: 1);
        var entity = world.Create(new ComponentA(), new ServiceComponent());
        using (var lease = runtime.Borrow(entity)) lease.GetBehavior<IOptionalServiceConsumer>().Service.Should().NotBeNull();
        improve = true;
        var report = await runtime.RepairAsync(world.GetEntityData(entity).Archetype);
        report.ReplacedCount.Should().Be(0);
        using (var lease = runtime.Borrow(entity)) lease.GetBehavior<IOptionalServiceConsumer>().Service.Should().NotBeNull();
    }

    [Fact]
    public void Foreach_skips_only_unavailable_archetypes_and_returns_a_report() {
        using var world = World.Create();
        world.Create(new ComponentA { V = 1 });
        world.Create(new ComponentA { V = 2 }, new ComponentB());
        var descriptor = ComponentValueBehavior.Descriptor;
        using var runtime = new BehaviorRuntime(world, descriptors: [descriptor with {
            Factory = binding => binding.Archetype.Signature.Components.ToArray().Any(x => x.Type == typeof(ComponentB))
                ? throw new InvalidOperationException("one archetype broken") : descriptor.Factory(binding)
        }], initialPoolSize: 1);
        var values = new List<int>();
        var report = runtime.ForEach<IComponentValue>(b => values.Add(b.V));
        values.Should().Equal(1);
        report.ProcessedEntityCount.Should().Be(1);
        report.SkippedArchetypes.Should().ContainSingle().Which.Reason.Should().Be(BehaviorBorrowFailure.Unavailable);
        runtime.ActiveLeaseCount.Should().Be(0);
    }

    [Fact]
    public void Business_exceptions_return_the_lease_without_disabling_the_behavior() {
        using var world = World.Create();
        var entity = world.Create(new ComponentA());
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 1);
        Action visit = () => runtime.ForEach<IComponentValue>(_ => throw new InvalidOperationException("business failure"));
        visit.Should().Throw<InvalidOperationException>().WithMessage("business failure");
        runtime.ActiveLeaseCount.Should().Be(0);
        using var lease = runtime.Borrow<IComponentValue>(entity);
        lease.Report.Health.Should().Be(BehaviorHealth.Complete);
    }

    [Fact]
    public void Notification_failures_are_observable_without_invalidating_a_published_graph() {
        using var world = World.Create();
        var entity = world.Create(new ComponentA());
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 0);
        var failure = new InvalidOperationException("observer");
        runtime.AssemblyCompleted += _ => throw failure;
        var report = runtime.Prepare(world.GetEntityData(entity).Archetype, 1);
        report.NotificationErrors.Should().ContainSingle().Which.Should().BeSameAs(failure);
        using var lease = runtime.Borrow(entity);
        lease.GetBehavior<IComponentValue>().Should().NotBeNull();
    }

    [Fact]
    public async Task Repair_cancellation_before_commit_keeps_the_original_instances() {
        using var world = World.Create();
        using var cancellation = new CancellationTokenSource();
        var restoring = false;
        var a = WeakCycleABehavior.Descriptor;
        var c = ComponentValueBehavior.Descriptor;
        await using var runtime = new BehaviorRuntime(world, descriptors: [a, c with { Factory = binding => {
            if (!restoring) throw new InvalidOperationException("initial failure");
            cancellation.Cancel();
            return c.Factory(binding);
        } }], initialPoolSize: 1);
        var entity = world.Create(new ComponentA());
        IWeakCycleA original;
        using (var lease = runtime.Borrow(entity)) original = lease.GetBehavior<IWeakCycleA>();
        restoring = true;
        Func<Task> repair = () => runtime.RepairAsync(world.GetEntityData(entity).Archetype, cancellation.Token).AsTask();
        await repair.Should().ThrowAsync<OperationCanceledException>();
        using (var lease = runtime.Borrow(entity)) {
            lease.GetBehavior<IWeakCycleA>().Should().BeSameAs(original);
            lease.GetBehaviorStatus<IComponentValue>().Should().Be(BehaviorAvailability.Unavailable);
        }
    }

    [Fact]
    public async Task Repair_refuses_active_leases_without_running_factories() {
        using var world = World.Create();
        var calls = 0;
        var descriptor = ComponentValueBehavior.Descriptor;
        await using var runtime = new BehaviorRuntime(world, descriptors: [descriptor with { Factory = b => { calls++; return descriptor.Factory(b); } }], initialPoolSize: 1);
        var entity = world.Create(new ComponentA());
        var lease = runtime.Borrow(entity);
        Task pending;
        try { pending = runtime.RepairAsync(world.GetEntityData(entity).Archetype).AsTask(); }
        finally { lease.Dispose(); }
        Func<Task> repair = () => pending;
        await repair.Should().ThrowAsync<InvalidOperationException>().WithMessage("*active leases*");
        calls.Should().Be(1);
    }

    [Fact]
    public async Task Repair_returns_committed_state_even_when_old_graph_cleanup_fails() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var c = ComponentValueBehavior.Descriptor;
        var old = LifetimeSecondBehavior.Descriptor;
        var restore = false;
        await using var runtime = new BehaviorRuntime(world, descriptors: [
            old with { Factory = b => { var instance = (LifetimeSecondBehavior)old.Factory(b); instance.Trace = trace; return instance; } },
            c with { Factory = b => restore ? c.Factory(b) : throw new InvalidOperationException("initial failure") }
        ], services: new GateProvider(new LifetimeGate()), initialPoolSize: 1);
        var entity = world.Create(new ComponentA());
        using (var lease = runtime.Borrow(entity)) lease.GetBehaviorStatus<IComponentValue>().Should().Be(BehaviorAvailability.Unavailable);
        restore = true;
        trace.ThrowCleanup = true;
        var report = await runtime.RepairAsync(world.GetEntityData(entity).Archetype);
        report.Committed.Should().BeTrue();
        report.ReplacedCount.Should().Be(1);
        report.CleanupErrors.Should().ContainSingle().Which.Message.Should().Be("cleanup failed");
        trace.ThrowCleanup = false;
        using (var lease = runtime.Borrow<IComponentValue>(entity)) lease.GetBehavior<IComponentValue>().Should().NotBeNull();
    }

    [Fact]
    public void A_connection_protocol_failure_rolls_back_new_graphs_without_touching_the_old_pool() {
        using var world = World.Create();
        var calls = 0;
        var cleanup = new List<int>();
        var descriptor = new BehaviorDescriptor {
            Priority = 0, RequiredComponents = [], ExcludedComponents = [], ComponentDependencies = [], BehaviorDependencies = [],
            Type = typeof(ProtocolProbeBehavior), SchemaVersion = BehaviorDescriptor.CurrentSchemaVersion,
            Contracts = [RegisteredType.FromContract<IProtocolProbe>()],
            Factory = b => new ProtocolProbeBehavior(b, ++calls, cleanup)
        };
        using var runtime = new BehaviorRuntime(world, descriptors: [descriptor], initialPoolSize: 0);
        var entity = world.Create();
        var archetype = world.GetEntityData(entity).Archetype;
        runtime.Prepare(archetype, 1);
        IProtocolProbe original;
        using (var lease = runtime.Borrow(entity)) original = lease.GetBehavior<IProtocolProbe>();
        Action prepare = () => runtime.Prepare(archetype, 3);
        prepare.Should().Throw<InvalidOperationException>().WithMessage("connection protocol failure");
        cleanup.Should().Equal(3, 2);
        runtime.GetPool(archetype).AvailableCount.Should().Be(1);
        using (var lease = runtime.Borrow(entity)) lease.GetBehavior<IProtocolProbe>().Should().BeSameAs(original);
    }

    [Fact]
    public void Busy_ready_instances_are_distinguished_from_failed_idle_instances() {
        using var world = World.Create();
        var c = ComponentValueBehavior.Descriptor;
        var attempts = 0;
        using var runtime = new BehaviorRuntime(world, descriptors: [c with {
            Factory = b => ++attempts == 1 ? c.Factory(b) : throw new InvalidOperationException("expansion failed")
        }], initialPoolSize: 1);
        var entity = world.Create(new ComponentA());
        using var active = runtime.Borrow<IComponentValue>(entity);
        runtime.TryBorrow<IComponentValue>(entity, out var missing, out var reason).Should().BeFalse();
        missing.Dispose();
        reason.Should().Be(BehaviorBorrowFailure.Busy);
        runtime.TryBorrow<IComponentValue>(entity, out missing, out reason).Should().BeFalse();
        missing.Dispose();
        reason.Should().Be(BehaviorBorrowFailure.Busy);
        attempts.Should().Be(2);
    }

    [Fact]
    public void Successful_default_value_services_are_tracked_as_provided() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [OptionalResourceBehavior.Descriptor],
            resources: new Dictionary<Type, object> { [typeof(int?)] = 0 }, initialPoolSize: 1);
        var entity = world.Create();
        using var lease = runtime.Borrow(entity);
        lease.GetBehavior<IOptionalResourceProbe>().Number.Should().Be(0);
        lease.Report.ResolvedOptionalExternalFields.Should().Contain(x => x.FieldName == "_number");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(128)]
    [InlineData(1024)]
    public void Warm_capability_borrow_and_query_do_not_allocate(int poolSize) {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: poolSize);
        var entity = world.Create(new ComponentA());
        for (var i = 0; i < 1000; i++) { using var lease = runtime.Borrow<IComponentValue>(entity); lease.GetBehavior<IComponentValue>(); }
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10000; i++) { using var lease = runtime.Borrow<IComponentValue>(entity); lease.GetBehavior<IComponentValue>(); }
        (GC.GetAllocatedBytesForCurrentThread() - before).Should().Be(0);
    }

    [Fact]
    public async Task A_leased_prewarmed_async_capability_reports_busy_instead_of_needing_preparation() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var descriptor = LifetimeAsyncBehavior.Descriptor;
        await using var runtime = new BehaviorRuntime(world, descriptors: [descriptor with { Factory = b => {
            var instance = (LifetimeAsyncBehavior)descriptor.Factory(b); instance.Trace = trace; return instance;
        } }], services: new GateProvider(new LifetimeGate()), initialPoolSize: 0);
        var entity = world.Create();
        await runtime.PrepareAsync(world.GetEntityData(entity).Archetype, 1);
        using var active = runtime.Borrow<ILifetimeAsync>(entity);
        runtime.TryBorrow<ILifetimeAsync>(entity, out var unavailable, out var reason).Should().BeFalse();
        unavailable.Dispose();
        reason.Should().Be(BehaviorBorrowFailure.Busy);
    }

}

internal interface IWeakCycleA : IBehavior { IReadOnlyList<IWeakCycleB> Others { get; } }
internal interface IWeakCycleB : IBehavior { IWeakCycleA Owner { get; } }
internal interface IRequireAll : IBehavior { int Count { get; } }
[Behavior(AutoRegister = false)]
internal sealed partial class WeakCycleABehavior : BehaviorBase, IWeakCycleA {
    [FromBehavior] private IReadOnlyList<IWeakCycleB> _others;
    public IReadOnlyList<IWeakCycleB> Others => _others;
}
[Behavior(AutoRegister = false)]
internal sealed partial class WeakCycleBBehavior : BehaviorBase, IWeakCycleB {
    [FromBehavior] private IWeakCycleA _owner;
    public IWeakCycleA Owner => _owner;
}
[Behavior(AutoRegister = false)]
internal sealed partial class RequireAllBehavior : BehaviorBase, IRequireAll {
    [FromBehavior(RequireAll = true)] private IReadOnlyList<IWeakCycleB> _others;
    public int Count => _others.Count;
}
internal sealed class SwitchingProvider(Func<object?> resolve) : IServiceProvider {
    public object? GetService(Type type) => resolve();
}

internal interface IProtocolProbe : IBehavior;
internal sealed class ProtocolProbeBehavior(BehaviorBindingContext binding, int attempt, List<int> cleanup) : BehaviorBase(binding), IProtocolProbe, IDisposable {
    protected override void BindComponents(ref Chunk chunk) { }
    protected override void ConnectBehaviors(BehaviorGraph graph) {
        if (attempt == 3) throw new InvalidOperationException("connection protocol failure");
    }
    public void Dispose() => cleanup.Add(attempt);
}

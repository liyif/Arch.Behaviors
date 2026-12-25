#region

using System.Collections.Concurrent;
using Arch.Behaviors.Attributes;
using Arch.Core;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class BehaviorParallelTests {
    private const int Size = 8193;

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Visits_each_entity_once_per_pass_with_exclusive_bindings_and_shared_scoped_service(int degree) {
        using var world = World.Create();
        var entities = new Entity[Size];
        for (int i = 0; i < Size; i++)
            entities[i] = i % 3 == 0 ? world.Create(new ComponentA { V = i }, new ComponentB()) : world.Create(new ComponentA { V = i });
        var missing = world.Create(new ComponentD());
        using var root = new ServiceCollection().AddSingleton(world)
            .AddScoped<ParallelCounter>().AddScoped<BehaviorRuntime<ParallelGroup>>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<BehaviorRuntime<ParallelGroup>>();
        var caller = Environment.CurrentManagedThreadId;
        var seen = new ConcurrentDictionary<BehaviorGraph, byte>();
        for (int pass = 0; pass < 2; pass++) {
            var report = runtime.ParallelForEach<IParallelUpdate>(target => {
                seen.TryAdd(target.Graph, 0);
                target.Increment();
            }, degree);
            report.ProcessedEntityCount.Should().Be(Size);
            var skip = report.SkippedArchetypes.Should().ContainSingle().Which;
            skip.Archetype.Should().BeSameAs(world.GetArchetype(missing));
            skip.Reason.Should().Be(BehaviorBorrowFailure.Missing);
            runtime.ActiveLeaseCount.Should().Be(0);
        }

        var counter = scope.ServiceProvider.GetRequiredService<ParallelCounter>();
        counter.CreatedOn.Should().Be(caller);
        counter.Calls.Should().Be(2 * Size);
        for (int i = 0; i < Size; i++)
            Assert.Equal(i + 2, world.Get<ComponentA>(entities[i]).V);
        var expected = 0;
        foreach (var entity in entities.Take(2)) {
            var archetype = world.GetArchetype(entity);
            var workers = Math.Min(degree, archetype.ChunkCount);
            runtime.GetPool(archetype).AvailableCount.Should().Be(workers);
            expected += workers;
        }
        seen.Count.Should().Be(expected);
        seen.Keys.Should().OnlyContain(graph => !graph.Binding.IsBound);
    }

    [Fact]
    public void Separate_chunks_can_run_concurrently_and_never_share_a_graph() {
        using var world = World.Create();
        for (var i = 0; i < Size; i++) world.Create(new ComponentA { V = i });
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        using var barrier = new Barrier(2);
        var first = new ConcurrentDictionary<IComponentValue, int>();
        runtime.ParallelForEach<IComponentValue>(target => {
            if (!first.TryAdd(target, Environment.CurrentManagedThreadId)) return;
            var before = target.V;
            if (!barrier.SignalAndWait(TimeSpan.FromSeconds(10))) throw new TimeoutException();
            Assert.Equal(before, target.V);
        }, maxDegreeOfParallelism: 2);
        first.Values.Distinct().Should().HaveCount(2);
    }

    [Fact]
    public void Degraded_pool_uses_remaining_ready_graph_without_retry_or_skipping_chunks() {
        using var world = World.Create();
        for (var i = 0; i < Size; i++) world.Create(new ComponentA { V = i });
        var attempts = 0;
        var descriptor = ComponentValueBehavior.Descriptor;
        using var runtime = new BehaviorRuntime(world, descriptors: [descriptor with {
            Factory = binding => ++attempts == 1 ? descriptor.Factory(binding) : throw new InvalidOperationException()
        }]);
        for (int pass = 0; pass < 2; pass++) {
            int calls = 0;
            var report = runtime.ParallelForEach<IComponentValue>(_ => Interlocked.Increment(ref calls), 3);
            calls.Should().Be(Size);
            report.SkippedArchetypes.Should().BeEmpty();
        }
        attempts.Should().Be(2);
        runtime.ActiveLeaseCount.Should().Be(0);
    }

    [Fact]
    public void Skip_reasons_match_serial_traversal_for_ambiguous_and_unavailable_contracts() {
        using var world = World.Create();
        world.Create(new ComponentA());
        using var ambiguous = new BehaviorRuntime(world, descriptors: [
            FirstAmbiguousBehavior.Descriptor, SecondAmbiguousBehavior.Descriptor
        ]);
        using var failed = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor with {
            Factory = _ => throw new InvalidOperationException()
        }]);
        ambiguous.ParallelForEach<IAmbiguousBehavior>(_ => throw new Exception()).SkippedArchetypes
            .Should().ContainSingle().Which.Reason.Should().Be(BehaviorBorrowFailure.Ambiguous);
        failed.ParallelForEach<IComponentValue>(_ => throw new Exception()).SkippedArchetypes
            .Should().ContainSingle().Which.Reason.Should().Be(BehaviorBorrowFailure.Unavailable);
        failed.ActiveLeaseCount.Should().Be(0);
    }

    [Fact]
    public async Task Async_only_pool_uses_prepared_capacity_and_reports_busy_or_unprepared() {
        using var world = World.Create();
        var entity = world.Create(new ComponentA());
        for (int i = 1; i < Size; i++) world.Create(new ComponentA());
        var trace = new LifetimeTrace();
        var descriptor = LifetimeAsyncBehavior.Descriptor;
        await using var runtime = new BehaviorRuntime(world, descriptors: [descriptor with {
            Factory = binding => {
                var behavior = (LifetimeAsyncBehavior)descriptor.Factory(binding);
                behavior.Trace = trace;
                return behavior;
            }
        }], services: new GateProvider(new LifetimeGate()));
        var calls = 0;
        BehaviorIterationReport Run() => runtime.ParallelForEach<ILifetimeAsync>(_ => Interlocked.Increment(ref calls), 3);
        Run().SkippedArchetypes.Should().ContainSingle().Which.Reason.Should().Be(BehaviorBorrowFailure.AsyncPreparationRequired);
        (await runtime.PrepareAsync(world.GetArchetype(entity), 1)).ThrowIfIncomplete();
        using (var lease = runtime.Borrow<ILifetimeAsync>(entity)) {
            Run().SkippedArchetypes.Should().ContainSingle().Which.Reason.Should().Be(BehaviorBorrowFailure.Busy);
        }
        Run().ProcessedEntityCount.Should().Be(Size);
        calls.Should().Be(Size);
        runtime.ActiveLeaseCount.Should().Be(0);
        await runtime.DisposeAsync();
        trace.Cleanup.Should().Equal("async");
    }

    [Fact]
    public void Preparation_failure_returns_every_previous_borrow_before_any_callback() {
        using var world = World.Create();
        var entity = world.Create(new ComponentA());
        for (int i = 1; i < Size; i++) world.Create(new ComponentA());
        var original = ComponentValueBehavior.Descriptor;
        int attempts = 0, calls = 0;
        using var runtime = new BehaviorRuntime(world, descriptors: [original with {
            Factory = binding => ++attempts == 2 ? throw new OperationCanceledException() : original.Factory(binding)
        }]);
        Action run = () => runtime.ParallelForEach<IComponentValue>(_ => calls++, 2);
        run.Should().Throw<OperationCanceledException>();
        calls.Should().Be(0);
        runtime.ActiveLeaseCount.Should().Be(0);
        runtime.GetPool(world.GetArchetype(entity)).AvailableCount.Should().Be(1);
        runtime.ForEach<IComponentValue>(_ => { }).ProcessedEntityCount.Should().Be(Size);
    }

    [Fact]
    public void Callback_failure_and_reentry_leave_all_pools_usable() {
        using var world = World.Create();
        var first = world.Create(new ComponentA());
        var second = world.Create(new ComponentA(), new ComponentB());
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        Action run = () => runtime.ParallelForEach<IComponentValue>(_ => throw new ApplicationException("tick"), 2);
        run.Should().Throw<AggregateException>().Which.Flatten().InnerExceptions.Should().AllBeOfType<ApplicationException>();
        Action nested = () => runtime.ParallelForEach<IComponentValue>(_ => runtime.Borrow(first));
        nested.Should().Throw<AggregateException>().Which.Flatten().InnerExceptions.Should().AllBeOfType<InvalidOperationException>();
        runtime.ActiveLeaseCount.Should().Be(0);
        runtime.GetPool(world.GetArchetype(first)).AvailableCount.Should().Be(1);
        runtime.GetPool(world.GetArchetype(second)).AvailableCount.Should().Be(1);
        runtime.ParallelForEach<IComponentValue>(_ => { }).ProcessedEntityCount.Should().Be(2);
    }

    [Fact]
    public void Empty_world_and_invalid_arguments() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world);
        runtime.ParallelForEach<IComponentValue>(_ => throw new Exception()).ProcessedEntityCount.Should().Be(0);
        Assert.Throws<ArgumentNullException>(() => runtime.ParallelForEach<IComponentValue>(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.ParallelForEach<IComponentValue>(_ => { }, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.ParallelForEach<IComponentValue>(_ => { }, -2));
    }
}

internal sealed class ParallelGroup;
internal sealed class ParallelCounter {
    public int CreatedOn { get; } = Environment.CurrentManagedThreadId;
    public int Calls;
}
internal interface IParallelUpdate : IBehavior {
    BehaviorGraph Graph { get; }
    void Increment();
}

[Behavior, BehaviorGroup<ParallelGroup>]
internal sealed partial class ParallelUpdate : BehaviorBase, IParallelUpdate {
    [FromComponent] private ComponentRef<ComponentA> _component;
    [FromService] private ParallelCounter _counter;
    public BehaviorGraph Graph => Binding.Graph;
    public void Increment() {
        _component.Value.V++;
        Interlocked.Increment(ref _counter.Calls);
    }
}

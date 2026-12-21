#region

using Arch.Behaviors.Attributes;
using Arch.Core;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class BehaviorLifetimeTests {
    [Fact]
    public async Task Standard_async_scope_cleans_owned_behavior_and_lazily_resolved_service_once() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        await using var root = new ServiceCollection()
            .AddSingleton(world)
            .AddSingleton(new BehaviorOptions { Descriptors = [Async(trace)] })
            .AddScoped<ILifetimeGate, LifetimeGate>()
            .AddScoped<BehaviorRuntime>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        LifetimeGate gate;
        await using (var scope = root.CreateAsyncScope()) {
            var runtime = scope.ServiceProvider.GetRequiredService<BehaviorRuntime>();
            (await runtime.PrepareAsync(world.GetArchetype(world.Create()), 1)).ThrowIfIncomplete();
            gate = (LifetimeGate)scope.ServiceProvider.GetRequiredService<ILifetimeGate>();
            gate.Disposals.Should().Be(0);
            trace.Cleanup.Should().BeEmpty();
        }
        gate.Disposals.Should().Be(1);
        trace.Cleanup.Should().Equal("async");
    }

    [Fact]
    public void Injection_failure_cleans_only_unavailable_owned_behaviors_and_preserves_both_errors() {
        using var world = World.Create();
        var trace = new LifetimeTrace { ThrowCleanup = true };
        var runtime = new BehaviorRuntime(world, descriptors: [First(trace), Second(trace)], initialPoolSize: 1);
        var e = world.Create();
        using (var lease = runtime.Borrow(e)) {
            lease.GetBehavior<ILifetimeFirst>().Should().NotBeNull();
            lease.GetBehaviorStatus<ILifetimeSecond>().Should().Be(BehaviorAvailability.Unavailable);
            lease.Report.Issues.Should().Contain(x => x.Kind == BehaviorIssueKind.ExternalDependency)
                .And.Contain(x => x.Kind == BehaviorIssueKind.Cleanup && x.Error!.Message == "cleanup failed");
        }
        trace.Cleanup.Should().Equal("second");
        runtime.ActiveLeaseCount.Should().Be(0);
        runtime.Dispose();
        trace.Cleanup.Should().Equal("second", "first");
    }

    [Fact]
    public void A_local_prewarm_failure_does_not_rollback_prior_graphs_or_retry_implicitly() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var original = First(trace);
        var attempt = 0;
        var descriptor = original with { Factory = binding => ++attempt == 2 ? throw new InvalidOperationException("second graph failed") : original.Factory(binding) };
        using var runtime = new BehaviorRuntime(world, descriptors: [descriptor], initialPoolSize: 3);
        var e = world.Create();
        var archetype = world.GetEntityData(e).Archetype;
        var pool = runtime.GetPool(archetype);
        pool.AssemblyReports.Select(x => x.Health).Should().Equal(BehaviorHealth.Complete, BehaviorHealth.Degraded, BehaviorHealth.Complete);
        trace.Cleanup.Should().BeEmpty();
        runtime.Prepare(archetype, 2).CreatedCount.Should().Be(0);
        pool.AvailableCount.Should().Be(3);
        attempt.Should().Be(3);
    }

    [Fact]
    public void Return_does_not_dispose_and_runtime_close_rejects_active_leases_without_changing_state() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var runtime = new BehaviorRuntime(world, descriptors: [First(trace)], initialPoolSize: 1);
        var e = world.Create();
        var lease = runtime.Borrow(e);
        runtime.ActiveLeaseCount.Should().Be(1);
        Action close = runtime.Dispose;
        close.Should().Throw<InvalidOperationException>().WithMessage("*1 active*");
        runtime.IsDisposed.Should().BeFalse();
        lease.Dispose();
        runtime.ActiveLeaseCount.Should().Be(0);
        trace.Cleanup.Should().BeEmpty();
        runtime.Dispose(); runtime.Dispose();
        trace.Cleanup.Should().Equal("first");
        Action borrow = () => { using var late = runtime.Borrow(e); };
        borrow.Should().Throw<ObjectDisposedException>();
        world.IsAlive(e).Should().BeTrue();
    }

    [Fact]
    public void Closing_continues_after_cleanup_errors_and_never_disposes_borrowed_services() {
        using var world = World.Create();
        var trace = new LifetimeTrace { ThrowCleanup = true };
        var service = new LifetimeGate();
        var provider = new GateProvider(service);
        var runtime = new BehaviorRuntime(world, descriptors: [First(trace), Second(trace)], services: provider, initialPoolSize: 1);
        var e = world.Create();
        using (var lease = runtime.Borrow(e)) { }
        Action close = runtime.Dispose;
        close.Should().Throw<AggregateException>();
        trace.Cleanup.Should().Equal("second", "first");
        service.Disposals.Should().Be(0);
        runtime.IsDisposed.Should().BeTrue();
        runtime.Dispose();
        trace.Cleanup.Should().HaveCount(2);
    }

    [Fact]
    public void A_shared_factory_result_is_rejected_without_disposing_the_original_graph() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var original = First(trace);
        BehaviorBase? shared = null;
        var descriptor = original with { Factory = binding => shared ??= original.Factory(binding) };
        var runtime = new BehaviorRuntime(world, descriptors: [descriptor], initialPoolSize: 1);
        var e = world.Create();
        var first = runtime.Borrow(e);
        using (var second = runtime.Borrow(e)) {
            second.GetBehaviorStatus<ILifetimeFirst>().Should().Be(BehaviorAvailability.Unavailable);
            second.Report.Issues.Should().Contain(x => x.Kind == BehaviorIssueKind.Construction && x.Error!.Message.Contains("already"));
        }
        trace.Cleanup.Should().BeEmpty();
        first.GetBehavior<ILifetimeFirst>().Should().BeSameAs(shared);
        first.Dispose();
        runtime.Dispose();
        trace.Cleanup.Should().Equal("first");
    }

    [Fact]
    public void Wrong_type_factory_result_is_not_adopted_or_disposed() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var wrong = Second(trace);
        BehaviorBase? rejected = null;
        var descriptor = First(trace) with { Factory = binding => rejected = wrong.Factory(binding) };
        using var runtime = new BehaviorRuntime(world, descriptors: [descriptor], initialPoolSize: 1);
        var e = world.Create();
        using (var lease = runtime.Borrow(e)) {
            lease.GetBehaviorStatus<ILifetimeFirst>().Should().Be(BehaviorAvailability.Unavailable);
            lease.Report.Issues.Should().Contain(x => x.Kind == BehaviorIssueKind.Construction && x.Error!.Message.Contains("declared concrete type"));
        }
        rejected.Should().NotBeNull();
        trace.Cleanup.Should().BeEmpty();
        ((IDisposable)rejected!).Dispose(); // remains the factory's responsibility
        trace.Cleanup.Should().Equal("second");
    }

    [Fact]
    public void Reentrant_factory_is_quarantined_without_reentrant_mutation() {
        using var world = World.Create();
        var e = world.Create();
        BehaviorRuntime runtime = null!;
        var original = First(new LifetimeTrace());
        var descriptor = original with { Factory = binding => { runtime.Prepare(world.GetEntityData(e).Archetype, 0); return original.Factory(binding); } };
        runtime = new BehaviorRuntime(world, descriptors: [descriptor]);
        using (var lease = runtime.Borrow(e)) {
            lease.GetBehaviorStatus<ILifetimeFirst>().Should().Be(BehaviorAvailability.Unavailable);
            lease.Report.Issues.Should().Contain(x => x.Error != null && x.Error.Message.Contains("reenter"));
        }
        runtime.ActiveLeaseCount.Should().Be(0);
        runtime.Dispose();
    }

    [Fact]
    public void Business_code_can_borrow_an_independent_nested_graph() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [First(new LifetimeTrace())], initialPoolSize: 1);
        var e = world.Create();
        runtime.ForEach<ILifetimeFirst>(outer => {
            using var nested = runtime.Borrow(e);
            nested.GetBehavior<ILifetimeFirst>().Should().NotBeSameAs(outer);
            runtime.ActiveLeaseCount.Should().Be(2);
        });
        runtime.ActiveLeaseCount.Should().Be(0);
    }

    [Fact]
    public void Prepare_zero_validates_without_factories_and_does_not_count_active_graphs_as_available() {
        using var world = World.Create();
        var calls = 0;
        var original = First(new LifetimeTrace());
        using var runtime = new BehaviorRuntime(world, descriptors: [original with { Factory = b => { calls++; return original.Factory(b); } }], initialPoolSize: 8);
        var e = world.Create();
        var archetype = world.GetEntityData(e).Archetype;
        runtime.Prepare(archetype, 0);
        calls.Should().Be(0);
        runtime.Prepare(archetype, 2);
        var lease = runtime.Borrow(e);
        runtime.Prepare(archetype, 2);
        calls.Should().Be(3);
        runtime.GetPool(archetype).AvailableCount.Should().Be(2);
        lease.Dispose();
    }

    [Fact]
    public async Task Async_only_behaviors_require_async_preparation_and_close() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var runtime = new BehaviorRuntime(world, descriptors: [Async(trace)], services: new GateProvider(new LifetimeGate()));
        var e = world.Create();
        var archetype = world.GetEntityData(e).Archetype;
        Action borrow = () => { using var lease = runtime.Borrow(e); };
        borrow.Should().Throw<InvalidOperationException>().WithMessage("*PrepareAsync*");
        await runtime.PrepareAsync(archetype, 1);
        using (var lease = runtime.Borrow(e)) {
            borrow.Should().Throw<InvalidOperationException>();
            runtime.ActiveLeaseCount.Should().Be(1);
        }
        Action close = runtime.Dispose;
        close.Should().Throw<InvalidOperationException>().WithMessage("*DisposeAsync*");
        runtime.IsDisposed.Should().BeFalse();
        await runtime.DisposeAsync();
        await runtime.DisposeAsync();
        trace.Cleanup.Should().Equal("async");
        runtime.IsDisposed.Should().BeTrue();
    }

    [Fact]
    public async Task Degraded_async_preparation_awaits_failed_node_cleanup_and_keeps_the_runtime_guarded() {
        using var world = World.Create();
        var trace = new LifetimeTrace { CleanupRelease = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var runtime = new BehaviorRuntime(world, descriptors: [Async(trace)]); // required gate missing
        var e = world.Create();
        var archetype = world.GetEntityData(e).Archetype;
        var pending = runtime.PrepareAsync(archetype, 1).AsTask();
        await trace.CleanupStarted.Task;
        pending.IsCompleted.Should().BeFalse();
        Action borrow = () => { using var lease = runtime.Borrow(e); };
        borrow.Should().Throw<InvalidOperationException>().WithMessage("*reenter*");
        trace.CleanupRelease.SetResult();
        var report = await pending;
        report.Graphs.Should().ContainSingle().Which.Health.Should().Be(BehaviorHealth.Degraded);
        trace.Cleanup.Should().Equal("async");
        runtime.ActiveLeaseCount.Should().Be(0);
        await runtime.DisposeAsync();
    }

    [Fact]
    public async Task Async_close_refuses_an_active_lease_and_allows_retry_after_return() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var runtime = new BehaviorRuntime(world, descriptors: [First(trace)], initialPoolSize: 1);
        var e = world.Create();
        Task failure;
        {
            var lease = runtime.Borrow(e);
            failure = runtime.DisposeAsync().AsTask();
            failure.IsFaulted.Should().BeTrue();
            runtime.IsDisposed.Should().BeFalse();
            lease.Dispose();
        }
        Func<Task> close = () => failure;
        await close.Should().ThrowAsync<InvalidOperationException>();
        await runtime.DisposeAsync();
        trace.Cleanup.Should().Equal("first");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Async_close_prefers_async_disposal_but_sync_close_uses_sync(bool asynchronous) {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var descriptor = LifetimeDualBehavior.Descriptor;
        var runtime = new BehaviorRuntime(world, descriptors: [descriptor with { Factory = b => {
            var instance = (LifetimeDualBehavior)descriptor.Factory(b); instance.Trace = trace; return instance;
        } }], initialPoolSize: 1);
        var e = world.Create();
        using (var lease = runtime.Borrow(e)) { }
        if (asynchronous) await runtime.DisposeAsync(); else runtime.Dispose();
        trace.Cleanup.Should().Equal(asynchronous ? "dual-async" : "dual-sync");
    }

    [Fact]
    public void Canceled_prepare_on_existing_pool_preserves_previously_available_graphs() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var original = First(trace);
        var calls = 0;
        using var runtime = new BehaviorRuntime(world, descriptors: [original with { Factory = b =>
            ++calls == 3 ? throw new OperationCanceledException("batch canceled") : original.Factory(b) }], initialPoolSize: 0);
        var e = world.Create();
        var archetype = world.GetEntityData(e).Archetype;
        runtime.Prepare(archetype, 1);
        var pool = runtime.GetPool(archetype);
        Action prepare = () => runtime.Prepare(archetype, 3);
        prepare.Should().Throw<OperationCanceledException>();
        pool.AvailableCount.Should().Be(1);
        trace.Cleanup.Should().Equal("first");
        using var lease = runtime.Borrow(e);
        lease.GetBehavior<ILifetimeFirst>().Should().NotBeNull();
    }

    [Fact]
    public async Task Canceled_async_batch_cleans_previously_prepared_graphs_too() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var provider = new FailingSecondGateProvider();
        var runtime = new BehaviorRuntime(world, descriptors: [Async(trace)], services: provider);
        var e = world.Create();
        var archetype = world.GetEntityData(e).Archetype;
        Func<Task> prepare = () => runtime.PrepareAsync(archetype, 2).AsTask();
        await prepare.Should().ThrowAsync<OperationCanceledException>();
        trace.Cleanup.Should().Equal("async", "async");
        runtime.GetPool(archetype).AvailableCount.Should().Be(0);
        await runtime.DisposeAsync();
    }

    [Fact]
    public void Cleanup_reentry_is_rejected_and_does_not_prevent_runtime_finalization() {
        using var world = World.Create();
        var trace = new LifetimeTrace();
        var runtime = new BehaviorRuntime(world, descriptors: [First(trace)], initialPoolSize: 1);
        var e = world.Create();
        using (var lease = runtime.Borrow(e)) { }
        trace.OnCleanup = runtime.Dispose;
        Action close = runtime.Dispose;
        close.Should().Throw<AggregateException>().Which.InnerExceptions.Should().Contain(x => x.Message.Contains("reenter"));
        runtime.IsDisposed.Should().BeTrue();
        runtime.Dispose();
        trace.Cleanup.Should().Equal("first");
    }

    [Fact]
    public void Factories_cannot_query_partially_created_graphs() {
        using var world = World.Create();
        var original = First(new LifetimeTrace());
        using var runtime = new BehaviorRuntime(world, descriptors: [original with { Factory = binding => {
            binding.Graph.GetBehavior<ILifetimeFirst>();
            return original.Factory(binding);
        } }]);
        var e = world.Create();
        using (var lease = runtime.Borrow(e)) {
            lease.GetBehaviorStatus<ILifetimeFirst>().Should().Be(BehaviorAvailability.Unavailable);
            lease.Report.Issues.Should().Contain(x => x.Kind == BehaviorIssueKind.Construction && x.Error!.InnerException is InvalidOperationException);
        }
        runtime.ActiveLeaseCount.Should().Be(0);
    }

    private static BehaviorDescriptor First(LifetimeTrace trace) {
        var descriptor = LifetimeFirstBehavior.Descriptor;
        return descriptor with { Factory = binding => { var b = (LifetimeFirstBehavior)descriptor.Factory(binding); b.Trace = trace; return b; } };
    }
    private static BehaviorDescriptor Second(LifetimeTrace trace) {
        var descriptor = LifetimeSecondBehavior.Descriptor;
        return descriptor with { Factory = binding => { var b = (LifetimeSecondBehavior)descriptor.Factory(binding); b.Trace = trace; return b; } };
    }
    private static BehaviorDescriptor Async(LifetimeTrace trace) {
        var descriptor = LifetimeAsyncBehavior.Descriptor;
        return descriptor with { Factory = binding => { var b = (LifetimeAsyncBehavior)descriptor.Factory(binding); b.Trace = trace; return b; } };
    }
}

internal sealed class LifetimeTrace {
    public List<string> Cleanup { get; } = new();
    public bool ThrowCleanup;
    public Action? OnCleanup;
    public TaskCompletionSource CleanupStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource? CleanupRelease;
}
internal interface ILifetimeFirst : IBehavior;
internal interface ILifetimeSecond : IBehavior;
internal interface ILifetimeAsync : IBehavior;
internal interface ILifetimeGate;
internal sealed class LifetimeGate : ILifetimeGate, IDisposable { public int Disposals; public void Dispose() => Disposals++; }
internal sealed class GateProvider(ILifetimeGate service) : IServiceProvider { public object? GetService(Type type) => type == typeof(ILifetimeGate) ? service : null; }
[Behavior(AutoRegister = false)]
internal sealed partial class LifetimeFirstBehavior : BehaviorBase, ILifetimeFirst, IDisposable {
    public LifetimeTrace Trace { get; set; } = null!;
    public void Dispose() { Trace.Cleanup.Add("first"); Trace.OnCleanup?.Invoke(); }
}
[Behavior(AutoRegister = false)]
internal sealed partial class LifetimeSecondBehavior : BehaviorBase, ILifetimeSecond, IDisposable {
    [FromService] private ILifetimeGate _gate;
    public LifetimeTrace Trace { get; set; } = null!;
    public void Dispose() { Trace.Cleanup.Add("second"); if (Trace.ThrowCleanup) throw new InvalidOperationException("cleanup failed"); }
}
[Behavior(AutoRegister = false)]
internal sealed partial class LifetimeAsyncBehavior : BehaviorBase, ILifetimeAsync, IAsyncDisposable {
    [FromService] private ILifetimeGate _gate;
    public LifetimeTrace Trace { get; set; } = null!;
    public async ValueTask DisposeAsync() {
        Trace.CleanupStarted.TrySetResult();
        if (Trace.CleanupRelease is not null) await Trace.CleanupRelease.Task;
        Trace.Cleanup.Add("async");
    }
}

internal interface ILifetimeDual : IBehavior;
[Behavior(AutoRegister = false)]
internal sealed partial class LifetimeDualBehavior : BehaviorBase, ILifetimeDual, IDisposable, IAsyncDisposable {
    public LifetimeTrace Trace { get; set; } = null!;
    public void Dispose() => Trace.Cleanup.Add("dual-sync");
    public ValueTask DisposeAsync() { Trace.Cleanup.Add("dual-async"); return default; }
}
internal sealed class FailingSecondGateProvider : IServiceProvider {
    private int _calls;
    public object? GetService(Type type) => ++_calls == 2 ? throw new OperationCanceledException("service factory canceled") : new LifetimeGate();
}

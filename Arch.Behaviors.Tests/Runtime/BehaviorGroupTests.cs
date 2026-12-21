#region

using Arch.Behaviors.Attributes;
using Arch.Behaviors.Tests.Fixtures;
using Arch.Core;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class BehaviorGroupTests {
    private static ServiceProvider Build(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

    private static ServiceCollection Services(World world) {
        var services = new ServiceCollection();
        services.AddSingleton(world).AddScoped<GroupLog>()
            .AddBehaviors<RedGroup>(o => {
                o.InitialPoolSize = 1;
                o.Resources.Add(typeof(GroupName), new GroupName("red"));
            })
            .AddBehaviors<BlueGroup>(o => {
                o.InitialPoolSize = 2;
                o.Resources.Add(typeof(GroupName), new GroupName("blue"));
            });
        return services;
    }

    [Fact]
    public void Default_and_typed_catalogs_are_distinct_and_do_not_consume_DI_enumerables() {
        using var world = World.Create();
        using var root = Build(Services(world).AddBehaviors().AddSingleton(DisabledGroupBehavior.Descriptor));
        using var scope = root.CreateBehaviorScope();
        var sp = scope.ServiceProvider;
        var runtime = sp.GetRequiredService<BehaviorRuntime>();
        runtime.Descriptors.Should().Contain(d => d.Type == typeof(PlainBehavior))
            .And.NotContain(d => d.Type == typeof(CommonGroupBehavior) || d.Type == typeof(DisabledGroupBehavior));
        using var red = new BehaviorRuntime<RedGroup>(world);
        red.Descriptors.Select(d => d.Type).Should().Equal(typeof(CommonGroupBehavior), typeof(RedBehavior));
        sp.GetRequiredService<BehaviorRuntime<BlueGroup>>().Descriptors.Select(d => d.Type)
            .Should().Equal(typeof(BlueBehavior), typeof(CommonGroupBehavior));
    }

    [Fact]
    public void Same_world_shares_components_and_scope_but_not_objects_plans_pools_or_contracts() {
        using var world = World.Create();
        using var root = Build(Services(world).AddScoped<GroupSystem>());
        var e = world.Create(new GroupData());
        var a = world.GetArchetype(e);
        GroupLog log;
        using (var scope = root.CreateBehaviorScope()) {
            var sp = scope.ServiceProvider;
            var system = sp.GetRequiredService<GroupSystem>();
            var red = system.Red;
            var blue = system.Blue;
            red.Should().BeSameAs(sp.GetRequiredService<BehaviorRuntime<RedGroup>>());
            red.Explain(a).Should().NotBeSameAs(blue.Explain(a));
            red.GetPool(a).Should().NotBeSameAs(blue.GetPool(a));
            red.GetPool(a).AvailableCount.Should().Be(1);
            blue.GetPool(a).AvailableCount.Should().Be(2);
            using var l = red.Borrow<ICommonGroup>(e);
            using var r = blue.Borrow<ICommonGroup>(e);
            var x = l.GetBehavior<ICommonGroup>();
            var y = r.GetBehavior<ICommonGroup>();
            x.Should().NotBeSameAs(y);
            log = sp.GetRequiredService<GroupLog>();
            x.Log.Should().BeSameAs(log);
            y.Log.Should().BeSameAs(log);
            x.Name.Should().Be("red");
            y.Name.Should().Be("blue");
            x.Value = 23;
            y.Value.Should().Be(23);
            x.HasRed.Should().BeTrue();
            y.HasRed.Should().BeFalse();
            l.GetBehaviorStatus<IBlue>().Should().Be(BehaviorAvailability.Missing);
            r.GetBehaviorStatus<IRed>().Should().Be(BehaviorAvailability.Missing);

            using var other = root.CreateBehaviorScope();
            using var next = other.ServiceProvider.GetRequiredService<BehaviorRuntime<RedGroup>>().Borrow<ICommonGroup>(e);
            next.GetBehavior<ICommonGroup>().Log.Should().NotBeSameAs(log);
            next.GetBehavior<ICommonGroup>().Value.Should().Be(23);
        }
        log.Events.Should().Equal("blue", "blue", "red", "service");
        world.IsAlive(e).Should().BeTrue();
    }

    [Fact]
    public void Explicit_lists_replace_catalog_including_empty_and_keep_order() {
        using var world = World.Create();
        using var root = Build(new ServiceCollection().AddBehaviors(o => {
            o.World = world;
            o.Descriptors = [];
        }).AddBehaviors<BlueGroup>(o => {
            o.World = world;
            o.Add(RedBehavior.Descriptor);
            o.Add(DisabledGroupBehavior.Descriptor);
        }));
        using var scope = root.CreateBehaviorScope();
        scope.ServiceProvider.GetRequiredService<BehaviorRuntime>().Descriptors.Should().BeEmpty();
        var blue = scope.ServiceProvider.GetRequiredService<BehaviorRuntime<BlueGroup>>();
        blue.Descriptors.Select(x => x.Type).Should().Equal(typeof(RedBehavior), typeof(DisabledGroupBehavior));
        blue.World.Should().BeSameAs(world);
    }

    [Fact]
    public void Existing_scope_can_be_attached_once_and_retains_service_ownership() {
        using var world = World.Create();
        using var root = Build(Services(world));
        var scope = root.CreateScope();
        var sp = scope.ServiceProvider;
        Action unprotected = () => sp.GetRequiredService<BehaviorRuntime<RedGroup>>();
        unprotected.Should().Throw<InvalidOperationException>().WithMessage("*BeginBehaviors*");
        GroupLog log;
        using (scope.BeginBehaviors()) {
            Action again = () => scope.BeginBehaviors();
            again.Should().Throw<InvalidOperationException>();
            var runtime = sp.GetRequiredService<BehaviorRuntime<RedGroup>>();
            using var lease = runtime.Borrow<ICommonGroup>(world.Create(new GroupData()));
            log = lease.GetBehavior<ICommonGroup>().Log;
        }
        log.Events.Should().Equal("red");
        sp.GetRequiredService<GroupLog>().Should().BeSameAs(log);
        scope.Dispose();
        log.Events.Should().Equal("red", "service");
    }

    [Fact]
    public void Lease_veto_leaves_every_group_open_for_retry() {
        using var world = World.Create();
        using var root = Build(Services(world));
        using var scope = root.CreateBehaviorScope();
        var red = scope.ServiceProvider.GetRequiredService<BehaviorRuntime<RedGroup>>();
        var blue = scope.ServiceProvider.GetRequiredService<BehaviorRuntime<BlueGroup>>();
        using (var lease = red.Borrow<IRed>(world.Create(new GroupData()))) {
            Action close = scope.Dispose;
            close.Should().Throw<InvalidOperationException>().WithMessage("*lease*");
            red.IsDisposed.Should().BeFalse();
            blue.IsDisposed.Should().BeFalse();
        }
        scope.Dispose();
        red.IsDisposed.Should().BeTrue();
        blue.IsDisposed.Should().BeTrue();
    }

    [Fact]
    public async Task Async_only_veto_is_retryable_and_async_cleanup_precedes_lazy_service_disposal() {
        using var world = World.Create();
        await using var root = Build(Services(world).AddBehaviors(o => o.Add(AsyncGroupBehavior.Descriptor)));
        await using var scope = root.CreateBehaviorScope();
        var runtime = scope.ServiceProvider.GetRequiredService<BehaviorRuntime>();
        var blue = scope.ServiceProvider.GetRequiredService<BehaviorRuntime<BlueGroup>>();
        (await runtime.PrepareAsync(world.GetArchetype(world.Create(new GroupData())), 1)).ThrowIfIncomplete();
        var log = scope.ServiceProvider.GetRequiredService<GroupLog>();
        Action close = scope.Dispose;
        close.Should().Throw<InvalidOperationException>().WithMessage("*DisposeAsync*");
        blue.IsDisposed.Should().BeFalse();
        log.Events.Should().BeEmpty();
        await scope.DisposeAsync();
        log.Events.Should().Equal("async", "service");
    }

    [Fact]
    public void Cleanup_failure_does_not_skip_other_groups_or_service_disposal() {
        using var world = World.Create();
        using var root = Build(Services(world).AddBehaviors(o => o.Add(FailingGroupBehavior.Descriptor)));
        using var scope = root.CreateBehaviorScope();
        var e = world.Create(new GroupData());
        var red = scope.ServiceProvider.GetRequiredService<BehaviorRuntime<RedGroup>>();
        var bad = scope.ServiceProvider.GetRequiredService<BehaviorRuntime>();
        red.Prepare(world.GetArchetype(e), 1).ThrowIfIncomplete();
        bad.Prepare(world.GetArchetype(e), 1).ThrowIfIncomplete();
        var log = scope.ServiceProvider.GetRequiredService<GroupLog>();
        Action close = scope.Dispose;
        close.Should().Throw<AggregateException>().Which.Flatten().InnerExceptions.Should().ContainSingle()
            .Which.Message.Should().Be("failed");
        red.IsDisposed.Should().BeTrue();
        log.Events.Should().Equal("red", "service");
    }

    [Fact]
    public async Task Cleanup_can_introduce_an_async_only_graph_in_another_group_after_preflight() {
        using var world = World.Create();
        var a = world.GetArchetype(world.Create(new GroupData()));
        await using var root = Build(new ServiceCollection().AddSingleton(world).AddScoped<GroupLog>()
            .AddBehaviors(o => o.Add(AsyncGroupBehavior.Descriptor))
            .AddBehaviors<RedGroup>(o => {
                var other = o.Services.GetRequiredService<BehaviorRuntime>();
                o.Resources.Add(typeof(Action), (Action)(() =>
                    other.PrepareAsync(a, 1).GetAwaiter().GetResult().ThrowIfIncomplete()));
                o.Add(OnCloseBehavior.Descriptor);
            }));
        await using var scope = root.CreateBehaviorScope();
        var sp = scope.ServiceProvider;
        var red = sp.GetRequiredService<BehaviorRuntime<RedGroup>>();
        red.Prepare(a, 1).ThrowIfIncomplete();
        Action close = scope.Dispose;
        close.Should().Throw<AggregateException>().WithMessage("*still open*");
        red.IsDisposed.Should().BeTrue();
        var log = sp.GetRequiredService<GroupLog>();
        log.Events.Should().BeEmpty();
        await scope.DisposeAsync();
        log.Events.Should().Equal("async", "service");
    }

    [Fact]
    public async Task Async_service_disposal_runs_after_behavior_cleanup() {
        using var world = World.Create();
        await using var root = Build(new ServiceCollection().AddSingleton(world).AddScoped<AsyncGroupLog>()
            .AddBehaviors(o => o.Add(AsyncLogConsumerBehavior.Descriptor)));
        await using var scope = root.CreateBehaviorScope();
        var runtime = scope.ServiceProvider.GetRequiredService<BehaviorRuntime>();
        runtime.Prepare(world.GetArchetype(world.Create(new GroupData())), 1).ThrowIfIncomplete();
        var log = scope.ServiceProvider.GetRequiredService<AsyncGroupLog>();
        await scope.DisposeAsync();
        log.Events.Should().Equal("consumer", "async service");
    }

    [Fact]
    public void Duplicate_registration_is_not_silently_shadowed() {
        var services = new ServiceCollection().AddBehaviors<RedGroup>();
        Action duplicate = () => services.AddBehaviors<RedGroup>();
        duplicate.Should().Throw<InvalidOperationException>();
    }
}

internal sealed class RedGroup;
internal sealed class BlueGroup;
internal sealed record GroupSystem(BehaviorRuntime<RedGroup> Red, BehaviorRuntime<BlueGroup> Blue);
internal sealed record GroupName(string Name);
internal sealed class GroupLog : IDisposable {
    public List<string> Events { get; } = new();
    public void Dispose() => Events.Add("service");
}
internal struct GroupData { public int Value; }
internal interface IRed : IBehavior;
internal interface IBlue : IBehavior;
internal interface ICommonGroup : IBehavior {
    int Value { get; set; }
    bool HasRed { get; }
    GroupLog Log { get; }
    string Name { get; }
}

[Behavior, BehaviorGroup<RedGroup>]
internal sealed partial class RedBehavior : BehaviorBase, IRed;

[Behavior, BehaviorGroup<BlueGroup>]
internal sealed partial class BlueBehavior : BehaviorBase, IBlue;

[Behavior(AutoRegister = false), BehaviorGroup<RedGroup>]
internal sealed partial class DisabledGroupBehavior : BehaviorBase, IBlue;

[Behavior, BehaviorGroup<RedGroup>, BehaviorGroup<BlueGroup>]
internal sealed partial class CommonGroupBehavior : BehaviorBase, ICommonGroup, IDisposable {
    [FromBehavior] private IRed? _red;
    [FromComponent] private ComponentRef<GroupData> _data;
    [FromResource] private GroupName _name;
    [FromService] private GroupLog _log;
    public int Value { get => _data.Value.Value; set => _data.Value.Value = value; }
    public bool HasRed => _red != null;
    public string Name => _name.Name;
    public GroupLog Log => _log;
    public void Dispose() => _log.Events.Add(Name);
}

[Behavior(AutoRegister = false)]
internal sealed partial class AsyncGroupBehavior : BehaviorBase, IBlue, IAsyncDisposable {
    [FromService] private GroupLog _log;
    public async ValueTask DisposeAsync() {
        await Task.Yield();
        _log.Events.Add("async");
    }
}

[Behavior(AutoRegister = false)]
internal sealed partial class FailingGroupBehavior : BehaviorBase, IBlue, IDisposable {
    public void Dispose() => throw new InvalidOperationException("failed");
}

[Behavior(AutoRegister = false)]
internal sealed partial class OnCloseBehavior : BehaviorBase, IBlue, IDisposable {
    [FromResource] private Action _onClose;
    public void Dispose() => _onClose();
}

internal sealed class AsyncGroupLog : IAsyncDisposable {
    public List<string> Events { get; } = new();
    public async ValueTask DisposeAsync() {
        await Task.Yield();
        Events.Add("async service");
    }
}

[Behavior(AutoRegister = false)]
internal sealed partial class AsyncLogConsumerBehavior : BehaviorBase, IBlue, IDisposable {
    [FromService] private AsyncGroupLog _log;
    public void Dispose() => _log.Events.Add("consumer");
}

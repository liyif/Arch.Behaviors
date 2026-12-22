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

    private static IServiceCollection Services(World world) => new ServiceCollection()
        .AddSingleton(world)
        .AddScoped<GroupLog>()
        .AddSingleton(new BehaviorOptions<RedGroup> {
            InitialPoolSize = 1,
            Resources = new Dictionary<Type, object> { [typeof(GroupName)] = new GroupName("red") }
        })
        .AddSingleton(new BehaviorOptions<BlueGroup> {
            InitialPoolSize = 2,
            Resources = new Dictionary<Type, object> { [typeof(GroupName)] = new GroupName("blue") }
        })
        .AddScoped<BehaviorRuntime<RedGroup>>()
        .AddScoped<BehaviorRuntime<BlueGroup>>();

    [Fact]
    public void Automatic_catalogs_expose_read_only_membership() {
        ((ICollection<BehaviorDescriptor>)BehaviorCatalog.Descriptors).IsReadOnly.Should().BeTrue();
        ((ICollection<BehaviorDescriptor>)BehaviorCatalog<RedGroup>.Descriptors).IsReadOnly.Should().BeTrue();
    }

    [Fact]
    public void Default_sync_pool_prewarms_one_graph_and_grows_for_nested_borrows() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime<RedGroup>(world);
        var entity = world.Create(new GroupData());
        var pool = runtime.GetPool(world.GetArchetype(entity));
        pool.AvailableCount.Should().Be(1);
        using (var first = runtime.Borrow<IRed>(entity)) {
            pool.AvailableCount.Should().Be(0);
            using var second = runtime.Borrow<IRed>(entity);
            second.GetBehavior<IRed>().Should().NotBeSameAs(first.GetBehavior<IRed>());
            runtime.ActiveLeaseCount.Should().Be(2);
        }
        pool.AvailableCount.Should().Be(2);
        runtime.ActiveLeaseCount.Should().Be(0);
    }

    [Fact]
    public void Default_and_typed_catalogs_are_distinct_and_do_not_consume_DI_enumerables() {
        using var world = World.Create();
        using var root = Build(Services(world).AddScoped<BehaviorRuntime>().AddSingleton(DisabledGroupBehavior.Descriptor));
        using var scope = root.CreateScope();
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
        using (var scope = root.CreateScope()) {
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

            using var other = root.CreateScope();
            using var next = other.ServiceProvider.GetRequiredService<BehaviorRuntime<RedGroup>>().Borrow<ICommonGroup>(e);
            next.GetBehavior<ICommonGroup>().Log.Should().NotBeSameAs(log);
            next.GetBehavior<ICommonGroup>().Value.Should().Be(23);
        }
        log.Events.Should().Equal("service");
        world.IsAlive(e).Should().BeTrue();
    }

    [Fact]
    public void Explicit_lists_replace_catalog_including_empty_and_keep_order() {
        using var world = World.Create();
        using var root = Build(new ServiceCollection().AddSingleton(world)
            .AddSingleton(new BehaviorOptions { Descriptors = [] })
            .AddSingleton(new BehaviorOptions<BlueGroup> {
                Descriptors = [RedBehavior.Descriptor, DisabledGroupBehavior.Descriptor]
            })
            .AddSingleton<BehaviorRuntime>()
            .AddSingleton<BehaviorRuntime<BlueGroup>>());
        root.GetRequiredService<BehaviorRuntime>().Descriptors.Should().BeEmpty();
        var blue = root.GetRequiredService<BehaviorRuntime<BlueGroup>>();
        blue.Descriptors.Select(x => x.Type).Should().Equal(typeof(RedBehavior), typeof(DisabledGroupBehavior));
        blue.World.Should().BeSameAs(world);
    }

    [Fact]
    public void Singleton_open_generic_uses_root_even_when_first_requested_in_scope() {
        using var world = World.Create();
        using var root = Build(new ServiceCollection().AddSingleton(world).AddSingleton<GroupLog>()
            .AddSingleton(new BehaviorOptions<RedGroup> {
                Resources = new Dictionary<Type, object> { [typeof(GroupName)] = new GroupName("red") }
            })
            .AddSingleton(typeof(BehaviorRuntime<>), typeof(BehaviorRuntime<>)));
        BehaviorRuntime<RedGroup> red;
        using (var scope = root.CreateScope()) {
            red = scope.ServiceProvider.GetRequiredService<BehaviorRuntime<RedGroup>>();
            red.Services.Should().BeSameAs(root.GetRequiredService<IServiceProvider>());
            using var lease = red.Borrow<ICommonGroup>(world.Create(new GroupData()));
            lease.GetBehavior<ICommonGroup>().Log.Should().BeSameAs(root.GetRequiredService<GroupLog>());
        }
        red.IsDisposed.Should().BeFalse();
        red.Should().BeSameAs(root.GetRequiredService<BehaviorRuntime<RedGroup>>());
        root.GetRequiredService<BehaviorRuntime<BlueGroup>>().World.Should().BeSameAs(world);
    }

    [Fact]
    public void Scoped_system_reuses_pool_across_ticks_and_isolates_world_per_match() {
        using var root = Build(new ServiceCollection()
            .AddScoped<World>(_ => World.Create())
            .AddScoped(typeof(BehaviorRuntime<>), typeof(BehaviorRuntime<>))
            .AddScoped<GroupSystem>());
        using var first = root.CreateScope();
        using var second = root.CreateScope();
        var system = first.ServiceProvider.GetRequiredService<GroupSystem>();
        var world = system.Red.World;
        system.Blue.World.Should().BeSameAs(world);
        system.Red.Services.Should().BeSameAs(first.ServiceProvider);
        var entity = world.Create(new GroupData());
        var pool = system.Red.GetPool(world.GetArchetype(entity));
        for (int i = 0; i < 2; i++) {
            var tick = first.ServiceProvider.GetRequiredService<GroupSystem>();
            tick.Should().BeSameAs(system);
            tick.Red.ForEach<IRed>(static _ => { });
            tick.Red.GetPool(world.GetArchetype(entity)).Should().BeSameAs(pool);
        }
        second.ServiceProvider.GetRequiredService<GroupSystem>().Red.World.Should().NotBeSameAs(world);
        first.Dispose();
        system.Red.IsDisposed.Should().BeTrue();
        system.Blue.IsDisposed.Should().BeTrue();
    }

    [Fact]
    public void Transient_runtimes_share_the_resolving_provider() {
        using var world = World.Create();
        using var root = Build(new ServiceCollection().AddSingleton(world).AddTransient<BehaviorRuntime>());
        using var scope = root.CreateScope();
        var sp = scope.ServiceProvider;
        var first = sp.GetRequiredService<BehaviorRuntime>();
        var second = sp.GetRequiredService<BehaviorRuntime>();
        first.Should().NotBeSameAs(second);
        first.Services.Should().BeSameAs(sp);
        second.Services.Should().BeSameAs(sp);
    }

    [Fact]
    public void Scope_validation_rejects_direct_singleton_capture_of_scoped_world_or_runtime() {
        Action worldCapture = () => Build(new ServiceCollection().AddScoped<World>(_ => World.Create())
            .AddSingleton<BehaviorRuntime<RedGroup>>());
        worldCapture.Should().Throw<AggregateException>().WithMessage("*scoped service*");
        using var world = World.Create();
        Action runtimeCapture = () => Build(Services(world).AddSingleton<GroupSystem>());
        runtimeCapture.Should().Throw<AggregateException>().WithMessage("*scoped service*");
    }

    [Fact]
    public void Scoped_field_in_singleton_is_a_local_resolution_failure_with_scope_validation() {
        using var world = World.Create();
        using var root = Build(new ServiceCollection().AddSingleton(world).AddScoped<GroupLog>()
            .AddSingleton(new BehaviorOptions<RedGroup> {
                Resources = new Dictionary<Type, object> { [typeof(GroupName)] = new GroupName("red") }
            })
            .AddSingleton<BehaviorRuntime<RedGroup>>());
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<BehaviorRuntime<RedGroup>>();
        using var lease = runtime.Borrow(world.Create(new GroupData()));
        lease.GetBehaviorStatus<ICommonGroup>().Should().Be(BehaviorAvailability.Unavailable);
        var error = lease.Report.Issues.Should().ContainSingle().Which.Error.Should().BeOfType<BehaviorInjectionException>().Subject;
        error.DependencyType.Should().Be(typeof(GroupLog));
        error.InnerException.Should().BeOfType<InvalidOperationException>();
        lease.GetBehavior<IRed>().Should().NotBeNull();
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
internal sealed partial class CommonGroupBehavior : BehaviorBase, ICommonGroup {
    [FromBehavior] private IRed? _red;
    [FromComponent] private ComponentRef<GroupData> _data;
    [FromResource] private GroupName _name;
    [FromService] private GroupLog _log;
    public int Value { get => _data.Value.Value; set => _data.Value.Value = value; }
    public bool HasRed => _red != null;
    public string Name => _name.Name;
    public GroupLog Log => _log;
}

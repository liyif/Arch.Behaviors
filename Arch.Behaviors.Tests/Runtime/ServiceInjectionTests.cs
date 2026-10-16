#region

using Arch.Behaviors.Attributes;
using Arch.Core;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class ServiceInjectionTests {
    [Fact]
    public void Scoped_service_is_shared_across_fields_and_contracts() {
        using var provider = new ServiceCollection()
            .AddScoped<IServiceStamp, ServiceStamp>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ServiceConsumerBehavior.Descriptor],
            initialPoolSize: 1, services: scope.ServiceProvider);
        var entity = world.Create(new ServiceComponent { Value = 11 });
        using var lease = runtime.Borrow(entity);
        var behavior = lease.GetBehavior<IServiceConsumer>();

        behavior.Required.Should().BeSameAs(scope.ServiceProvider.GetRequiredService<IServiceStamp>());
        behavior.Optional.Should().BeSameAs(behavior.Required);
        lease.GetBehavior<IServiceConsumerAlias>().Should().BeSameAs(behavior);
        behavior.Value.Should().Be(11);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Required_service_missing_makes_its_consumer_unavailable(bool supplyProvider) {
        using var provider = new ServiceCollection().BuildServiceProvider();
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ServiceConsumerBehavior.Descriptor],
            initialPoolSize: 1, services: supplyProvider ? provider : null);
        var entity = world.Create(new ServiceComponent());

        using var lease = runtime.Borrow(entity);
        lease.GetBehaviorStatus<IServiceConsumer>().Should().Be(BehaviorAvailability.Unavailable);
        lease.Report.Issues.Should().Contain(x => x.DependencyType == typeof(IServiceStamp) && x.Kind == BehaviorIssueKind.ExternalDependency);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Optional_service_missing_is_null(bool supplyProvider) {
        using var provider = new ServiceCollection().BuildServiceProvider();
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [OptionalServiceBehavior.Descriptor],
            initialPoolSize: 1, services: supplyProvider ? provider : null);
        var entity = world.Create(new ServiceComponent());
        using var lease = runtime.Borrow(entity);

        lease.GetBehavior<IOptionalServiceConsumer>().Service.Should().BeNull();
    }

    [Fact]
    public void Optional_service_factory_failure_is_not_treated_as_absence() {
        var failure = new InvalidOperationException("factory failure");
        using var provider = new ServiceCollection()
            .AddTransient<IServiceStamp>(_ => throw failure).BuildServiceProvider();
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [OptionalServiceBehavior.Descriptor],
            services: provider);
        var entity = world.Create(new ServiceComponent());

        using var lease = runtime.Borrow(entity);
        lease.GetBehavior<IOptionalServiceConsumer>().Service.Should().BeNull();
        lease.Report.Issues.Should().OnlyContain(x => x.Kind == BehaviorIssueKind.ExternalDependency && x.Error!.InnerException == failure);
    }

    [Fact]
    public void Transient_services_are_resolved_once_per_graph_not_per_entity_or_borrow() {
        var constructions = 0;
        using var provider = new ServiceCollection()
            .AddTransient<IServiceStamp>(_ => { constructions++; return new ServiceStamp(); })
            .BuildServiceProvider();
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ServiceConsumerBehavior.Descriptor],
            initialPoolSize: 1, services: provider);
        var firstEntity = world.Create(new ServiceComponent { Value = 11 });
        var secondEntity = world.Create(new ServiceComponent { Value = 22 });
        IServiceStamp firstService;
        using (var lease = runtime.Borrow(firstEntity)) {
            firstService = lease.GetBehavior<IServiceConsumer>().Required;
            constructions.Should().Be(2, "two fields resolve separate transients when one graph is prewarmed");
            lease.MoveTo(secondEntity);
            lease.GetBehavior<IServiceConsumer>().Value.Should().Be(22);
            lease.GetBehavior<IServiceConsumer>().Required.Should().BeSameAs(firstService);
        }
        using var reused = runtime.Borrow(firstEntity);
        reused.GetBehavior<IServiceConsumer>().Required.Should().BeSameAs(firstService);
        constructions.Should().Be(2);
        using var concurrent = runtime.Borrow(secondEntity);
        concurrent.GetBehavior<IServiceConsumer>().Required.Should().NotBeSameAs(firstService);
        constructions.Should().Be(4);
    }

    [Fact]
    public void Returning_graphs_does_not_dispose_caller_owned_services() {
        using var provider = new ServiceCollection().AddScoped<IServiceStamp, ServiceStamp>().BuildServiceProvider();
        var scope = provider.CreateScope();
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ServiceConsumerBehavior.Descriptor],
            initialPoolSize: 1, services: scope.ServiceProvider);
        var entity = world.Create(new ServiceComponent());
        var stamp = (ServiceStamp)scope.ServiceProvider.GetRequiredService<IServiceStamp>();
        using (var lease = runtime.Borrow(entity)) lease.GetBehavior<IServiceConsumer>().Required.Should().BeSameAs(stamp);
        stamp.Disposals.Should().Be(0);
        using (var lease = runtime.Borrow(entity)) stamp.Disposals.Should().Be(0);

        runtime.Dispose();
        stamp.Disposals.Should().Be(0);
        scope.Dispose();

        stamp.Disposals.Should().Be(1);
        // The runtime and its retained graphs must not be used after their service scope ends.
    }

    [Fact]
    public void Root_provider_scope_validation_is_preserved() {
        using var provider = new ServiceCollection().AddScoped<IServiceStamp, ServiceStamp>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ServiceConsumerBehavior.Descriptor], services: provider);
        var entity = world.Create(new ServiceComponent());

        using var lease = runtime.Borrow(entity);
        lease.GetBehaviorStatus<IServiceConsumer>().Should().Be(BehaviorAvailability.Unavailable);
        lease.Report.Issues.Should().Contain(x => x.Error != null && x.Error.Message.Contains("root provider"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Service_collection_uses_provider_registrations(bool registerServices) {
        var registrations = new ServiceCollection();
        if (registerServices) {
            registrations.AddSingleton<IServiceStamp>(new ServiceStamp());
            registrations.AddSingleton<IServiceStamp>(new ServiceStamp());
        }
        using var provider = registrations.BuildServiceProvider();
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ServiceCollectionBehavior.Descriptor], services: provider);
        var entity = world.Create(new ServiceComponent());
        using var lease = runtime.Borrow(entity);

        lease.GetBehavior<IServiceCollectionConsumer>().Services.Should()
            .Equal(provider.GetServices<IServiceStamp>()).And.HaveCount(registerServices ? 2 : 0);
    }

    [Fact]
    public void Value_service_is_required_and_nullable_value_service_can_be_absent() {
        using var provider = new ServiceCollection().AddSingleton(typeof(int), 42).BuildServiceProvider();
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ValueServiceBehavior.Descriptor], services: provider);
        var entity = world.Create(new ServiceComponent());
        using var lease = runtime.Borrow(entity);

        lease.GetBehavior<IValueServiceConsumer>().Required.Should().Be(42);
        lease.GetBehavior<IValueServiceConsumer>().Optional.Should().BeNull();
    }

    [Fact]
    public void Resource_dictionary_and_service_provider_are_independent() {
        using var provider = new ServiceCollection().AddSingleton<IServiceStamp, ServiceStamp>().BuildServiceProvider();
        using var world = World.Create();
        var legacy = new ServiceStamp();
        var runtime = new BehaviorRuntime(world,
            resources: new Dictionary<Type, object> { [typeof(IServiceStamp)] = legacy },
            descriptors: [ResourceAndServiceBehavior.Descriptor], services: provider);
        var entity = world.Create(new ServiceComponent());
        using var lease = runtime.Borrow(entity);
        var behavior = lease.GetBehavior<IResourceAndServiceConsumer>();

        behavior.Resource.Should().BeSameAs(legacy);
        behavior.Service.Should().BeSameAs(provider.GetRequiredService<IServiceStamp>()).And.NotBeSameAs(legacy);
    }
}

public struct ServiceComponent { public int Value; }
public interface IServiceStamp;
public sealed class ServiceStamp : IServiceStamp, IDisposable {
    public int Disposals { get; private set; }
    public void Dispose() => Disposals++;
}
public interface IServiceConsumer : IBehavior { IServiceStamp Required { get; } IServiceStamp? Optional { get; } int Value { get; } }
public interface IServiceConsumerAlias : IBehavior;
public interface IOptionalServiceConsumer : IBehavior { IServiceStamp? Service { get; } }
public interface IServiceCollectionConsumer : IBehavior { IEnumerable<IServiceStamp> Services { get; } }
public interface IResourceAndServiceConsumer : IBehavior { IServiceStamp Resource { get; } IServiceStamp Service { get; } }

[Behavior]
public sealed partial class ServiceConsumerBehavior : BehaviorBase, IServiceConsumer, IServiceConsumerAlias {
    [FromComponent] private ComponentRef<ServiceComponent> _component;
    [FromService] private IServiceStamp _required;
    [FromService] private IServiceStamp? _optional;
    public IServiceStamp Required => _required;
    public IServiceStamp? Optional => _optional;
    public int Value => _component.Value.Value;
}

[Behavior]
[RequiresComponent(typeof(ServiceComponent))]
public sealed partial class OptionalServiceBehavior : BehaviorBase, IOptionalServiceConsumer {
    [FromService] private IServiceStamp? _service;
    public IServiceStamp? Service => _service;
}

[Behavior]
[RequiresComponent(typeof(ServiceComponent))]
public sealed partial class ServiceCollectionBehavior : BehaviorBase, IServiceCollectionConsumer {
    [FromService] private IEnumerable<IServiceStamp> _services;
    public IEnumerable<IServiceStamp> Services => _services;
}

[Behavior]
[RequiresComponent(typeof(ServiceComponent))]
public sealed partial class ResourceAndServiceBehavior : BehaviorBase, IResourceAndServiceConsumer {
    [FromResource] private IServiceStamp _resource;
    [FromService] private IServiceStamp _service;
    public IServiceStamp Resource => _resource;
    public IServiceStamp Service => _service;
}


public interface IValueServiceConsumer : IBehavior { int Required { get; } int? Optional { get; } }

[Behavior]
[RequiresComponent(typeof(ServiceComponent))]
public sealed partial class ValueServiceBehavior : BehaviorBase, IValueServiceConsumer {
    [FromService] private int _required;
    [FromService] private int? _optional;
    public int Required => _required;
    public int? Optional => _optional;
}

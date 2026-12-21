#region

using Arch.Behaviors.Attributes;
using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class StrictResourceTests {
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Required_missing_or_null_resources_fail_static_validation_before_any_factory(bool nullValue) {
        using var world = World.Create();
        var calls = 0;
        var descriptor = RequiredResourceBehavior.Descriptor;
        var resources = new Dictionary<Type, object> { [typeof(int)] = 3 };
        if (nullValue) resources[typeof(ResourceToken)] = null!;
        using var runtime = new BehaviorRuntime(world, resources: resources, descriptors: [descriptor with { Factory = b => { calls++; return descriptor.Factory(b); } }]);
        var e = world.Create();
        var archetype = world.GetEntityData(e).Archetype;
        runtime.Explain(archetype).CanInstantiate.Should().BeTrue(); // pure behavior plan
        var report = runtime.Prepare(archetype, 0);
        report.HasObservations.Should().BeFalse();
        var error = report.Plan.StaticIssues.Should().ContainSingle().Which.Error.Should().BeOfType<BehaviorInjectionException>().Subject;
        error.ImplementationType.Should().Be(typeof(RequiredResourceBehavior));
        error.DeclaringType.Should().Be(typeof(RequiredResourceBehavior));
        error.FieldName.Should().Be("_token");
        error.DependencyType.Should().Be(typeof(ResourceToken));
        error.InjectionSource.Should().Be(DependencySource.Resource);
        error.Stage.Should().Be("ResourceValidation");
        calls.Should().Be(0);
    }

    [Fact]
    public void Mapping_is_a_readonly_snapshot_but_the_borrowed_object_can_change() {
        using var world = World.Create();
        var first = new ResourceToken { Value = 1 };
        var second = new ResourceToken { Value = 9 };
        var resources = new Dictionary<Type, object> { [typeof(ResourceToken)] = first, [typeof(int)] = 1 };
        using var runtime = new BehaviorRuntime(world, resources: resources, descriptors: [RequiredResourceBehavior.Descriptor], initialPoolSize: 1);
        resources[typeof(ResourceToken)] = second;
        resources[typeof(int)] = 9;
        using var newer = new BehaviorRuntime(world, resources: resources, descriptors: [RequiredResourceBehavior.Descriptor], initialPoolSize: 1);
        var e = world.Create();
        using (var lease = runtime.Borrow(e)) {
            var behavior = lease.GetBehavior<IResourceProbe>();
            behavior.Token.Should().BeSameAs(first);
            behavior.Number.Should().Be(1);
            first.Value = 2;
            behavior.Token.Value.Should().Be(2);
        }
        using (var lease = newer.Borrow(e)) lease.GetBehavior<IResourceProbe>().Token.Should().BeSameAs(second);
        Action mutate = () => ((IDictionary<Type, object>)runtime.Resources).Clear();
        mutate.Should().Throw<NotSupportedException>();
        runtime.Dispose(); newer.Dispose();
        first.Disposals.Should().Be(0);
        second.Disposals.Should().Be(0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Optional_resources_allow_absence_or_null_and_nullable_values_use_exact_CLR_type(bool supplyNull) {
        using var world = World.Create();
        var resources = new Dictionary<Type, object> { [typeof(int)] = 7 }; // not Nullable<int>
        if (supplyNull) resources[typeof(ResourceToken)] = null!;
        using var runtime = new BehaviorRuntime(world, resources: resources, descriptors: [OptionalResourceBehavior.Descriptor]);
        var e = world.Create();
        using var lease = runtime.Borrow(e);
        var b = lease.GetBehavior<IOptionalResourceProbe>();
        b.Token.Should().BeNull();
        b.Number.Should().BeNull();
    }

    [Fact]
    public void Optional_nullable_value_resource_accepts_a_boxed_underlying_value_at_the_exact_nullable_key() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, resources: new Dictionary<Type, object> { [typeof(int?)] = 7 }, descriptors: [OptionalResourceBehavior.Descriptor]);
        var e = world.Create();
        using var lease = runtime.Borrow(e);
        lease.GetBehavior<IOptionalResourceProbe>().Number.Should().Be(7);
    }

    [Fact]
    public void Wrong_resource_mapping_is_rejected_even_when_no_behavior_requests_it() {
        using var world = World.Create();
        Action configure = () => new BehaviorRuntime(world, resources: new Dictionary<Type, object> { [typeof(ResourceToken)] = new object() }, descriptors: []);
        configure.Should().Throw<ArgumentException>().WithMessage("*ResourceToken*incompatible*");
    }

    [Fact]
    public void Wrong_optional_service_type_is_a_contextual_failure_and_keeps_the_original_error() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [OptionalServiceBehavior.Descriptor], services: new WrongTypeProvider());
        var e = world.Create(new ServiceComponent());
        using var lease = runtime.Borrow(e);
        lease.GetBehavior<IOptionalServiceConsumer>().Service.Should().BeNull();
        var error = lease.Report.Issues.Should().ContainSingle().Which.Error.Should().BeOfType<BehaviorInjectionException>().Subject;
        error.FieldName.Should().Be("_service");
        error.InjectionSource.Should().Be(DependencySource.Service);
        error.DependencyType.Should().Be(typeof(IServiceStamp));
        error.InnerException.Should().BeOfType<InvalidCastException>();
    }

    private sealed class WrongTypeProvider : IServiceProvider { public object? GetService(Type t) => new object(); }
}

internal sealed class ResourceToken : IDisposable {
    public int Value;
    public int Disposals;
    public void Dispose() => Disposals++;
}
internal interface IResourceProbe : IBehavior { ResourceToken Token { get; } int Number { get; } }
internal interface IOptionalResourceProbe : IBehavior { ResourceToken? Token { get; } int? Number { get; } }
[Behavior(AutoRegister = false)]
internal sealed partial class RequiredResourceBehavior : BehaviorBase, IResourceProbe {
    [FromResource] private ResourceToken _token;
    [FromResource] private int _number;
    public ResourceToken Token => _token;
    public int Number => _number;
}
[Behavior(AutoRegister = false)]
internal sealed partial class OptionalResourceBehavior : BehaviorBase, IOptionalResourceProbe {
    [FromResource] private ResourceToken? _token;
    [FromResource] private int? _number;
    public ResourceToken? Token => _token;
    public int? Number => _number;
}

#region

using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class BehaviorConfigurationTests {
    [Fact]
    public void Runtime_freezes_original_descriptor_priority() {
        using var world = World.Create();
        var low = LowPriorityBehavior.Descriptor;
        var high = HighPriorityBehavior.Descriptor;
        var runtime = new BehaviorRuntime(world, descriptors: [low, high], initialPoolSize: 0);

        high.Priority = -1;

        using var lease = runtime.Borrow(world.Create(new ComponentA()));
        lease.GetBehavior<IPrioritizedBehavior>().Should().BeOfType<HighPriorityBehavior>();
    }

    [Fact]
    public void Runtime_freezes_nested_component_and_contract_records() {
        using var world = World.Create();
        var descriptor = ComponentValueBehavior.Descriptor;
        var runtime = new BehaviorRuntime(world, descriptors: [descriptor], initialPoolSize: 0);

        descriptor.ComponentDependencies[0].ComponentType.Id = Component<ComponentB>.ComponentType.Id;
        descriptor.Contracts[0].Id = BehaviorContract<IUnprovidedBehavior>.Id;

        using var lease = runtime.Borrow(world.Create(new ComponentA { V = 42 }));
        lease.GetBehavior<IComponentValue>().V.Should().Be(42);
    }

    [Fact]
    public void Mutating_public_descriptor_export_does_not_change_execution() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world,
            descriptors: [LowPriorityBehavior.Descriptor, HighPriorityBehavior.Descriptor], initialPoolSize: 0);

        runtime.Descriptors.Single(x => x.Type == typeof(HighPriorityBehavior)).Priority = -1;

        using var lease = runtime.Borrow(world.Create(new ComponentA()));
        lease.GetBehavior<IPrioritizedBehavior>().Should().BeOfType<HighPriorityBehavior>();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Runtime_rejects_a_single_mismatched_registered_identity(bool component) {
        using var world = World.Create();
        var descriptor = ComponentValueBehavior.Descriptor;
        if (component)
            descriptor.ComponentDependencies[0].ComponentType.Id = Component<ComponentB>.ComponentType.Id;
        else
            descriptor.Contracts[0].Id = BehaviorContract<IUnprovidedBehavior>.Id;

        Action construct = () => _ = new BehaviorRuntime(world, descriptors: [descriptor]);

        construct.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Runtime_rejects_mismatched_generator_metadata_schema() {
        using var world = World.Create();
        var descriptor = ComponentValueBehavior.Descriptor;
        descriptor.SchemaVersion = 0;

        Action construct = () => _ = new BehaviorRuntime(world, descriptors: [descriptor]);

        construct.Should().Throw<ArgumentException>().WithMessage("*schema*");
    }

    [Fact]
    public void Runtime_rejects_a_contract_id_shared_by_different_types() {
        using var world = World.Create();
        var first = ComponentValueBehavior.Descriptor;
        var other = HighPriorityBehavior.Descriptor;
        other.Contracts[0].Id = first.Contracts[0].Id;

        Action construct = () => _ = new BehaviorRuntime(world, descriptors: [first, other]);

        construct.Should().Throw<ArgumentException>().WithMessage("*identifies both*");
    }

    [Fact]
    public void Runtime_rejects_duplicate_concrete_implementations() {
        using var world = World.Create();
        var descriptor = ComponentValueBehavior.Descriptor;

        Action construct = () => _ = new BehaviorRuntime(world, descriptors: [descriptor, descriptor with { }]);

        construct.Should().Throw<ArgumentException>().WithMessage("*ComponentValueBehavior*");
    }
}

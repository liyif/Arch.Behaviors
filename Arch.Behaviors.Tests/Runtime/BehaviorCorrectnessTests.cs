#region

using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class BehaviorResolutionRegressionTests {
    [Fact]
    public void Tied_candidates_are_not_unique_in_pool_or_lease() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            FirstAmbiguousBehavior.Descriptor,
            SecondAmbiguousBehavior.Descriptor
        ]);
        var entity = world.Create(new ComponentA { V = 1 });
        var pool = runtime.GetPool(world.GetArchetype(entity));
        using var lease = runtime.Borrow(entity);
        var contractId = BehaviorContract<IAmbiguousBehavior>.Id;

        lease.HasUniqueBehavior(contractId).Should().BeFalse();
        pool.HasUniqueCandidate(contractId).Should().BeFalse();
        lease.GetBehaviors<IAmbiguousBehavior>().Should().HaveCount(2);
    }

    [Fact]
    public void ForEach_reports_tied_candidates_without_callbacks() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            FirstAmbiguousBehavior.Descriptor,
            SecondAmbiguousBehavior.Descriptor
        ]);
        world.Create(new ComponentA { V = 1 });
        var visits = 0;

        var report = runtime.ForEach<IAmbiguousBehavior>(_ => visits++);
        report.SkippedArchetypes.Should().ContainSingle().Which.Reason.Should().Be(BehaviorBorrowFailure.Ambiguous);

        visits.Should().Be(0);
    }

    [Fact]
    public void ForEach_visits_each_entity_when_priority_selects_a_unique_winner() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            LowPriorityBehavior.Descriptor,
            HighPriorityBehavior.Descriptor
        ]);
        world.Create(new ComponentA { V = 1 });
        world.Create(new ComponentA { V = 2 });
        var visits = new List<IPrioritizedBehavior>();

        runtime.ForEach<IPrioritizedBehavior>(visits.Add);

        visits.Should().HaveCount(2).And.AllBeOfType<HighPriorityBehavior>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void Checked_queries_treat_invalid_contract_ids_as_absent(int contractId) {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        var entity = world.Create(new ComponentA { V = 5 });
        var pool = runtime.GetPool(world.GetArchetype(entity));
        using var lease = runtime.Borrow(entity);
        var graph = lease.GetBehavior<IComponentValue>().Binding.Graph;

        pool.HasUniqueCandidate(contractId).Should().BeFalse();
        lease.HasUniqueBehavior(contractId).Should().BeFalse();
        lease.GetBehaviors(contractId).Should().BeEmpty();
        graph.TryGetBehavior(contractId).Should().BeNull();
        graph.GetBehaviors(contractId).Should().BeEmpty();
        lease.GetBehavior<IComponentValue>().V.Should().Be(5);
    }

}

public class BehaviorLeaseLifetimeTests {
    [Fact]
    public void Returning_a_borrow_allows_reuse_without_aliasing_simultaneous_borrows() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world,
            descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 1);
        var first = world.Create(new ComponentA { V = 11 });
        var second = world.Create(new ComponentA { V = 22 });
        IComponentValue returned;
        using (var lease = runtime.Borrow(first)) {
            returned = lease.GetBehavior<IComponentValue>();
        }
        runtime.ActiveLeaseCount.Should().Be(0);
        using (var active = runtime.Borrow(first)) {
            active.GetBehavior<IComponentValue>().Should().BeSameAs(returned);
            using var concurrent = runtime.Borrow(second);
            runtime.ActiveLeaseCount.Should().Be(2);
            active.GetBehavior<IComponentValue>().V.Should().Be(11);
            concurrent.GetBehavior<IComponentValue>().V.Should().Be(22);
        }
        runtime.ActiveLeaseCount.Should().Be(0);
    }

    [Fact]
    public void Default_lease_disposal_is_harmless() {
        BehaviorLease lease = default;
        lease.Dispose();
    }
}


public class BehaviorEntityBorrowTests {
    [Fact]
    public void MoveTo_rebinds_the_same_behavior_across_chunks() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        var first = world.Create(new ComponentA { V = 11 });
        var archetype = world.GetArchetype(first);
        while (archetype.ChunkCount == 1) world.Create(new ComponentA());
        var last = world.Create(new ComponentA { V = 22 });

        using var lease = runtime.Borrow(first);
        var value = lease.GetBehavior<IComponentValue>();
        value.V.Should().Be(11);
        lease.MoveTo(last);
        value.V.Should().Be(22);
        lease.MoveTo(first);
        value.V.Should().Be(11);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Failed_component_binding_returns_the_borrowed_graph(bool typed) {
        using var world = World.Create();
        var entity = world.Create(new ComponentA());
        using var runtime = new BehaviorRuntime(world, descriptors: [RegistrationProbeBehavior.Descriptor with {
            Type = typeof(FailingBinding),
            Factory = binding => new FailingBinding(binding)
        }]);
        var pool = runtime.GetPool(world.GetArchetype(entity));

        Action borrow = () => {
            using var lease = typed ? runtime.Borrow<IRegistrationProbe>(entity) : runtime.Borrow(entity);
        };

        borrow.Should().Throw<InvalidOperationException>().WithMessage("Binding failed");
        runtime.ActiveLeaseCount.Should().Be(0);
        pool.AvailableCount.Should().Be(1);
    }

    private sealed class FailingBinding(BehaviorBindingContext binding) : BehaviorBase(binding), IRegistrationProbe {
        protected override void BindComponents(ref Chunk chunk) => throw new InvalidOperationException("Binding failed");
        protected override void ConnectBehaviors(BehaviorGraph behaviorGraph) { }
    }
}

[CollectionDefinition(nameof(BehaviorCatalogMutationCollection), DisableParallelization = true)]
public sealed class BehaviorCatalogMutationCollection { }

[Collection(nameof(BehaviorCatalogMutationCollection))]
public class BehaviorRegistrationSnapshotTests {
    [Fact]
    public void Existing_runtime_uses_one_registration_snapshot_for_all_archetypes() {
        using var world = World.Create();
        BehaviorCatalog.Descriptors.Should().NotContain(x => x.Type == typeof(LateRegistrationProbeBehavior));
        var runtime = new BehaviorRuntime(world, options: new() { InitialPoolSize = 1 });
        var firstEntity = world.Create(new RegistrationComponent());
        int initialCount;
        using (var first = runtime.Borrow(firstEntity)) {
            initialCount = first.GetBehaviors<IRegistrationProbe>().Count;
        }
        initialCount.Should().BeGreaterThan(0);
        var lateDescriptor = LateRegistrationProbeBehavior.Descriptor;

        BehaviorCatalog.Register(lateDescriptor);

        var otherArchetype = world.Create(new RegistrationComponent(), new OtherRegistrationComponent());
        using var later = runtime.Borrow(otherArchetype);
        later.GetBehaviors<IRegistrationProbe>().Count.Should().Be(initialCount);
        runtime.Descriptors.Any(descriptor => descriptor.Type == typeof(LateRegistrationProbeBehavior)).Should().BeFalse();

        var newRuntime = new BehaviorRuntime(world, options: new() { InitialPoolSize = 1 });
        using var newLease = newRuntime.Borrow(otherArchetype);
        newLease.GetBehaviors<IRegistrationProbe>().Count.Should().Be(initialCount + 1);
    }
}

public class BehaviorContractInheritanceTests {
    [Fact]
    public void Parent_contract_is_resolved_and_injected_from_a_child_implementation() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            ChildValueBehavior.Descriptor,
            ParentValueReaderBehavior.Descriptor
        ]);
        var entity = world.Create(new ComponentA { V = 42 });
        using var lease = runtime.Borrow(entity);

        lease.HasUniqueBehavior(BehaviorContract<IParentValueReader>.Id).Should().BeTrue();
        lease.GetBehavior<IParentValueReader>().Read().Should().Be(42);
        lease.GetBehavior<IParentValue>().Should().BeSameAs(lease.GetBehavior<IChildValue>());
        lease.GetBehaviors<IParentValue>().Count.Should().Be(1);
    }

    [Fact]
    public void Diamond_inheritance_registers_each_contract_once_and_excludes_the_marker() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [DiamondValueBehavior.Descriptor]);
        var entity = world.Create(new ComponentA { V = 42 });
        using var lease = runtime.Borrow(entity);
        var implementation = lease.GetBehavior<IDiamondValue>();

        lease.GetBehavior<IParentValue>().Should().BeSameAs(implementation);
        lease.GetBehavior<ILeftValue>().Should().BeSameAs(implementation);
        lease.GetBehavior<IRightValue>().Should().BeSameAs(implementation);
        lease.GetBehaviors<IParentValue>().Count.Should().Be(1);
        lease.GetBehaviors<IBehavior>().Should().BeEmpty();
        var values = new List<int>();
        runtime.ForEach<IParentValue>(parent => values.Add(parent.V));
        values.Should().Equal(42);
    }

}

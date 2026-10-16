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
        var pool = runtime.GetPool(world.GetEntityData(entity).Archetype);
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
        var pool = runtime.GetPool(world.GetEntityData(entity).Archetype);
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

public class BehaviorLeaseSafetyTests {
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Disposing_a_copy_cannot_return_a_graph_twice(bool disposeAfterNextRent) {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world,
            descriptors: [ComponentValueBehavior.Descriptor],
            initialPoolSize: 1);
        var firstEntity = world.Create(new ComponentA { V = 11 });
        var secondEntity = world.Create(new ComponentA { V = 22 });
        var original = runtime.Borrow(firstEntity);
        var copy = original;
        original.Dispose();
        if (!disposeAfterNextRent) copy.Dispose();

        using var active = runtime.Borrow(firstEntity);
        if (disposeAfterNextRent) copy.Dispose();
        using var concurrent = runtime.Borrow(secondEntity);

        active.GetBehavior<IComponentValue>().V.Should().Be(11);
        concurrent.GetBehavior<IComponentValue>().V.Should().Be(22);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Returned_copies_cannot_access_or_move_a_graph(bool rentAgain) {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world,
            descriptors: [ComponentValueBehavior.Descriptor],
            initialPoolSize: 1);
        var firstEntity = world.Create(new ComponentA { V = 11 });
        var secondEntity = world.Create(new ComponentA { V = 22 });
        var original = runtime.Borrow(firstEntity);
        var copy = original;
        original.Dispose();

        if (rentAgain) {
            using var active = runtime.Borrow(firstEntity);
            AssertInactive(copy, secondEntity);
            active.GetBehavior<IComponentValue>().V.Should().Be(11);
        }
        else {
            AssertInactive(copy, secondEntity);
        }
    }

    [Fact]
    public void Default_lease_can_be_disposed_and_rejects_access() {
        using var world = World.Create();
        var entity = world.Create(new ComponentA { V = 1 });
        BehaviorLease lease = default;

        lease.Dispose();
        lease.Dispose();

        AssertInactive(lease, entity);
    }

    private static void AssertInactive(BehaviorLease lease, Entity entity) {
        var contractId = BehaviorContract<IComponentValue>.Id;
        for (var operation = 0; operation < 8; operation++) {
            Exception? error = null;
            try {
                switch (operation) {
                    case 0: lease.HasUniqueBehavior(contractId); break;
                    case 1: lease.GetBehavior(contractId); break;
                    case 2: lease.GetBehavior<IComponentValue>(); break;
                    case 3: lease.GetBehaviors(contractId); break;
                    case 4: lease.GetBehaviors<IComponentValue>(); break;
                    case 5: lease.BindChunk(0); break;
                    case 6: lease.MoveToIndex(0); break;
                    case 7: lease.MoveTo(entity); break;
                }
            }
            catch (Exception caught) {
                error = caught;
            }
            error.Should().BeOfType<ObjectDisposedException>($"operation {operation} requires an active lease");
        }
    }

}


public class BehaviorBindingSafetyTests {
    [Fact]
    public void MoveTo_rejects_another_archetype_without_changing_the_current_binding() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        var firstEntity = world.Create(new ComponentA { V = 11 });
        var otherArchetype = world.Create(new ComponentA { V = 22 }, new ComponentB { V = 1 });
        using var lease = runtime.Borrow(firstEntity);
        Exception? error = null;

        try {
            lease.MoveTo(otherArchetype);
        }
        catch (Exception caught) {
            error = caught;
        }

        error.Should().BeOfType<ArgumentException>();
        lease.GetBehavior<IComponentValue>().V.Should().Be(11);
        using var other = runtime.Borrow(otherArchetype);
        other.GetBehavior<IComponentValue>().V.Should().Be(22);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Borrow_and_MoveTo_reject_entities_from_another_world(bool moveExistingLease) {
        using var world = World.Create();
        using var otherWorld = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        var ownEntity = world.Create(new ComponentA { V = 11 });
        var foreignEntity = otherWorld.Create(new ComponentA { V = 22 });
        using var lease = runtime.Borrow(ownEntity);
        Exception? error = null;

        try {
            if (moveExistingLease) {
                lease.MoveTo(foreignEntity);
            }
            else {
                using var unexpected = runtime.Borrow(foreignEntity);
            }
        }
        catch (Exception caught) {
            error = caught;
        }

        error.Should().BeOfType<ArgumentException>();
        lease.GetBehavior<IComponentValue>().V.Should().Be(11);
    }


    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Borrow_and_MoveTo_reject_stale_entity_handles_after_id_reuse(bool moveExistingLease) {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        var ownEntity = world.Create(new ComponentA { V = 11 });
        var staleEntity = world.Create(new ComponentA { V = 22 });
        world.Destroy(staleEntity);
        var replacement = world.Create(new ComponentA { V = 33 });
        replacement.Id.Should().Be(staleEntity.Id);
        world.IsAlive(staleEntity).Should().BeFalse();
        using var lease = runtime.Borrow(ownEntity);
        Exception? error = null;

        try {
            if (moveExistingLease) {
                lease.MoveTo(staleEntity);
            }
            else {
                using var unexpected = runtime.Borrow(staleEntity);
            }
        }
        catch (Exception caught) {
            error = caught;
        }

        error.Should().BeOfType<ArgumentException>();
        lease.GetBehavior<IComponentValue>().V.Should().Be(11);
        using var replacementLease = runtime.Borrow(replacement);
        replacementLease.GetBehavior<IComponentValue>().V.Should().Be(33);
    }


    [Fact]
    public void Failed_Borrow_returns_its_graph_when_a_callback_changes_the_entity_archetype() {
        using var world = World.Create();
        var firstEntity = world.Create(new ComponentA { V = 11 });
        var sentinel = world.Create(new ComponentA { V = 99 });
        var runtime = new BehaviorRuntime(world,
            descriptors: [ComponentValueBehavior.Descriptor],
            initialPoolSize: 0);
        var exhaustions = 0;
        runtime.PoolExhausted += _ => {
            if (++exhaustions == 1) world.Add(firstEntity, new ComponentB { V = 1 });
        };
        Exception? error = null;

        try {
            using var unexpected = runtime.Borrow(firstEntity);
        }
        catch (Exception caught) {
            error = caught;
        }

        error.Should().BeOfType<ArgumentException>();
        using var active = runtime.Borrow(sentinel);
        active.GetBehavior<IComponentValue>().V.Should().Be(99);
        exhaustions.Should().Be(1, "the rejected borrow must return its graph to the original pool");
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
        var runtime = new BehaviorRuntime(world, initialPoolSize: 1);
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

        var newRuntime = new BehaviorRuntime(world, initialPoolSize: 1);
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

#region

using Arch.Behaviors.Attributes;
using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class StrictResolutionTests {
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Implicit_requirements_dominate_unconstrained_priority_in_either_order(bool reverse) {
        using var world = World.Create();
        var general = UnconstrainedBehavior.Descriptor with { Priority = 100 };
        var specific = ComponentSpecificBehavior.Descriptor with {
            RequiredComponents = [],
            ComponentDependencies = [new ComponentDependency { FieldName = "implicit", ComponentType = RegisteredType.FromComponent<ComponentC>() }]
        };
        // Metadata conditions are the source of applicability/ranking, independent of annotation spelling.
        var runtime = new BehaviorRuntime(world, descriptors: reverse ? [specific, general] : [general, specific]);
        var e = world.Create(new ComponentC());
        using var lease = runtime.Borrow(e);
        lease.GetBehavior<ITestBehaviorC>().Should().BeOfType<ComponentSpecificBehavior>();
    }

    [Fact]
    public void Incomparable_conditions_do_not_rank_by_count_and_duplicates_do_not_help() {
        using var world = World.Create();
        var a = ComponentSpecificBehavior.Descriptor with {
            RequiredComponents = [RegisteredType.FromComponent<ComponentC>(), RegisteredType.FromComponent<ComponentC>()] };
        var b = UnconstrainedBehavior.Descriptor with {
            RequiredComponents = [RegisteredType.FromComponent<ComponentA>(), RegisteredType.FromComponent<ComponentB>()] };
        var e = world.Create(new ComponentA(), new ComponentB(), new ComponentC());
        var runtime = new BehaviorRuntime(world, descriptors: [a,b], initialPoolSize: 0);
        var report = runtime.Explain(world.GetEntityData(e).Archetype);
        report.Contracts.Single(x => x.ContractType == typeof(ITestBehaviorC)).Status.Should().Be(BehaviorResolutionStatus.Ambiguous);
        report.CanInstantiate.Should().BeTrue();
        using var lease = runtime.Borrow(e);
        lease.GetBehaviors<ITestBehaviorC>().Should().HaveCount(2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ambiguous_dependencies_block_One_locally_and_degrade_Optional(bool optional) {
        using var world = World.Create();
        var provider = new CountingProvider();
        var runtime = new BehaviorRuntime(world, descriptors: [FirstAmbiguousBehavior.Descriptor,
            SecondAmbiguousBehavior.Descriptor, optional ? StrictOptionalBehavior.Descriptor : StrictOneBehavior.Descriptor], services: provider);
        var e = world.Create(new ComponentA());
        var report = runtime.Explain(world.GetEntityData(e).Archetype);
        report.CanInstantiate.Should().BeTrue();
        var problem = report.Problems.Should().ContainSingle().Which;
        problem.ContractType.Should().Be(typeof(IAmbiguousBehavior));
        problem.FieldName.Should().Be("_dependency");
        problem.Candidates.Should().HaveCount(2);
        runtime.Prepare(world.GetEntityData(e).Archetype, 1);
        using var lease = runtime.Borrow(e);
        lease.GetBehaviorStatus<IStrictConsumer>().Should().Be(optional ? BehaviorAvailability.Ready : BehaviorAvailability.Unavailable);
        if (optional) lease.Report.Issues.Should().Contain(x => x.Kind == BehaviorIssueKind.OptionalDependency && x.FieldName == "_dependency");
        else report.StaticIssues.Should().ContainSingle().Which.Kind.Should().Be(BehaviorIssueKind.AmbiguousDependency);
        provider.Calls.Should().Be(optional ? 1 : 0);
    }

    [Fact]
    public void Safe_queries_distinguish_none_unique_and_ambiguous() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [FirstAmbiguousBehavior.Descriptor,
            SecondAmbiguousBehavior.Descriptor, ComponentValueBehavior.Descriptor]);
        var e = world.Create(new ComponentA { V = 8 });
        using var lease = runtime.Borrow(e);
        lease.TryGetBehavior<IUnprovidedBehavior>(out var absent).Should().BeFalse();
        absent.Should().BeNull();
        lease.TryGetBehavior<IComponentValue>(out var unique).Should().BeTrue();
        unique!.V.Should().Be(8);
        lease.HasUniqueBehavior<IComponentValue>().Should().BeTrue();
        Exception? error = null;
        lease.TryGetBehavior<IAmbiguousBehavior>(out _).Should().BeFalse();
        try { lease.GetBehavior<IAmbiguousBehavior>(); } catch (Exception e1) { error = e1; }
        error.Should().BeOfType<BehaviorQueryException>().Which.Availability.Should().Be(BehaviorAvailability.Ambiguous);
        error = null;
        try { lease.GetBehavior<IUnprovidedBehavior>(); } catch (Exception e1) { error = e1; }
        error.Should().BeOfType<BehaviorQueryException>().Which.Message.Should().Contain("No behavior");
    }

    [Fact]
    public void ForEach_keeps_earlier_unique_callbacks_when_a_later_archetype_is_ambiguous() {
        using var world = World.Create();
        world.Create(new ComponentA());
        world.Create(new ComponentA(), new ComponentB());
        var second = SecondAmbiguousBehavior.Descriptor with { RequiredComponents = [RegisteredType.FromComponent<ComponentB>()] };
        var runtime = new BehaviorRuntime(world, descriptors: [FirstAmbiguousBehavior.Descriptor, second]);
        var calls = 0;
        var report = runtime.ForEach<IAmbiguousBehavior>(_ => calls++);
        calls.Should().Be(1);
        report.SkippedArchetypes.Should().ContainSingle().Which.Reason.Should().Be(BehaviorBorrowFailure.Ambiguous);
    }

    [Fact]
    public void Cyclic_unique_dependencies_are_wired_to_the_same_graph_instances() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [StrictCycleABehavior.Descriptor, StrictCycleBBehavior.Descriptor]);
        var e = world.Create();
        using var lease = runtime.Borrow(e);
        var a = lease.GetBehavior<IStrictCycleA>();
        var b = lease.GetBehavior<IStrictCycleB>();
        a.Other.Should().BeSameAs(b);
        b.Other.Should().BeSameAs(a);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ambiguous_cycles_are_reported_without_dropping_consumers(bool reverse) {
        using var world = World.Create();
        var a = StrictCycleABehavior.Descriptor;
        var b = StrictCycleBBehavior.Descriptor;
        // Two distinct concrete peers implementing the same cycle contracts are generated below.
        BehaviorDescriptor[] descriptors = [a, b, StrictCycleXBehavior.Descriptor, StrictCycleYBehavior.Descriptor];
        var runtime = new BehaviorRuntime(world, descriptors: reverse ? descriptors.Reverse().ToArray() : descriptors);
        var e = world.Create();
        var report = runtime.Explain(world.GetEntityData(e).Archetype);
        report.Implementations.Should().OnlyContain(i => i.IsApplicable);
        report.Problems.Should().HaveCount(2);
        report.CanInstantiate.Should().BeTrue();
    }

    [Fact]
    public void ForEach_skips_unrelated_invalid_plans_when_the_requested_contract_is_absent() {
        using var world = World.Create();
        world.Create(new ComponentA()); // unrelated invalid consumer, no ITestBehaviorC
        world.Create(new ComponentC()); // requested contract is valid here
        var one = StrictOneBehavior.Descriptor with { RequiredComponents = [RegisteredType.FromComponent<ComponentA>()] };
        var runtime = new BehaviorRuntime(world, descriptors: [one, FirstAmbiguousBehavior.Descriptor,
            SecondAmbiguousBehavior.Descriptor, ComponentSpecificBehavior.Descriptor]);
        var calls = 0;
        runtime.ForEach<ITestBehaviorC>(_ => calls++);
        calls.Should().Be(1);
    }

    [Fact]
    public void Incomparable_candidates_use_frontier_priority_even_when_the_winner_has_fewer_conditions() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [
            ComponentSpecificBehavior.Descriptor with { Priority = 5 },
            UnconstrainedBehavior.Descriptor with { RequiredComponents = [RegisteredType.FromComponent<ComponentA>(), RegisteredType.FromComponent<ComponentB>()] }
        ]);
        var e = world.Create(new ComponentA(), new ComponentB(), new ComponentC());
        using var lease = runtime.Borrow(e);
        lease.GetBehavior<ITestBehaviorC>().Should().BeOfType<ComponentSpecificBehavior>();
    }

    [Fact]
    public void A_missing_component_in_a_cycle_cascades_to_all_dependents_independently_of_order() {
        using var world = World.Create();
        var e = world.Create();
        BehaviorDescriptor[] descriptors = [StrictCycleABehavior.Descriptor,
            StrictCycleBBehavior.Descriptor with { RequiredComponents = [RegisteredType.FromComponent<ComponentA>()] }, StrictCycleCBehavior.Descriptor];
        foreach (var first in Enumerable.Range(0, 3))
            foreach (var second in Enumerable.Range(0, 3).Where(i => i != first)) {
                var third = 3 - first - second;
                using var runtime = new BehaviorRuntime(world, descriptors: [descriptors[first], descriptors[second], descriptors[third]]);
                var report = runtime.Explain(world.GetEntityData(e).Archetype);
                report.Implementations.Should().OnlyContain(x => !x.IsApplicable);
                report.Implementations.Single(x => x.ImplementationType == typeof(StrictCycleCBehavior)).Exclusions
                    .Should().Contain(x => x.RegisteredProviders.Contains(typeof(StrictCycleABehavior)));
                report.Implementations.Single(x => x.ImplementationType == typeof(StrictCycleABehavior)).Exclusions
                    .Should().Contain(x => x.RegisteredProviders.Contains(typeof(StrictCycleBBehavior)));
            }
    }

    [Fact]
    public void A_many_consumer_keeps_an_ambiguous_contract_instantiable_and_gets_all_providers() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [FirstAmbiguousBehavior.Descriptor, SecondAmbiguousBehavior.Descriptor, StrictManyBehavior.Descriptor]);
        var e = world.Create(new ComponentA());
        runtime.Explain(world.GetEntityData(e).Archetype).CanInstantiate.Should().BeTrue();
        using var lease = runtime.Borrow(e);
        lease.GetBehavior<IStrictMany>().Count.Should().Be(2);
    }

    private sealed class CountingProvider : IServiceProvider {
        public int Calls;
        public object? GetService(Type t) { Calls++; return null; }
    }
}

internal interface IStrictConsumer : IBehavior;
[Behavior(AutoRegister = false)]
internal sealed partial class StrictOneBehavior : BehaviorBase, IStrictConsumer {
    [FromBehavior] private IAmbiguousBehavior _dependency;
    [FromService] private IDisposable? _service;
}
[Behavior(AutoRegister = false)]
internal sealed partial class StrictOptionalBehavior : BehaviorBase, IStrictConsumer {
    [FromBehavior] private IAmbiguousBehavior? _dependency;
    [FromService] private IDisposable? _service;
}

internal interface IStrictCycleA : IBehavior { IStrictCycleB Other { get; } }
internal interface IStrictCycleB : IBehavior { IStrictCycleA Other { get; } }
[Behavior(AutoRegister = false)]
internal sealed partial class StrictCycleABehavior : BehaviorBase, IStrictCycleA {
    [FromBehavior] private IStrictCycleB _other;
    public IStrictCycleB Other => _other;
}
[Behavior(AutoRegister = false)]
internal sealed partial class StrictCycleBBehavior : BehaviorBase, IStrictCycleB {
    [FromBehavior] private IStrictCycleA _other;
    public IStrictCycleA Other => _other;
}

[Behavior(AutoRegister = false)]
internal sealed partial class StrictCycleXBehavior : BehaviorBase, IStrictCycleA {
    public IStrictCycleB Other => throw new NotSupportedException();
}
[Behavior(AutoRegister = false)]
internal sealed partial class StrictCycleYBehavior : BehaviorBase, IStrictCycleB {
    public IStrictCycleA Other => throw new NotSupportedException();
}

internal interface IStrictCycleC : IBehavior;
[Behavior(AutoRegister = false)]
internal sealed partial class StrictCycleCBehavior : BehaviorBase, IStrictCycleC {
    [FromBehavior] private IStrictCycleA _dependency;
}
internal interface IStrictMany : IBehavior { int Count { get; } }
[Behavior(AutoRegister = false)]
internal sealed partial class StrictManyBehavior : BehaviorBase, IStrictMany {
    [FromBehavior] private IReadOnlyList<IAmbiguousBehavior> _dependencies;
    public int Count => _dependencies.Count;
}

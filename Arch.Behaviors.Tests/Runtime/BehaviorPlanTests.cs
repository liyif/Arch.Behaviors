#region

using Arch.Behaviors.Tests.Fixtures;
using Arch.Core;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class BehaviorPlanTests {
    [Fact]
    public void Explain_does_not_create_graphs_or_resolve_external_services() {
        var factoryCalls = 0;
        using var provider = new ServiceCollection().AddTransient<IServiceStamp>(_ => {
            factoryCalls++;
            throw new InvalidOperationException("must not be constructed by Explain");
        }).BuildServiceProvider();
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ServiceConsumerBehavior.Descriptor], services: provider, initialPoolSize: 1);
        var entity = world.Create(new ServiceComponent { Value = 11 });
        var archetype = world.GetEntityData(entity).Archetype;
        var poolEvents = 0;
        runtime.PoolExhausted += _ => poolEvents++;

        var report = runtime.Explain(archetype);

        report.Implementations.Should().ContainSingle().Which.IsApplicable.Should().BeTrue();
        factoryCalls.Should().Be(0);
        poolEvents.Should().Be(0);
        runtime.Explain(archetype).Should().BeSameAs(report);
        using var lease = runtime.Borrow(entity);
        lease.GetBehaviorStatus<IServiceConsumer>().Should().Be(BehaviorAvailability.Unavailable);
        lease.Report.Issues.Should().Contain(x => x.Error != null && x.Error.Message.Contains("must not be constructed by Explain"));
        factoryCalls.Should().Be(1);
    }

    [Fact]
    public void Explain_links_missing_dependency_to_its_excluded_provider() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            CascadeDependentBehavior.Descriptor, CascadeProviderBehavior.Descriptor
        ]);
        var entity = world.Create(new ComponentA());
        var report = runtime.Explain(world.GetEntityData(entity).Archetype);
        var dependent = report.Implementations.Single(x => x.ImplementationType == typeof(CascadeDependentBehavior));
        var provider = report.Implementations.Single(x => x.ImplementationType == typeof(CascadeProviderBehavior));

        dependent.IsApplicable.Should().BeFalse();
        dependent.Exclusions.Should().Contain(x => x.Reason == BehaviorExclusionReason.MissingRequiredBehavior
            && x.DependencyType == typeof(ITestBehaviorB) && x.RegisteredProviders.Contains(typeof(CascadeProviderBehavior)));
        provider.Exclusions.Should().Contain(x => x.Reason == BehaviorExclusionReason.MissingComponent
            && x.DependencyType == typeof(ComponentB));
        report.Contracts.Single(x => x.ContractType == typeof(ITestBehaviorB)).Status.Should().Be(BehaviorResolutionStatus.None);
        using var lease = runtime.Borrow(entity);
        lease.GetBehaviors<ITestBehaviorA>().Should().BeEmpty();
    }

    [Fact]
    public void Explain_records_external_field_source_and_declaring_identity() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            ServiceConsumerBehavior.Descriptor, ResourceInjectedBehavior.Descriptor
        ]);
        var entity = world.Create(new ServiceComponent());
        var report = runtime.Explain(world.GetEntityData(entity).Archetype);
        var service = report.Implementations.Single(x => x.ImplementationType == typeof(ServiceConsumerBehavior));
        var resource = report.Implementations.Single(x => x.ImplementationType == typeof(ResourceInjectedBehavior));

        service.Dependencies.Should().Contain(x => x.Source == DependencySource.Service && x.FieldName == "_required"
            && x.DependencyType == typeof(IServiceStamp) && x.DeclaringType == typeof(ServiceConsumerBehavior) && !x.IsOptional);
        service.Dependencies.Should().Contain(x => x.Source == DependencySource.Service && x.FieldName == "_optional" && x.IsOptional);
        service.Dependencies.Should().Contain(x => x.Source == DependencySource.Component && x.DependencyType == typeof(ServiceComponent));
        resource.Dependencies.Should().Contain(x => x.Source == DependencySource.Resource && x.FieldName == "_r" && !x.IsOptional);
        resource.Dependencies.Should().Contain(x => x.Source == DependencySource.Resource && x.FieldName == "_rOpt" && x.IsOptional);
    }

    [Fact]
    public void Explain_reports_ambiguity_without_firing_pool_events() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            FirstAmbiguousBehavior.Descriptor, SecondAmbiguousBehavior.Descriptor
        ], initialPoolSize: 1);
        var entity = world.Create(new ComponentA());
        var archetype = world.GetEntityData(entity).Archetype;
        var events = 0;
        runtime.ResolutionAmbiguity += (_, _, _) => events++;

        var report = runtime.Explain(archetype);

        report.HasAmbiguities.Should().BeTrue();
        var contract = report.Contracts.Single(x => x.ContractType == typeof(IAmbiguousBehavior));
        contract.Status.Should().Be(BehaviorResolutionStatus.Ambiguous);
        contract.SelectedImplementationType.Should().BeNull();
        contract.Candidates.Should().HaveCount(2);
        events.Should().Be(0);
        using var lease = runtime.Borrow(entity);
        events.Should().Be(1);
        lease.GetBehaviors<IAmbiguousBehavior>().Should().HaveCount(2);
        lease.HasUniqueBehavior(BehaviorContract<IAmbiguousBehavior>.Id).Should().BeFalse();
    }

    [Fact]
    public void Explain_and_pool_choose_the_same_priority_winner() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [
            LowPriorityBehavior.Descriptor, HighPriorityBehavior.Descriptor
        ]);
        var entity = world.Create(new ComponentA());
        var report = runtime.Explain(world.GetEntityData(entity).Archetype);
        var contract = report.Contracts.Single(x => x.ContractType == typeof(IPrioritizedBehavior));

        contract.Status.Should().Be(BehaviorResolutionStatus.Unique);
        contract.SelectedImplementationType.Should().Be(typeof(HighPriorityBehavior));
        using var lease = runtime.Borrow(entity);
        lease.GetBehavior<IPrioritizedBehavior>().GetType().Should().Be(contract.SelectedImplementationType);
    }

    [Fact]
    public void Explain_returns_read_only_collections() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        var report = runtime.Explain(world.GetEntityData(world.Create(new ComponentA())).Archetype);

        Action clearImplementations = () => ((IList<BehaviorImplementationReport>)report.Implementations).Clear();
        Action clearComponents = () => ((IList<Type>)report.Components).Clear();
        Action clearDependencies = () => ((IList<BehaviorDependencyReport>)report.Implementations[0].Dependencies).Clear();

        clearImplementations.Should().Throw<NotSupportedException>();
        clearComponents.Should().Throw<NotSupportedException>();
        clearDependencies.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Explain_rejects_an_archetype_from_another_world() {
        using var world = World.Create();
        using var otherWorld = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor]);
        var foreign = otherWorld.GetEntityData(otherWorld.Create(new ComponentA())).Archetype;

        Action explain = () => runtime.Explain(foreign);

        explain.Should().Throw<ArgumentException>().WithMessage("*world*");
    }

    [Fact]
    public void Explain_identifies_component_exclusions() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [PlainBehavior.Descriptor]);
        var report = runtime.Explain(world.GetEntityData(world.Create(new ExcludedComponent())).Archetype);

        report.Implementations[0].IsApplicable.Should().BeFalse();
        report.Implementations[0].Exclusions.Should().ContainSingle().Which.Reason
            .Should().Be(BehaviorExclusionReason.ExcludedComponentPresent);
    }
}

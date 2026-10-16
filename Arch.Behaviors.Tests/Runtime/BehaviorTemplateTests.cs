#region

using Arch.Behaviors.Attributes;
using Arch.Core;
using Arch.Behaviors.Tests.TemplateLibrary;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class BehaviorTemplateTests {
    [Fact]
    public void Cross_assembly_templates_keep_private_fields_and_hidden_contracts_without_downstream_member_scanning() {
        using var world = World.Create();
        var provider = new ExternalTemplateProvider();
        using var runtime = new BehaviorRuntime(world, descriptors: [ExternalConcreteBehavior.Descriptor], services: provider, initialPoolSize: 1);
        var e = ExternalTemplateFixtures.CreateEntity(world, 15);
        world.Add(e, new ComponentB { V = 25 });
        using var lease = runtime.Borrow(e);
        var b = lease.GetBehavior<IExternalDerived>();
        b.RootValue.Should().Be(15);
        b.MiddleValue.Should().Be(25);
        b.ServiceNumbers.Should().Equal(1, 2, 3);
        provider.Calls.Should().Be(3);
        lease.GetBehavior<IExternalTemplateRoot>().Should().BeSameAs(b);
        var report = runtime.Explain(world.GetEntityData(e).Archetype);
        report.Implementations.Single().Priority.Should().Be(9);
        report.Implementations.Single().Dependencies.Where(x => x.FieldName == "_service").Should().HaveCount(3);
        report.Contracts.Should().Contain(x => x.ContractType.Name == "IHiddenTemplateContract");
        BehaviorCatalog.Descriptors.Should().NotContain(x => x.Type == typeof(ExternalRootTemplate) || x.Type == typeof(ExternalMiddleTemplate));
        var other = ExternalTemplateFixtures.CreateEntity(world, 150);
        world.Add(other, new ComponentB { V = 250 });
        lease.MoveTo(other);
        b.RootValue.Should().Be(150);
        b.MiddleValue.Should().Be(250);
        provider.Calls.Should().Be(3);
    }

    [Fact]
    public void Explicit_zero_priority_overrides_an_inherited_nonzero_priority() =>
        ExplicitZeroTemplateBehavior.Descriptor.Priority.Should().Be(0);

    [Fact]
    public void Templates_do_not_register_and_private_fields_at_each_level_bind_and_inject_once() {
        BehaviorCatalog.Descriptors.Should().NotContain(x => x.Type == typeof(RootBehaviorTemplate) || x.Type == typeof(MiddleBehaviorTemplate));
        using var world = World.Create();
        var provider = new TemplateValueProvider();
        using var runtime = new BehaviorRuntime(world, descriptors: [ConcreteTemplateBehavior.Descriptor, StrictCycleXBehavior.Descriptor],
            resources: new Dictionary<Type, object> { [typeof(TemplateResource)] = new TemplateResource() }, services: provider, initialPoolSize: 1);
        var e = world.Create(new ComponentA { V = 4 }, new ComponentB { V = 6 }, new ComponentC());
        using var lease = runtime.Borrow(e);
        var b = lease.GetBehavior<ITemplateValues>();
        b.RootValue.Should().Be(4);
        b.MiddleValue.Should().Be(6);
        b.Values.Should().Equal(1, 2, 3); // same field name in three classes, exactly one resolution each
        b.Parent.Should().BeSameAs(lease.GetBehavior<IStrictCycleA>());
        provider.Calls.Should().Be(3);
        var report = runtime.Explain(world.GetEntityData(e).Archetype);
        var implementation = report.Implementations.Single(x => x.ImplementationType == typeof(ConcreteTemplateBehavior));
        implementation.RequiredComponents.Should().BeEquivalentTo([typeof(ComponentA), typeof(ComponentB), typeof(ComponentC)]);
        implementation.Priority.Should().Be(8); // nearest explicit priority
        implementation.Dependencies.Where(x => x.FieldName == "_service").Select(x => x.DeclaringType)
            .Should().BeEquivalentTo([typeof(RootBehaviorTemplate), typeof(MiddleBehaviorTemplate), typeof(ConcreteTemplateBehavior)]);
        var other = world.Create(new ComponentA { V = 40 }, new ComponentB { V = 60 }, new ComponentC());
        lease.MoveTo(other);
        b.RootValue.Should().Be(40);
        b.MiddleValue.Should().Be(60);
        provider.Calls.Should().Be(3);
    }

    [Fact]
    public void Template_conditions_gate_the_whole_concrete_implementation() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [ConcreteTemplateBehavior.Descriptor]);
        var e = world.Create(new ComponentA(), new ComponentB()); // ComponentC is required at root
        var report = runtime.Explain(world.GetEntityData(e).Archetype);
        report.Implementations.Single().IsApplicable.Should().BeFalse();
        report.Implementations.Single().Exclusions.Should().Contain(x => x.DependencyType == typeof(ComponentC));
        runtime.Prepare(world.GetEntityData(e).Archetype, 1); // no surviving required service or resource fields
    }

    [Fact]
    public void Exported_template_metadata_is_readonly_and_derived_declaration_mutation_cannot_corrupt_it() {
        var metadata = MiddleBehaviorTemplate.Template;
        Action mutate = () => ((IList<Type>)metadata.RequiredComponents).Clear();
        mutate.Should().Throw<NotSupportedException>();
        var declaration = ConcreteTemplateBehavior.Descriptor;
        declaration.ComponentDependencies[0].ComponentType.Id = -1;
        ConcreteTemplateBehavior.Descriptor.ComponentDependencies.Should().OnlyContain(x => x.ComponentType.Id >= 0);
        metadata.Dependencies.Should().Contain(x => x.DeclaringType == typeof(RootBehaviorTemplate) && x.FieldName == "_value");
    }

    [Fact]
    public void A_template_without_business_contracts_is_valid_and_never_registered() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [LocalOnlyConcreteBehavior.Descriptor]);
        var e = world.Create(new ComponentA { V = 12 });
        using var lease = runtime.Borrow(e);
        lease.GetBehavior<ILocalOnly>().Value.Should().Be(12);
        BehaviorCatalog.Descriptors.Should().NotContain(x => x.Type == typeof(LocalOnlyTemplate));
    }
}

internal interface ITemplateValues : IBehavior {
    int RootValue { get; }
    int MiddleValue { get; }
    IReadOnlyList<int> Values { get; }
    IStrictCycleA Parent { get; }
}
internal sealed class TemplateResource;
internal interface ITemplateService { int Value { get; } }
internal sealed record TemplateService(int Value) : ITemplateService;
internal sealed class TemplateValueProvider : IServiceProvider {
    public int Calls;
    public object? GetService(Type type) => type == typeof(ITemplateService) ? new TemplateService(++Calls) : null;
}
[Behavior]
[RequiresComponent(typeof(ComponentC))]
[ExcludesComponent(typeof(ComponentD))]
[BehaviorPriority(2)]
internal abstract partial class RootBehaviorTemplate : BehaviorBase, ITemplateValues {
    [FromComponent] private ComponentRef<ComponentA> _value;
    [FromService] private ITemplateService _service;
    [FromBehavior] private IStrictCycleA _parent;
    [FromResource] private TemplateResource _resource;
    public int RootValue => _value.Value.V;
    public abstract int MiddleValue { get; }
    public abstract IReadOnlyList<int> Values { get; }
    protected int RootServiceValue => _service.Value;
    public IStrictCycleA Parent => _parent;
}
[Behavior]
[BehaviorPriority(8)]
internal abstract partial class MiddleBehaviorTemplate : RootBehaviorTemplate {
    [FromComponent] private ComponentRef<ComponentB> _value;
    [FromService] private ITemplateService _service;
    public override int MiddleValue => _value.Value.V;
    protected int MiddleServiceValue => _service.Value;
}
[Behavior(AutoRegister = false)]
internal sealed partial class ConcreteTemplateBehavior : MiddleBehaviorTemplate {
    [FromService] private ITemplateService _service;
    public override IReadOnlyList<int> Values => new[] { RootServiceValue, MiddleServiceValue, _service.Value };
}
internal interface ILocalOnly : IBehavior { int Value { get; } }
[Behavior]
internal abstract partial class LocalOnlyTemplate : BehaviorBase {
    [FromComponent] private ComponentRef<ComponentA> _component;
    protected int LocalValue => _component.Value.V;
}
[Behavior(AutoRegister = false)]
internal sealed partial class LocalOnlyConcreteBehavior : LocalOnlyTemplate, ILocalOnly {
    public int Value => LocalValue;
}

internal interface IExternalDerived : IExternalTemplateRoot {
    int MiddleValue { get; }
    IReadOnlyList<int> ServiceNumbers { get; }
}
[Behavior]
[BehaviorPriority(9)]
internal abstract partial class ExternalMiddleTemplate : ExternalRootTemplate, IExternalDerived {
    [FromComponent] private ComponentRef<ComponentB> _value;
    [FromService] private IExternalTemplateService _service;
    public int MiddleValue => _value.Value.V;
    protected int MiddleServiceNumber => _service.Number;
    public abstract IReadOnlyList<int> ServiceNumbers { get; }
}
[Behavior(AutoRegister = false)]
internal sealed partial class ExternalConcreteBehavior : ExternalMiddleTemplate {
    [FromService] private IExternalTemplateService _service;
    public override IReadOnlyList<int> ServiceNumbers => new[] { RootServiceNumber, MiddleServiceNumber, _service.Number };
}

[Behavior(AutoRegister = false)]
[BehaviorPriority(0)]
internal sealed partial class ExplicitZeroTemplateBehavior : ExternalMiddleTemplate {
    public override IReadOnlyList<int> ServiceNumbers => new[] { RootServiceNumber, MiddleServiceNumber };
}

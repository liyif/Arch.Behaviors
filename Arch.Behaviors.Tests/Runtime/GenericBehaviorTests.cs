#region

using System.Reflection;
using Arch.Behaviors.Attributes;
using Arch.Behaviors.Tests.TemplateLibrary;
using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class GenericBehaviorTests {
    [Fact]
    public void Empty_proxy_auto_registers_only_the_leaf_and_inherits_the_closed_binding() {
        var descriptor = BehaviorCatalog<ProxyGroup>.Descriptors.Should().ContainSingle().Which;
        descriptor.Type.Should().Be(typeof(HealthBehavior));
        descriptor.Priority.Should().Be(6);
        descriptor.Contracts.Should().ContainSingle().Which.Type.Should().Be(typeof(IValue<Health>));
        descriptor.ComponentDependencies.Should().ContainSingle().Which.DeclaringType.Should().Be(typeof(ValueTemplate<Health>));
        descriptor.ExcludedComponents.Should().ContainSingle().Which.Type.Should().Be(typeof(ExternalExcludedComponent));
        BehaviorCatalog.Descriptors.Should().NotContain(x => x.Type == typeof(HealthBehavior) || x.Type == typeof(ValueBehavior<Health>) || x.Type == typeof(ValueBehavior<Mana>));
        typeof(HealthBehavior).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Should().BeEmpty();

        using var world = World.Create();
        using var runtime = new BehaviorRuntime<ProxyGroup>(world);
        var first = world.Create(new Health(5));
        var second = world.Create(new Health(7));
        using var lease = runtime.Borrow(first);
        var value = lease.GetBehavior<IValue<Health>>();
        value.Should().BeOfType<HealthBehavior>();
        value.Value = new Health(12);
        world.Get<Health>(first).Amount.Should().Be(12);
        lease.MoveTo(second);
        value.Value.Amount.Should().Be(7);
    }

    [Fact]
    public void Manual_catalog_closes_two_types_and_resolves_generic_fields_across_assemblies() {
        BehaviorCatalog<ManualGroup>.Descriptors.Should().BeEmpty();
        BehaviorCatalog<ManualGroup>.Register(ValueBehavior<Health>.Descriptor);
        BehaviorCatalog<ManualGroup>.Register(ValueBehavior<Mana>.Descriptor);
        BehaviorCatalog<ManualGroup>.Register(ReaderBehavior<Health, Settings>.Descriptor);
        using var world = World.Create();
        var provider = new ComparerProvider();
        using var runtime = new BehaviorRuntime<ManualGroup>(world, services: provider,
            options: new() { Resources = new Dictionary<Type, object> { [typeof(Settings)] = new Settings() } });
        var entity = world.Create(new Health(8), new Mana(13));
        using var lease = runtime.Borrow(entity);
        var health = lease.GetBehavior<IValue<Health>>();
        health.Should().BeOfType<ValueBehavior<Health>>();
        var reader = lease.GetBehavior<IValueReader<Health>>();
        reader.Connected.Should().BeTrue();
        health.Value = new Health(42);
        reader.Read().Amount.Should().Be(42);
        lease.GetBehavior<IValue<Mana>>().Value.Amount.Should().Be(13);
        provider.Calls.Should().Be(1);
    }

    [Fact]
    public void Deferred_generic_component_conflicts_are_rejected_when_freezing_the_descriptor() {
        using var world = World.Create();
        Action create = () => new BehaviorRuntime(world, descriptors: [ValueBehavior<ExternalExcludedComponent>.Descriptor]);
        create.Should().Throw<ArgumentException>().WithMessage("*both required and excluded*");
    }

    [Fact]
    public void Plain_root_and_nonsealed_concrete_layer_support_independent_factories() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [BasicBehavior.Descriptor, ExtendedBehavior.Descriptor]);
        var entity = world.Create(new Health(3), new Mana(9));
        using var lease = runtime.Borrow(entity);
        var values = lease.GetBehaviors<IBasic>();
        values.Select(x => x.GetType()).Should().Equal(typeof(BasicBehavior), typeof(ExtendedBehavior));
        values.Select(x => x.Total).Should().Equal(3, 12);
    }

    private sealed class ManualGroup;
    private sealed class Settings;
    private sealed class ComparerProvider : IServiceProvider {
        public int Calls { get; private set; }
        public object? GetService(Type serviceType) {
            Calls++;
            return serviceType == typeof(IComparer<Health>) ? Comparer<Health>.Default : null;
        }
    }
}

internal readonly record struct Health(int Amount);
internal readonly record struct Mana(int Amount);
internal sealed class ProxyGroup;

internal abstract class HealthUtility : ValueBehavior<Health> {
    protected HealthUtility(BehaviorBindingContext ctx) : base(ctx) { }
}

[Behavior, BehaviorGroup<ProxyGroup>]
internal sealed partial class HealthBehavior : HealthUtility { }

internal interface IBasic : IBehavior { int Total { get; } }
internal abstract class PlainRoot : BehaviorBase, IBasic {
    protected PlainRoot(BehaviorBindingContext ctx) : base(ctx) { }
    public abstract int Total { get; }
}

[Behavior(AutoRegister = false)]
internal partial class BasicBehavior : PlainRoot {
    [FromComponent] private ComponentRef<Health> _health;
    public override int Total => _health.Value.Amount;
}

[Behavior(AutoRegister = false)]
internal sealed partial class ExtendedBehavior : BasicBehavior {
    [FromComponent] private ComponentRef<Mana> _mana;
    public override int Total => base.Total + _mana.Value.Amount;
}

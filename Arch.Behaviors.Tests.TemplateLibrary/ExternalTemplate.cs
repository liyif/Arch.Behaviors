using Arch.Behaviors.Attributes;
using Arch.Core;

namespace Arch.Behaviors.Tests.TemplateLibrary;

internal struct HiddenTemplateComponent { public int Value; }
public struct ExternalExcludedComponent;
internal interface IHiddenTemplateContract : IBehavior;
internal interface IHiddenTemplateService { int Number { get; } }
internal sealed record HiddenTemplateService(int Number) : IHiddenTemplateService;
public interface IExternalTemplateService { int Number { get; } }
internal sealed record ExternalTemplateService(int Number) : IExternalTemplateService;
public interface IExternalTemplateRoot : IBehavior {
    int RootValue { get; }
    int RootServiceNumber { get; }
}

[Behavior]
[BehaviorPriority(5)]
[ExcludesComponent(typeof(ExternalExcludedComponent))]
public abstract partial class ExternalRootTemplate : BehaviorBase, IExternalTemplateRoot, IHiddenTemplateContract {
    [FromComponent] private ComponentRef<HiddenTemplateComponent> _value;
    [FromService] private IHiddenTemplateService _service;
    public int RootValue => _value.Value.Value;
    public int RootServiceNumber => _service.Number;
}

public sealed class ExternalTemplateProvider : IServiceProvider {
    public int Calls { get; private set; }
    public object? GetService(Type type) {
        if (type == typeof(IHiddenTemplateService)) return new HiddenTemplateService(++Calls);
        if (type == typeof(IExternalTemplateService)) return new ExternalTemplateService(++Calls);
        return null;
    }
}
public static class ExternalTemplateFixtures {
    public static Entity CreateEntity(World world, int value) => world.Create(new HiddenTemplateComponent { Value = value });
}

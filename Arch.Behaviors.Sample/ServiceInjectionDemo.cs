using Arch.Behaviors.Attributes;
using Arch.Core;
using Microsoft.Extensions.DependencyInjection;

namespace Arch.Behaviors.Sample;

internal static class ServiceInjectionDemo {
    public static void Run() {
        using var provider = new ServiceCollection()
            .AddScoped<VisitCounter>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world,
            descriptors: [VisitBehavior.Descriptor], initialPoolSize: 1, services: scope.ServiceProvider);
        var first = world.Create(new VisitTarget { Id = 1 });
        var second = world.Create(new VisitTarget { Id = 2 });

        Console.WriteLine();
        Console.WriteLine("=== Standard DI: one scoped service across entity moves and graph reuse ===");
        var report = runtime.Explain(world.GetEntityData(first).Archetype);
        Console.WriteLine($"  plan: {report.Implementations[0].Dependencies.Count(x => x.Source == DependencySource.Service)} service declarations");
        using (var lease = runtime.Borrow(first)) {
            lease.GetBehavior<IVisit>().Record();
            lease.MoveTo(second);
            lease.GetBehavior<IVisit>().Record();
        }
        using (var reused = runtime.Borrow(first)) reused.GetBehavior<IVisit>().Record();
        Console.WriteLine($"  scoped visit count = {scope.ServiceProvider.GetRequiredService<VisitCounter>().Count}");
        // The service scope remains alive for the runtime's complete period of use.
    }
}

public struct VisitTarget { public int Id; }
public interface IVisit : IBehavior { void Record(); }
public sealed class VisitCounter { public int Count { get; private set; } public void Record() => Count++; }
public interface IVisitObserver { void Recorded(int entityId); }

[Behavior]
public abstract partial class VisitTrackingTemplate : BehaviorBase {
    [FromService] private VisitCounter _counter;
    [FromService] private IVisitObserver? _observer;

    protected void RecordVisit(int entityId) {
        _counter.Record();
        _observer?.Recorded(entityId);
        Console.WriteLine($"  target {entityId}: visit {_counter.Count}");
    }
}

[Behavior]
public sealed partial class VisitBehavior : VisitTrackingTemplate, IVisit {
    [FromComponent] private ComponentRef<VisitTarget> _target;
    public void Record() => RecordVisit(_target.Value.Id);
}

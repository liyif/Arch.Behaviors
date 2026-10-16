using Arch.Behaviors.Attributes;
using Arch.Core;
using Microsoft.Extensions.DependencyInjection;

namespace Arch.Behaviors.Sample;

internal static class ServiceInjectionDemo {
    public static void Run() {
        var creations = 0;
        using var provider = new ServiceCollection()
            .AddScoped(_ => { creations++; return new VisitCounter(); })
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();
        using var world = World.Create();
        VisitCounter counter;
        using (var runtime = new BehaviorRuntime(world,
            descriptors: [VisitBehavior.Descriptor], initialPoolSize: 1, services: scope.ServiceProvider,
            resources: new Dictionary<Type, object> { [typeof(VisitOptions)] = new VisitOptions("actor") })) {
            var first = world.Create(new VisitTarget { Id = 1 });
            var second = world.Create(new VisitTarget { Id = 2 });
            var archetype = world.GetEntityData(first).Archetype;
            var plan = runtime.Explain(archetype);
            SampleOutput.Verify(creations == 0 && plan.Implementations.Single().Dependencies.Count == 4,
                "Explain reads inherited field metadata without constructing services");
            runtime.Prepare(archetype, 1).RequireReady<IVisit>().ThrowIfIncomplete();
            counter = scope.ServiceProvider.GetRequiredService<VisitCounter>();
            using (var lease = runtime.Borrow<IVisit>(first)) {
                var visit = lease.GetBehavior<IVisit>();
                visit.Record();
                lease.MoveTo(second);
                SampleOutput.Verify(ReferenceEquals(visit, lease.GetBehavior<IVisit>()), "MoveTo keeps the behavior instance and changes its ECS binding");
                visit.Record();
            }
            using (var lease = runtime.Borrow<IVisit>(first)) {
                var visit = lease.GetBehavior<IVisit>();
                visit.Record();
                SampleOutput.Verify(visit.GraphRecords == 3 && visit.EntityRecords == 2,
                    "Ordinary fields persist across rentals; entity-specific state lives in components");
                SampleOutput.Verify(!visit.HasObserver && lease.Report.Health == BehaviorHealth.Complete, "An absent optional service is normal, with Complete graph health");
                using var concurrent = runtime.Borrow<IVisit>(second);
                SampleOutput.Verify(!ReferenceEquals(visit, concurrent.GetBehavior<IVisit>()) &&
                    ReferenceEquals(visit.Counter, concurrent.GetBehavior<IVisit>().Counter),
                    "Concurrent graphs have distinct behaviors and share the caller's scoped service");
            }
            SampleOutput.Verify(creations == 1 && counter.Count == 3, "One scoped service records three visits across entities and graphs");
        }
        SampleOutput.Verify(!counter.IsDisposed, "Closing Runtime leaves caller-owned services alive");
        scope.Dispose();
        SampleOutput.Verify(counter.IsDisposed, "Closing the caller's scope disposes its service");
    }
}

public struct VisitTarget { public int Id, Visits; }
public sealed record VisitOptions(string Label);
public interface IVisit : IBehavior {
    VisitCounter Counter { get; }
    int EntityRecords { get; }
    int GraphRecords { get; }
    bool HasObserver { get; }
    void Record();
}
public sealed class VisitCounter : IDisposable {
    public int Count { get; private set; }
    public bool IsDisposed { get; private set; }
    public void Record() => Count++;
    public void Dispose() => IsDisposed = true;
}
public interface IVisitObserver { void Recorded(int entityId); }

// Each declaring layer owns its private fields. The generator calls the base external
// resolver once, then the derived connector/binder; no reflected private-field access.
[Behavior]
public abstract partial class VisitTrackingTemplate : BehaviorBase {
    [FromService] private VisitCounter _counter;
    [FromService] private IVisitObserver? _observer;
    [FromResource] private VisitOptions _options;
    public VisitCounter Counter => _counter;
    public bool HasObserver => _observer is not null;
    protected void RecordVisit(int entityId, int entityVisits, int graphVisits) {
        _counter.Record();
        _observer?.Recorded(entityId);
        Console.WriteLine($"  {_options.Label} {entityId}: entity visits={entityVisits}, graph visits={graphVisits}, scope total={_counter.Count}");
    }
}
[Behavior(AutoRegister = false)]
public sealed partial class VisitBehavior : VisitTrackingTemplate, IVisit {
    [FromComponent] private ComponentRef<VisitTarget> _target;
    private int _graphRecords; // Deliberately per pooled object, not per entity.
    public int EntityRecords => _target.Value.Visits;
    public int GraphRecords => _graphRecords;
    public void Record() {
        _target.Value.Visits++;
        _graphRecords++;
        RecordVisit(_target.Value.Id, EntityRecords, GraphRecords);
    }
}

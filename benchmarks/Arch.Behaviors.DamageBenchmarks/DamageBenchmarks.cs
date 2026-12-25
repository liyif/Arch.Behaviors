using System.Diagnostics;
using BenchmarkDotNet.Attributes;

namespace Arch.Behaviors.DamageBenchmarks;

[MemoryDiagnoser]
public class DamageBenchmarks {
    public IEnumerable<Scenario> Cases => Environment.GetEnvironmentVariable("DAMAGE_MATRIX") == "1"
        ? Scenario.Matrix : Scenario.Main;

    [ParamsSource(nameof(Cases))]
    public Scenario Case { get; set; } = null!;

    private Scene _scene = null!;
    private BranchPass _branch = null!;
    private SystemsPass _systems = null!;
    private SpecializedPass _specialized = null!;
    private BehaviorPass? _behaviors;

    [GlobalSetup(Target = nameof(ArchBranch))]
    public void SetupBranch() {
        _scene = new Scene(Case);
        _branch = new BranchPass(_scene.World);
        Prepare(_branch.Run);
    }

    [GlobalSetup(Target = nameof(ArchSystems))]
    public void SetupSystems() {
        _scene = new Scene(Case);
        _systems = new SystemsPass(_scene.World);
        Prepare(_systems.Run);
    }

    [GlobalSetup(Target = nameof(ArchSpecialized))]
    public void SetupSpecialized() {
        _scene = new Scene(Case);
        _specialized = new SpecializedPass(_scene.World, _scene.Masks);
        Prepare(_specialized.Run);
    }

    [GlobalSetup(Target = nameof(Behaviors))]
    public void SetupBehaviors() => Setup(Composition.Classes);
    [GlobalSetup(Target = nameof(Boxed))] public void SetupBoxed() => Setup(Composition.Boxed);
    [GlobalSetup(Target = nameof(Embedded))] public void SetupEmbedded() => Setup(Composition.Embedded);
    [GlobalSetup(Target = nameof(Values))] public void SetupValues() => Setup(Composition.Values);

    private void Setup(Composition composition) {
        _scene = new Scene(Case);
        _behaviors = new BehaviorPass(_scene.World, composition: composition);
        Prepare(_behaviors.Run, _behaviors);
    }

    private void Prepare(Action run, BehaviorPass? behaviors = null) {
        Verification.Check(_scene, run, behaviors);
        // Short jobs showed timing shifts during sampling. Exercise the actual pass
        // before BDN calibrates iteration length, in whole graph/charge rotations.
        var start = Stopwatch.GetTimestamp();
        do {
            for (int i = 0; i < 8; i++) run();
        } while (Stopwatch.GetElapsedTime(start).TotalSeconds < 4);
        behaviors?.Check(Case.Entities);
    }

    [Benchmark] public void ArchBranch() => _branch.Run();
    [Benchmark] public void ArchSystems() => _systems.Run();
    [Benchmark(Baseline = true)] public void ArchSpecialized() => _specialized.Run();
    [Benchmark] public void Behaviors() => _behaviors!.Run();

    [Benchmark] public void Boxed() => _behaviors!.Run();
    [Benchmark] public void Embedded() => _behaviors!.Run();
    [Benchmark] public void Values() => _behaviors!.Run();

    [GlobalCleanup]
    public void Cleanup() {
        _behaviors?.Check(Case.Entities);
        _behaviors?.Dispose();
        _scene.Dispose();
    }
}

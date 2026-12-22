using System.Diagnostics;
using BenchmarkDotNet.Attributes;

namespace Arch.Behaviors.DamageBenchmarks;

// A fresh World per operation prevents accidentally timing cached Arch queries.
// Process/JIT startup is excluded. Include entity creation, first frame and disposal.
[MemoryDiagnoser]
public class StartupBenchmarks {
    public IEnumerable<Scenario> Cases => Scenario.Main;

    [ParamsSource(nameof(Cases))]
    public Scenario Case { get; set; } = null!;

    [GlobalSetup(Target = nameof(ArchBranch))] public void SetupBranch() => Prepare(ArchBranch);
    [GlobalSetup(Target = nameof(ArchSystems))] public void SetupSystems() => Prepare(ArchSystems);
    [GlobalSetup(Target = nameof(ArchSpecialized))] public void SetupSpecialized() => Prepare(ArchSpecialized);
    [GlobalSetup(Target = nameof(Behaviors))] public void SetupBehaviors() => Prepare(Behaviors);

    [GlobalSetup(Target = nameof(BehaviorsSingleGraph))] public void SetupSingleGraph() => Prepare(BehaviorsSingleGraph);

    private void Prepare(Action lifecycle) {
        Verification.AllPaths(Case);
        var start = Stopwatch.GetTimestamp();
        do { lifecycle(); } while (Stopwatch.GetElapsedTime(start).TotalSeconds < 4);
    }

    [Benchmark]
    public void ArchBranch() {
        using var scene = new Scene(Case);
        new BranchPass(scene.World).Run();
    }

    [Benchmark]
    public void ArchSystems() {
        using var scene = new Scene(Case);
        new SystemsPass(scene.World).Run();
    }

    [Benchmark(Baseline = true)]
    public void ArchSpecialized() {
        using var scene = new Scene(Case);
        new SpecializedPass(scene.World, scene.Masks).Run();
    }

    [Benchmark]
    public void BehaviorsSingleGraph() {
        using var scene = new Scene(Case);
        using var pass = new BehaviorPass(scene.World, poolSize: 1);
        pass.Run();
    }

    [Benchmark]
    public void Behaviors() {
        using var scene = new Scene(Case);
        using var pass = new BehaviorPass(scene.World);
        pass.Run();
    }
}

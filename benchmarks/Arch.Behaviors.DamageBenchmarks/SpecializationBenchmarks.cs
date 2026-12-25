using BenchmarkDotNet.Attributes;

namespace Arch.Behaviors.DamageBenchmarks;

// Keep the World and registration directory out of the plan and first-frame measurements.
// IterationSetup forces one invocation for each uncached phase.
[MemoryDiagnoser]
public class SpecializationBenchmarks {
    [Params(Composition.Classes, Composition.Boxed, Composition.Embedded, Composition.Values)] public Composition Mode { get; set; }
    [Params(1, 32, 128)] public int Archetypes { get; set; }

    private Scene _scene = null!;
    private BehaviorRuntime _runtime = null!;

    [GlobalSetup]
    public void Setup() {
        _scene = new Scene(new Scenario(4096, Archetypes, Layout.Mixed));
        Reset();
        CompilePlans();
        FirstFrame();
        BindChunks();
        _runtime.Dispose();
        Reset();
        Prepare();
    }

    [IterationSetup(Target = nameof(CompilePlans))]
    public void ResetPlans() {
        _runtime.Dispose();
        Reset();
    }

    [IterationSetup(Target = nameof(FirstFrame))]
    public void ResetFrame() {
        ResetPlans();
        CompilePlans();
        Prepare();
    }

    private void Reset() => _runtime = BehaviorPass.CreateRuntime(_scene.World, Mode);

    private void Prepare() {
        foreach (var archetype in _scene.World.Archetypes.AsSpan())
            _runtime.Prepare(archetype, 1).ThrowIfIncomplete().RequireReady<IDamageable>();
    }

    [Benchmark]
    public void CompilePlans() {
        foreach (var archetype in _scene.World.Archetypes.AsSpan()) _runtime.Explain(archetype);
    }

    [Benchmark]
    public void FirstFrame() => _runtime.ForEach<IDamageable>(static target => target.TakeDamage());

    [Benchmark]
    public void BindChunks() {
        foreach (var archetype in _scene.World.Archetypes.AsSpan()) {
            using var lease = _runtime.Borrow<IDamageable>(archetype);
            for (int i = 0; i < archetype.ChunkCount; i++) lease.BindChunk(i);
        }
    }

    [GlobalCleanup]
    public void Cleanup() {
        _runtime.Dispose();
        _scene.Dispose();
    }
}

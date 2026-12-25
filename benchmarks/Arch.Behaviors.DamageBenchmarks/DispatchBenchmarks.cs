using BenchmarkDotNet.Attributes;
using System.Diagnostics;

namespace Arch.Behaviors.DamageBenchmarks;

// One composition per process so the callback never trains PGO on another case.
[MemoryDiagnoser]
public class DispatchBenchmarks {
    [ParamsAllValues] public Composition Mode { get; set; }
    private Scene _scene = null!;
    private BehaviorPass _pass = null!;

    [GlobalSetup(Target = nameof(Frame))]
    public void Setup() => Prepare(bindOnly: false);

    [GlobalSetup(Target = nameof(Bind))]
    public void SetupBind() => Prepare(bindOnly: true);

    private void Prepare(bool bindOnly) {
        _scene = new Scene(new Scenario(4096, 32, Layout.Mixed));
        _pass = new BehaviorPass(_scene.World, composition: Mode);
        _pass.CheckRoots(Mode is Composition.Classes or Composition.ManyOnly or Composition.SinglesOnly
            or Composition.Boxed or Composition.RootOnly ? 1 : 4);
        Verification.Check(_scene, _pass.Run, _pass);
        Action warm = bindOnly ? _pass.Bind : _pass.Run;
        var start = Stopwatch.GetTimestamp();
        do {
            for (var i = 0; i < 8; i++) warm();
        } while (Stopwatch.GetElapsedTime(start).TotalSeconds < 2);
        _pass.Check(_scene.Spec.Entities);
    }

    [Benchmark] public void Frame() => _pass.Run();

    [Benchmark] public void Bind() => _pass.Bind();

    [GlobalCleanup]
    public void Cleanup() {
        _pass.Check(_scene.Spec.Entities);
        _pass.Dispose();
        _scene.Dispose();
    }
}

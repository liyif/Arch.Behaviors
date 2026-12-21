using System.Diagnostics;
using System.Diagnostics.Tracing;
using Arch.Behaviors;
using Arch.Behaviors.Benchmarks;
using Arch.Core;
using Value = Arch.Behaviors.Benchmarks.Value;

[EventSource(Name = "Arch-Behaviors-Profiling")]
sealed class ProfilingEvents : EventSource {
    public static readonly ProfilingEvents Log = new();
    [Event(1, Level = EventLevel.Informational)]
    public void Phase(string scenario, string phase, long operations) => WriteEvent(1, scenario, phase, operations);
}

static class ProfilingScenarios {
    // Intentionally shared between history and measurement to test PGO call-site history.
    private static readonly Action<IProbe> Touch = static probe => probe.Touch();
    private static readonly Action<IProbe> NoOp = static _ => { };

    public static void Run(string scenario, string history, int durationMs, int warmupMs,
        int archetypes, int entitiesPerArchetype, int poolSize, int bindings, string? gate,
        Action<object> write) {
        if (durationMs < 1 || warmupMs < 0) throw new ArgumentOutOfRangeException(nameof(durationMs));
        if (history is not ("isolated" or "simple-first")) throw new ArgumentException("Unknown history.", nameof(history));
        if (history == "simple-first") {
            using var prior = new Fixture(archetypes, entitiesPerArchetype, poolSize);
            RunFor(() => prior.Runtime.ForEach(Touch), Math.Max(2000, warmupMs));
            prior.VerifyNoNewConstruction();
        }
        if (scenario is "cold-graph" or "cold-repair") {
            RunCold(scenario, durationMs, warmupMs, poolSize, gate, write);
            return;
        }
        var composite = scenario.EndsWith("composite", StringComparison.Ordinal);
        using var fixture = new Fixture(archetypes, entitiesPerArchetype, poolSize,
            composite: composite, bindings: bindings, trackFactoryCalls: true);
        var pools = fixture.World.Archetypes.AsSpan().ToArray().Select(fixture.Runtime.GetPool).ToArray();
        var graphCounts = pools.Select(pool => pool.AssemblyReports.Count).ToArray();
        var factoryCalls = fixture.FactoryCalls;
        var providerCalls = fixture.Counters.ProviderCalls;
        var expansions = 0;
        fixture.Runtime.PoolExhausted += _ => expansions++;
        BehaviorIterationReport? lastReport = null;
        BehaviorLease control = default;
        try {
            Action operation;
            switch (scenario) {
                case "behavior-noop":
                    operation = () => lastReport = fixture.Runtime.ForEach(NoOp);
                    break;
                case "behavior-simple":
                case "behavior-composite":
                    operation = () => lastReport = fixture.Runtime.ForEach(Touch);
                    break;
                case "arch-inline-simple": {
                    var query = new QueryDescription().WithAll<Value>();
                    var kernel = new SimpleArchQuery();
                    operation = () => fixture.World.InlineQuery<SimpleArchQuery, Value>(in query, ref kernel);
                    break;
                }
                case "arch-query-simple": {
                    var query = new QueryDescription().WithAll<Value>();
                    ForEach<Value> callback = static (ref Value value) => value.X++;
                    operation = () => fixture.World.Query(in query, callback);
                    break;
                }
                case "arch-inline-composite":
                case "arch-query-composite": {
                    control = fixture.Runtime.Borrow<IProbe>(fixture.Entity);
                    var kernel = ((CompositeBehavior)control.GetBehavior<IProbe>()).CreateArchQuery();
                    var query = new QueryDescription().WithAll<Value, Auxiliary>();
                    if (scenario == "arch-inline-composite")
                        operation = () => fixture.World.InlineQuery<CompositeArchQuery, Value, Auxiliary>(in query, ref kernel);
                    else {
                        ForEach<Value, Auxiliary> callback = (ref Value value, ref Auxiliary auxiliary) => kernel.Update(ref value, ref auxiliary);
                        operation = () => fixture.World.Query(in query, callback);
                    }
                    break;
                }
                case "borrow-ready":
                    operation = () => { using var lease = fixture.Runtime.Borrow<IProbe>(fixture.Entity); lease.GetBehavior<IProbe>().Touch(); };
                    break;
                default: throw new ArgumentException("Unknown profiling scenario.", nameof(scenario));
            }
            ProfilingEvents.Log.Phase(scenario, "warmup-start", 0);
            RunFor(operation, warmupMs);
            ProfilingEvents.Log.Phase(scenario, "warmup-end", 0);
            WaitForGate(gate, scenario);
            var before = fixture.Sum();
            var metrics = Measure(scenario, operation, durationMs);
            FinishGate(gate);
            var after = fixture.Sum();
            var entities = scenario == "borrow-ready" ? 1 : archetypes * entitiesPerArchetype;
            if (after.Value - before.Value != metrics.Operations * entities * (scenario == "behavior-noop" ? 0 : fixture.ExpectedDelta) ||
                after.Auxiliary - before.Auxiliary != (composite ? metrics.Operations * entities : 0))
                throw new Exception("Profiled work changed ECS results.");
            if (lastReport is not null && (lastReport.ProcessedEntityCount != entities || lastReport.SkippedArchetypes.Count != 0))
                throw new Exception("Profiled traversal skipped entities.");
            control.Dispose();
            if (expansions != 0 || fixture.FactoryCalls != factoryCalls || fixture.Counters.ProviderCalls != providerCalls ||
                fixture.Runtime.ActiveLeaseCount != 0 || pools.Where((pool, i) => pool.AvailableCount != poolSize ||
                    pool.AssemblyReports.Count != graphCounts[i]).Any())
                throw new Exception("Profiled loop changed graph construction or ownership.");
            write(new { kind = "profile-result", scenario, history, pid = Environment.ProcessId,
                archetypes, entitiesPerArchetype, entitiesPerOperation = entities, poolSize, bindings, warmupMs,
                metrics, factoryCalls = fixture.FactoryCalls - factoryCalls,
                providerCalls = fixture.Counters.ProviderCalls - providerCalls, expansions,
                activeLeases = fixture.Runtime.ActiveLeaseCount, graphCount = graphCounts.Sum(), validated = true });
        }
        finally { control.Dispose(); }
    }

    private static void RunCold(string scenario, int durationMs, int warmupMs, int size, string? gate, Action<object> write) {
        Action operation = scenario == "cold-graph" ? () => {
            using var fixture = new Fixture(1, 1, size, composite: true);
        } : () => {
            using var world = World.Create();
            var entity = world.Create(new Value(), new Auxiliary());
            var healthy = false;
            var leaf = LeafBehavior.Descriptor;
            using var runtime = new BehaviorRuntime(world,
                descriptors: [CompositeBehavior.Descriptor, leaf with {
                    Factory = binding => healthy ? leaf.Factory(binding) : throw new InvalidOperationException("Synthetic repair input")
                }, FirstEffectBehavior.Descriptor, SecondEffectBehavior.Descriptor],
                resources: new Dictionary<Type, object> { [typeof(Options)] = new Options() },
                services: new Provider(new Counters()), initialPoolSize: 0);
            var archetype = world.GetArchetype(entity);
            runtime.Prepare(archetype, size);
            healthy = true;
            if (runtime.RepairAsync(archetype).GetAwaiter().GetResult().ReplacedCount != size)
                throw new Exception("Profiled repair did not restore all graphs.");
        };
        RunFor(operation, warmupMs);
        WaitForGate(gate, scenario);
        var metrics = Measure(scenario, operation, durationMs);
        FinishGate(gate);
        write(new { kind = "profile-result", scenario, pid = Environment.ProcessId, poolSize = size,
            warmupMs, metrics, validated = true, scope = "World/Runtime construction through disposal" });
    }

    private static ProfileMetrics Measure(string scenario, Action operation, int durationMs) {
        using var process = Process.GetCurrentProcess();
        var beforeCpu = process.TotalProcessorTime;
        var beforeAllocation = GC.GetAllocatedBytesForCurrentThread();
        var beforeTotalAllocation = GC.GetTotalAllocatedBytes(true);
        var beforeGc = Enumerable.Range(0, 3).Select(GC.CollectionCount).ToArray();
        var beforePause = GC.GetTotalPauseDuration();
        ProfilingEvents.Log.Phase(scenario, "measurement-start", 0);
        var start = Stopwatch.GetTimestamp();
        var operations = RunFor(operation, durationMs);
        var elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        ProfilingEvents.Log.Phase(scenario, "measurement-end", operations);
        return new ProfileMetrics(operations, elapsedMs, (process.TotalProcessorTime - beforeCpu).TotalMilliseconds,
            GC.GetAllocatedBytesForCurrentThread() - beforeAllocation,
            GC.GetTotalAllocatedBytes(true) - beforeTotalAllocation,
            Enumerable.Range(0, 3).Select(i => GC.CollectionCount(i) - beforeGc[i]).ToArray(),
            (GC.GetTotalPauseDuration() - beforePause).TotalMilliseconds);
    }

    private static long RunFor(Action operation, int durationMs) {
        long count = 0;
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < durationMs) {
            for (var i = 0; i < 256; i++) operation();
            count += 256;
        }
        return count;
    }

    private static void WaitForGate(string? gate, string scenario) {
        if (gate is null) return;
        Directory.CreateDirectory(gate);
        File.WriteAllText(Path.Combine(gate, "ready.json"), System.Text.Json.JsonSerializer.Serialize(new { pid = Environment.ProcessId, scenario }));
        var wait = Stopwatch.StartNew();
        while (!File.Exists(Path.Combine(gate, "go"))) {
            if (wait.Elapsed.TotalSeconds > 60) throw new TimeoutException("Profiler did not release start gate.");
            Thread.Sleep(10);
        }
    }

    private static void FinishGate(string? gate) {
        if (gate is null) return;
        File.WriteAllText(Path.Combine(gate, "done"), "done");
        var wait = Stopwatch.StartNew();
        while (!File.Exists(Path.Combine(gate, "finish"))) {
            if (wait.Elapsed.TotalSeconds > 60) throw new TimeoutException("Profiler did not release finish gate.");
            Thread.Sleep(10);
        }
    }
}

sealed record ProfileMetrics(long Operations, double ElapsedMs, double ProcessCpuMs,
    long ThreadAllocatedBytes, long TotalAllocatedBytes, int[] Collections, double GcPauseMs);

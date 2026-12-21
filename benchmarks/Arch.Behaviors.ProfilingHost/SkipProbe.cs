using Arch.Behaviors;
using Arch.Behaviors.Benchmarks;
using Arch.Core;
using System.Diagnostics;
using System.Text.Json;
using Value = Arch.Behaviors.Benchmarks.Value;

// A diagnostic scene with ordinary component mismatch; no factory/provider failures.
static class SkipProbe {
    public static void Run(string[] args) {
        var output = args[Array.IndexOf(args, "--output") + 1];
        using var writer = new StreamWriter(output);
        writer.WriteLine(JsonSerializer.Serialize(new { kind = "skip-environment", runtime = Environment.Version.ToString(),
            processors = Environment.ProcessorCount, serverGc = System.Runtime.GCSettings.IsServerGC }));
        foreach (var (archetypes, entities) in new[] { (32, 128), (512, 1) }) {
            using var world = World.Create();
            ComponentType[] tags = [Component<Tag0>.ComponentType, Component<Tag1>.ComponentType,
                Component<Tag2>.ComponentType, Component<Tag3>.ComponentType, Component<Tag4>.ComponentType,
                Component<Tag5>.ComponentType, Component<Tag6>.ComponentType, Component<Tag7>.ComponentType,
                Component<Tag8>.ComponentType];
            for (var i = 0; i < archetypes; i++) {
                var components = new[] { Component<Value>.ComponentType, Component<Auxiliary>.ComponentType }
                    .Concat(tags.Where((_, bit) => (i & (1 << bit)) != 0)).ToArray();
                for (var j = 0; j < entities; j++) world.Create(components);
            }
            var factoryCalls = 0;
            var original = ProbeBehavior.Descriptor;
            using var runtime = new BehaviorRuntime(world, initialPoolSize: 0, descriptors: [original with {
                RequiredComponents = [.. original.RequiredComponents, RegisteredType.FromComponent<Tag0>()],
                Factory = binding => { factoryCalls++; return original.Factory(binding); }
            }]);
            var pools = world.Archetypes.AsSpan().ToArray().Select(a => { runtime.Prepare(a, 8); return runtime.GetPool(a); }).ToArray();
            var initialCalls = factoryCalls;
            var expansions = 0;
            runtime.PoolExhausted += _ => expansions++;
            var chunks = world.Archetypes.AsSpan().ToArray().Sum(a => a.ChunkCount);
            var selectedEntities = archetypes * entities / 2;
            BehaviorIterationReport? report = null;
            Action<IProbe> callback = static probe => probe.Touch();
            Action behavior = () => report = runtime.ForEach(callback);
            var query = new QueryDescription().WithAll<Value, Tag0>();
            var kernel = new SimpleArchQuery();
            Action arch = () => world.InlineQuery<SimpleArchQuery, Value>(in query, ref kernel);
            foreach (var (name, operation) in new[] { ("behavior", behavior), ("arch-inline", arch) }) {
                var warmup = Stopwatch.StartNew();
                while (warmup.ElapsedMilliseconds < 2000) operation();
                for (var sample = 0; sample < 5; sample++) {
                    long beforeSum = 0;
                    world.Query(in query, (ref Value value) => beforeSum += value.X);
                    const int iterations = 4096;
                    var beforePause = GC.GetTotalPauseDuration();
                    var beforeBytes = GC.GetAllocatedBytesForCurrentThread();
                    var start = Stopwatch.GetTimestamp();
                    for (var i = 0; i < iterations; i++) operation();
                    var elapsedNs = Stopwatch.GetElapsedTime(start).TotalNanoseconds;
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
                    var pauseMs = (GC.GetTotalPauseDuration() - beforePause).TotalMilliseconds;
                    long afterSum = 0;
                    world.Query(in query, (ref Value value) => afterSum += value.X);
                    if (afterSum - beforeSum != (long)selectedEntities * iterations || factoryCalls != initialCalls ||
                        expansions != 0 || runtime.ActiveLeaseCount != 0 || pools.Any(p => p.AvailableCount != 8))
                        throw new Exception("Skip probe changed business work, graph construction or borrow state.");
                    if (name == "behavior" && (report!.ProcessedEntityCount != selectedEntities ||
                        report.SkippedArchetypes.Count != archetypes / 2 ||
                        report.SkippedArchetypes.Any(s => s.Reason != BehaviorBorrowFailure.Missing)))
                        throw new Exception("Skip probe failed to report ordinary component mismatch.");
                    writer.WriteLine(JsonSerializer.Serialize(new { kind = "skip-result", name, archetypes,
                        entitiesPerArchetype = entities, selectedEntities, chunks, poolSize = 8, sample, iterations,
                        nsPerOperation = elapsedNs / iterations, bytesPerOperation = (double)bytes / iterations,
                        gcPauseMs = pauseMs, skippedArchetypes = name == "behavior" ? archetypes / 2 : 0,
                        factoryCalls = factoryCalls - initialCalls, expansions, validated = true }));
                }
            }
            var excluded = new QueryDescription().WithAll<Value>().WithNone<Tag0>();
            world.Query(in excluded, (ref Value value) => {
                if (value.X != 0) throw new Exception("Skip probe touched an excluded entity.");
            });
        }
    }
}

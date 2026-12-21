using Arch.Behaviors;
using Arch.Behaviors.Benchmarks;
using Arch.Core;
using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Value = Arch.Behaviors.Benchmarks.Value;

string Argument(string name, string fallback) {
    var index = Array.IndexOf(args, name);
    return index < 0 ? fallback : args[index + 1];
}
var suite = Argument("--suite", "all");
if (suite is not ("hot" or "cold" or "memory" or "warm" or "profile" or "all")) throw new ArgumentException("--suite hot|cold|memory|warm|profile|all");
var output = Argument("--output", "results.jsonl");
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
using var writer = new StreamWriter(output) { AutoFlush = true };
var benchmark = new Benchmark(writer, Argument("--filter", ""));
benchmark.Write(new {
    kind = "environment", utc = DateTimeOffset.UtcNow, commit = Command("git", "rev-parse", "HEAD"),
    dirty = Command("git", "status", "--porcelain"), sdk = Command("dotnet", "--version"),
    runtimeRef = Argument("--runtime-ref", "working-tree"),
    harnessRef = Argument("--harness-ref", "working-tree"),
    runtimeSourceHash = SourceHash("Arch.Behaviors"), generatorSourceHash = SourceHash("Arch.Behaviors.SourceGenerators"),
    harnessSourceHash = SourceHash("benchmarks/Arch.Behaviors.Benchmarks"),
    runtime = RuntimeInformation.FrameworkDescription, os = RuntimeInformation.OSDescription,
    cpu = File.Exists("/proc/cpuinfo") ? File.ReadLines("/proc/cpuinfo").FirstOrDefault(x => x.StartsWith("model name")) : RuntimeInformation.ProcessArchitecture.ToString(),
    processors = Environment.ProcessorCount, serverGc = GCSettings.IsServerGC,
    tieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") ?? "default",
    configuration =
#if DEBUG
    "Debug",
#else
    "Release",
#endif
    samples = Benchmark.Samples, minimumWarmupMilliseconds = Benchmark.MinimumWarmupMilliseconds, suite
});
if (suite == "profile") ProfilingScenarios.Run(Argument("--scenario", "behavior-composite"),
    Argument("--history", "isolated"), int.Parse(Argument("--duration-ms", "8000")),
    int.Parse(Argument("--warmup-ms", "4000")), int.Parse(Argument("--archetypes", "32")),
    int.Parse(Argument("--entities-per-archetype", "128")), int.Parse(Argument("--pool", "8")),
    int.Parse(Argument("--bindings", "1")), Argument("--gate", "") is { Length: > 0 } gate ? gate : null,
    benchmark.Write);
if (suite is "hot" or "warm" or "all") VerifyArchWork();
if (suite is "hot" or "all") Hot();
if (suite is "cold" or "all") Cold();
if (suite is "memory" or "all") Memory();
if (suite is "warm" or "all") WarmLoop();
Console.WriteLine($"Results: {Path.GetFullPath(output)}");

// All setup, prefill and verification stay outside the measured repeated traversal loop.
void WarmLoop() {
    const int archetypes = 32, entitiesPerArchetype = 128;
    foreach (var composite in new[] { false, true }) {
        foreach (var size in new[] { 1, 8, 128 }) {
            using var fixture = new Fixture(archetypes, entitiesPerArchetype, size, composite: composite, trackFactoryCalls: true);
            var pools = fixture.World.Archetypes.AsSpan().ToArray().Select(fixture.Runtime.GetPool).ToArray();
            var initialGraphs = pools.Select(pool => pool.AssemblyReports.Count).ToArray();
            if (pools.Any(pool => pool.AvailableCount != size) || initialGraphs.Any(count => count != size))
                throw new Exception("Warm loop requires completely prefilled idle graph buffers.");
            var factoryCalls = fixture.FactoryCalls;
            if (factoryCalls != initialGraphs.Sum() * (composite ? 4 : 1))
                throw new Exception("Factory accounting does not cover every prefilled implementation.");
            var providerCalls = fixture.Counters.ProviderCalls;
            var expansions = 0;
            fixture.Runtime.PoolExhausted += _ => expansions++;
            var before = fixture.Sum();
            long processed = 0, skipped = 0;
            Action<IProbe> callback = static probe => probe.Touch();
            var name = $"warm-loop/A={archetypes}/E={archetypes * entitiesPerArchetype}/P={size}/composite={composite}";
            var operations = benchmark.Measure(name, () => {
                var report = fixture.Runtime.ForEach(callback);
                processed += report.ProcessedEntityCount;
                skipped += report.SkippedArchetypes.Count;
            }, iterations: 4096, warmup: 512, minimumWarmupMilliseconds: 2000);
            fixture.VerifyDelta(before, operations, composite ? 7 : 1, composite);
            fixture.VerifyNoNewConstruction();
            if (processed != (long)operations * archetypes * entitiesPerArchetype || skipped != 0 ||
                expansions != 0 || fixture.FactoryCalls != factoryCalls || fixture.Runtime.ActiveLeaseCount != 0 ||
                pools.Where((pool, i) => pool.AvailableCount != size || pool.AssemblyReports.Count != initialGraphs[i]).Any())
                throw new Exception("Warm traversal changed buffers, graph count, borrow state or work.");
            benchmark.Write(new {
                kind = "warm-loop-validation", name, operations, processed, skipped, expansions,
                graphCountBefore = initialGraphs.Sum(), graphCountAfter = pools.Sum(pool => pool.AssemblyReports.Count),
                availableBefore = initialGraphs.Sum(), availableAfter = pools.Sum(pool => pool.AvailableCount),
                prefillFactoryCalls = factoryCalls, factoryCalls = fixture.FactoryCalls - factoryCalls,
                providerCalls = fixture.Counters.ProviderCalls - providerCalls,
                activeLeases = fixture.Runtime.ActiveLeaseCount
            });
            if (size == 8) MeasureArch(fixture, composite,
                $"A={archetypes}/E={archetypes * entitiesPerArchetype}", 4096, 512, 2000);

        }
    }
}

// Dependency acquisition is setup. Both query callbacks use the actual injected objects,
// retained under a live lease; no runtime/graph operation occurs inside the timed Arch loop.
void MeasureArch(Fixture fixture, bool composite, string label, int iterations, int warmup, int warmupMs = -1) {
    using var lease = fixture.Runtime.Borrow<IProbe>(fixture.Entity);
    var behavior = lease.GetBehavior<IProbe>();
    if (composite) {
        var kernel = ((CompositeBehavior)behavior).CreateArchQuery();
        var query = new QueryDescription().WithAll<Value, Auxiliary>();
        var before = fixture.Sum();
        var operations = benchmark.Measure($"arch/inline-equivalent/{label}/composite=True",
            () => fixture.World.InlineQuery<CompositeArchQuery, Value, Auxiliary>(in query, ref kernel),
            iterations, warmup, warmupMs);
        fixture.VerifyDelta(before, operations, fixture.ExpectedDelta, true);
        ForEach<Value, Auxiliary> callback = (ref Value value, ref Auxiliary auxiliary) => kernel.Update(ref value, ref auxiliary);
        before = fixture.Sum();
        operations = benchmark.Measure($"arch/query-equivalent/{label}/composite=True",
            () => fixture.World.Query(in query, callback), iterations, warmup, warmupMs);
        fixture.VerifyDelta(before, operations, fixture.ExpectedDelta, true);
    }
    else {
        var kernel = new SimpleArchQuery();
        var query = new QueryDescription().WithAll<Value>();
        var before = fixture.Sum();
        var operations = benchmark.Measure($"arch/inline-equivalent/{label}/composite=False",
            () => fixture.World.InlineQuery<SimpleArchQuery, Value>(in query, ref kernel),
            iterations, warmup, warmupMs);
        fixture.VerifyDelta(before, operations, 1, false);
        ForEach<Value> callback = static (ref Value value) => value.X++;
        before = fixture.Sum();
        operations = benchmark.Measure($"arch/query-equivalent/{label}/composite=False",
            () => fixture.World.Query(in query, callback), iterations, warmup, warmupMs);
        fixture.VerifyDelta(before, operations, 1, false);
    }
}

// Vary dependencies so a control that still writes a precomputed literal seven cannot pass.
void VerifyArchWork() {
    foreach (var (options, service, effects) in new[] { (2, 5, 0), (11, -2, 1), (-3, 8, 2) }) {
        using var fixture = new Fixture(3, 7, composite: true,
            optionDelta: options, serviceDelta: service, effectCount: effects);
        var expected = options + service + 1 + effects * 2;
        var before = fixture.Sum();
        var report = fixture.Runtime.ForEach<IProbe>(static probe => probe.Touch());
        if (report.ProcessedEntityCount != 21 || report.SkippedArchetypes.Count != 0)
            throw new Exception("Equivalent workload validation skipped entities.");
        fixture.VerifyDelta(before, 1, expected, true);
        fixture.VerifyUniform(expected, 1);
        using (var lease = fixture.Runtime.Borrow<IProbe>(fixture.Entity)) {
            var kernel = ((CompositeBehavior)lease.GetBehavior<IProbe>()).CreateArchQuery();
            var query = new QueryDescription().WithAll<Value, Auxiliary>();
            before = fixture.Sum();
            fixture.World.InlineQuery<CompositeArchQuery, Value, Auxiliary>(in query, ref kernel);
            fixture.VerifyDelta(before, 1, expected, true);
            fixture.VerifyUniform(expected * 2, 2);
            before = fixture.Sum();
            fixture.World.Query<Value, Auxiliary>(in query, kernel.Update);
            fixture.VerifyDelta(before, 1, expected, true);
            fixture.VerifyUniform(expected * 3, 3);
        }
        fixture.VerifyNoNewConstruction();
        benchmark.Write(new { kind = "equivalent-work-validation", options, service, effects,
            expectedDelta = expected, entities = 21, paths = new[] { "behavior", "arch-inline", "arch-query" } });
    }
}

void Hot() {
    foreach (var size in new[] { 1, 8, 128, 1024 }) {
        using var fixture = new Fixture(1, 1, size);
        benchmark.Measure($"borrow/ready/P={size}", () => {
            using var lease = fixture.Runtime.Borrow<IProbe>(fixture.Entity);
            lease.GetBehavior<IProbe>().Touch();
        });
        fixture.VerifyNoNewConstruction();
    }
    foreach (var count in new[] { 1, 32, 128, 512 }) {
        using var fixture = new Fixture(count, 1);
        benchmark.Measure($"borrow/untyped/A={count}", () => {
            using var lease = fixture.Runtime.Borrow(fixture.Entity);
            lease.GetBehavior<IProbe>().Touch();
        });
        benchmark.Measure($"borrow/typed/A={count}", () => {
            using var lease = fixture.Runtime.Borrow<IProbe>(fixture.Entity);
            lease.GetBehavior<IProbe>().Touch();
        });
        benchmark.Measure($"foreach/one-per-archetype/A={count}", () => {
            var report = fixture.Runtime.ForEach<IProbe>(static p => p.Touch());
            if (report.ProcessedEntityCount != count || report.SkippedArchetypes.Count != 0) throw new Exception("Incomplete traversal");
        }, 256, 256);
        fixture.VerifyNoNewConstruction();
    }
    foreach (var count in new[] { 1, 32, 128, 512 }) Traversal(count, 4096 / count, false, 1);
    foreach (var entities in new[] { 1, 32768 }) Traversal(1, entities, false, 1);
    foreach (var bindings in new[] { 4, 16 }) Traversal(32, 128, false, bindings);
    Traversal(32, 128, true, 1);
    foreach (var size in new[] { 8, 128, 1024 }) {
        // Returning the sole Ready graph makes it the last entry after the first successful borrow.
        // Measure that steady state; exact first-borrow head/middle/tail selection is tested separately.
        using var world = World.Create();
        var entity = world.Create(new Value());
        var counters = new Counters();
        var original = ProbeBehavior.Descriptor;
        var descriptor = original with { Factory = binding => {
            var index = counters.Created++;
            if (index != size / 2) throw new InvalidOperationException("Synthetic local failure");
            var behavior = (ProbeBehavior)original.Factory(binding); behavior.Counters = counters; return behavior;
        }};
        using var runtime = new BehaviorRuntime(world, descriptors: [descriptor], initialPoolSize: size);
        runtime.GetPool(world.GetArchetype(entity));
        benchmark.Measure($"borrow/mixed-single-ready-tail/P={size}", () => {
            using var lease = runtime.Borrow<IProbe>(entity); lease.GetBehavior<IProbe>().Touch();
        }, 10000);
        using (var active = runtime.Borrow<IProbe>(entity)) {
            benchmark.Measure($"borrow/busy/P={size}", () => {
                if (runtime.TryBorrow<IProbe>(entity, out var lease, out var reason) || reason != BehaviorBorrowFailure.Busy) throw new Exception("Expected Busy");
                lease.Dispose();
            }, 10000);
        }
        if (counters.Created != size) throw new Exception("Query retried a factory");
        runtime.Dispose();
        if (counters.Disposed != 1) throw new Exception("Healthy object cleanup mismatch");
    }
    {
        using var world = World.Create();
        var entity = world.Create(new Value());
        var calls = 0;
        using var runtime = new BehaviorRuntime(world, descriptors: [ProbeBehavior.Descriptor with {
            Factory = _ => { calls++; throw new InvalidOperationException("Synthetic failure"); }
        }], initialPoolSize: 128);
        runtime.GetPool(world.GetArchetype(entity));
        benchmark.Measure("borrow/unavailable/P=128", () => {
            if (runtime.TryBorrow<IProbe>(entity, out var lease, out var reason) || reason != BehaviorBorrowFailure.Unavailable) throw new Exception("Expected Unavailable");
            lease.Dispose();
        }, 10000);
        if (calls != 128) throw new Exception("Unavailable query retried a factory");
    }
}

void Traversal(int archetypes, int entities, bool composite, int bindings) {
    using var fixture = new Fixture(archetypes, entities, composite: composite, bindings: bindings);
    string archLabel = $"A={archetypes}/E={archetypes * entities}/B={bindings}";
    string label = $"{archLabel}/composite={composite}";
    var count = archetypes * entities;
    var delta = composite ? 7 : 1;
    var before = fixture.Sum();
    Action<IProbe> callback = static p => p.Touch();
    var operations = benchmark.Measure($"foreach/static/{label}", () => {
        var report = fixture.Runtime.ForEach(callback);
        if (report.ProcessedEntityCount != count || report.SkippedArchetypes.Count != 0) throw new Exception("Incomplete traversal");
    }, 64, 32);
    fixture.VerifyDelta(before, operations, delta, composite);
    before = fixture.Sum();
    long visits = 0;
    Action<IProbe> captured = p => { p.Touch(); visits++; };
    operations = benchmark.Measure($"foreach/captured-reused/{label}", () => fixture.Runtime.ForEach(captured), 64, 32);
    if (visits != (long)operations * count) throw new Exception("Captured callback count mismatch");
    fixture.VerifyDelta(before, operations, delta, composite);
    MeasureArch(fixture, composite, archLabel, 64, 32);
    fixture.VerifyNoNewConstruction();
}

void Cold() {
    foreach (var size in new[] { 0, 1, 8 }) {
        foreach (var mode in new[] { "explain", "getpool", "prepare", "prepare-async", "collection-first" }) {
            benchmark.Measure($"cold/{mode}/P={size}", () => {
                using var world = World.Create();
                var entity = world.Create(new Value());
                var counters = new Counters();
                using var runtime = new BehaviorRuntime(world, descriptors: [Fixture.Tracked(counters)], initialPoolSize: size);
                var archetype = world.GetArchetype(entity);
                switch (mode) {
                    case "explain": runtime.Explain(archetype); break;
                    case "getpool": runtime.GetPool(archetype); break;
                    case "prepare": runtime.Prepare(archetype, size); break;
                    case "prepare-async": runtime.PrepareAsync(archetype, size).GetAwaiter().GetResult(); break;
                    case "collection-first":
                        using (var lease = runtime.Borrow(entity)) if (lease.GetBehaviors<IProbe>().Count != 1) throw new Exception("Collection cache missing");
                        break;
                }
                runtime.Dispose();
                var expected = mode == "explain" ? 0 : mode == "collection-first" ? Math.Max(1, size) : size;
                if (counters.Created != expected || counters.Disposed != expected) throw new Exception("Cold lifecycle mismatch");
            }, 32, 8);
        }
        benchmark.Measure($"cold/async-only/P={size}", () => {
            using var world = World.Create();
            var entity = world.Create(new Value());
            var counters = new Counters();
            var original = AsyncBehavior.Descriptor;
            var runtime = new BehaviorRuntime(world, descriptors: [original with { Factory = binding => {
                counters.Created++;
                var behavior = (AsyncBehavior)original.Factory(binding); behavior.Counters = counters; return behavior;
            }}], initialPoolSize: 0);
            runtime.PrepareAsync(world.GetArchetype(entity), size).GetAwaiter().GetResult();
            runtime.DisposeAsync().GetAwaiter().GetResult();
            if (counters.Created != size || counters.Disposed != size) throw new Exception("Async cleanup mismatch");
        }, 32, 8);
        foreach (var improve in new[] { true, false }) {
            benchmark.Measure($"cold/repair/improve={improve}/P={size}", () => {
                using var world = World.Create();
                var entity = world.Create(new Value());
                var counters = new Counters();
                var failing = true;
                var original = Fixture.Tracked(counters);
                using var runtime = new BehaviorRuntime(world, descriptors: [original with { Factory = binding => {
                    if (failing) { counters.Created++; throw new InvalidOperationException("Synthetic failure"); }
                    return original.Factory(binding);
                }}], initialPoolSize: 0);
                var archetype = world.GetArchetype(entity);
                runtime.Prepare(archetype, size);
                failing = !improve;
                var report = runtime.RepairAsync(archetype).GetAwaiter().GetResult();
                if (report.ReplacedCount != (improve ? size : 0) || report.Attempts.Count != size) throw new Exception("Repair mismatch");
                runtime.Dispose();
                if (counters.Created != 2 * size || counters.Disposed != (improve ? size : 0)) throw new Exception("Repair lifecycle mismatch");
            }, 32, 8);
        }
    }
    // Rejected healthy candidate: recovering A would lose a previously ready B.
    benchmark.Measure("cold/repair/rejected-candidate", () => {
        using var world = World.Create();
        var entity = world.Create(new Value());
        var counters = new Counters();
        var first = true;
        var probe = Fixture.Tracked(counters);
        var leaf = LeafBehavior.Descriptor;
        using var runtime = new BehaviorRuntime(world, descriptors: [probe with { Factory = c => {
            if (first) { counters.Created++; throw new InvalidOperationException("first pass"); }
            return probe.Factory(c);
        }}, leaf with { Factory = c => first ? leaf.Factory(c) : throw new InvalidOperationException("second pass") }], initialPoolSize: 0);
        var archetype = world.GetArchetype(entity);
        runtime.Prepare(archetype, 1); first = false;
        var report = runtime.RepairAsync(archetype).GetAwaiter().GetResult();
        if (report.ReplacedCount != 0 || counters.Disposed != 1) throw new Exception("Rejected candidate not cleaned");
    }, 32, 8);
}

void Memory() {
    // Warm type registration and JIT before measuring retained heap differences.
    using (var warm = new Fixture(1, 1)) { }
    foreach (var size in new[] { 1, 8, 128 }) {
        using var world = World.Create();
        var entity = world.Create(new Value());
        var counters = new Counters();
        using var runtime = new BehaviorRuntime(world, descriptors: [Fixture.Tracked(counters)], initialPoolSize: 0);
        var archetype = world.GetArchetype(entity);
        runtime.Prepare(archetype, 0);
        var before = GC.GetTotalMemory(true);
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        runtime.Prepare(archetype, size);
        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        var retained = GC.GetTotalMemory(true) - before;
        var available = runtime.GetPool(archetype).AvailableCount;
        runtime.Dispose();
        var afterClose = GC.GetTotalMemory(true) - before;
        GC.KeepAlive(runtime);
        if (counters.Created != size || counters.Disposed != size) throw new Exception("Memory lifecycle mismatch");
        benchmark.Write(new { kind = "memory", name = "preparation", graphs = size, allocatedBytes = allocated,
            retainedBytes = retained, retainedBytesPerGraph = (double)retained / size, afterCloseBytes = afterClose,
            available, created = counters.Created, disposed = counters.Disposed });
    }
    {
        using var world = World.Create();
        var entity = world.Create(new Value());
        var counters = new Counters();
        using var runtime = new BehaviorRuntime(world, descriptors: [Fixture.Tracked(counters)], initialPoolSize: 1);
        runtime.GetPool(world.GetArchetype(entity));
        var before = GC.GetTotalMemory(true);
        BorrowDepth(runtime, entity, 128);
        var retained = GC.GetTotalMemory(true) - before;
        var available = runtime.GetPool(world.GetArchetype(entity)).AvailableCount;
        if (available != 128 || runtime.ActiveLeaseCount != 0) throw new Exception("Expansion mismatch");
        runtime.Dispose();
        if (counters.Disposed != 128) throw new Exception("Expanded objects not cleaned");
        benchmark.Write(new { kind = "memory", name = "peak-after-return", graphs = available,
            retainedBytes = retained, created = counters.Created, disposed = counters.Disposed });
    }
}
static void BorrowDepth(BehaviorRuntime runtime, Entity entity, int depth) {
    if (depth == 0) return;
    using var lease = runtime.Borrow(entity);
    BorrowDepth(runtime, entity, depth - 1);
}
static string SourceHash(string directory) {
    using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
        .Where(path => (path.EndsWith(".cs") || path.EndsWith(".csproj")) &&
            !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
        .Order(StringComparer.Ordinal)) {
        hash.AppendData(System.Text.Encoding.UTF8.GetBytes(path.Replace(Path.DirectorySeparatorChar, '/')));
        hash.AppendData(File.ReadAllBytes(path));
    }
    return Convert.ToHexString(hash.GetHashAndReset());
}
static string Command(string command, params string[] arguments) {
    var info = new ProcessStartInfo(command) { RedirectStandardOutput = true, RedirectStandardError = true };
    // Metadata subprocesses must not inherit the target's diagnostic startup suspension or JIT output file.
    foreach (var name in new[] { "DOTNET_DiagnosticPorts", "DOTNET_DefaultDiagnosticPortSuspend",
        "DOTNET_JitDisasm", "DOTNET_JitStdOutFile", "DOTNET_PerfMapEnabled" }) info.Environment.Remove(name);
    info.Environment["DOTNET_EnableDiagnostics"] = "0";
    foreach (var argument in arguments) info.ArgumentList.Add(argument);
    using var process = Process.Start(info)!;
    var result = process.StandardOutput.ReadToEnd().Trim(); process.WaitForExit();
    return process.ExitCode == 0 ? result : "unavailable";
}

sealed class Benchmark(StreamWriter output, string filter) {
    public const int Samples = 5;
    public static int MinimumWarmupMilliseconds => Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") == "0" ? 0 : 250;
    public void Write(object value) => output.WriteLine(JsonSerializer.Serialize(value));
    public int Measure(string name, Action operation, int iterations = 50000, int warmup = 2048, int minimumWarmupMilliseconds = -1) {
        if (!name.Contains(filter, StringComparison.OrdinalIgnoreCase)) return 0;
        var requiredWarmupMilliseconds = minimumWarmupMilliseconds < 0 ? MinimumWarmupMilliseconds : minimumWarmupMilliseconds;
        var warmupStart = Stopwatch.GetTimestamp();
        for (var i = 0; i < warmup; i++) operation();
        var completedWarmup = warmup;
        while (Stopwatch.GetElapsedTime(warmupStart).TotalMilliseconds < requiredWarmupMilliseconds) {
            for (var i = 0; i < 256; i++) operation();
            completedWarmup += 256;
        }
        var samples = new double[Samples];
        var allocations = new double[Samples];
        for (var sample = 0; sample < Samples; sample++) {
            var allocated = GC.GetAllocatedBytesForCurrentThread();
            var start = Stopwatch.GetTimestamp();
            for (var i = 0; i < iterations; i++) operation();
            samples[sample] = Stopwatch.GetElapsedTime(start).TotalNanoseconds / iterations;
            allocations[sample] = (double)(GC.GetAllocatedBytesForCurrentThread() - allocated) / iterations;
        }
        var sorted = samples.Order().ToArray();
        Write(new { kind = "timing", name, iterations, warmup = completedWarmup, minimumWarmupIterations = warmup, minimumWarmupMilliseconds = requiredWarmupMilliseconds, medianNs = sorted[Samples / 2], minNs = sorted[0], maxNs = sorted[^1], bytesPerOperation = allocations.Average(), samplesNs = samples, samplesBytes = allocations });
        Console.WriteLine($"{name}: {sorted[Samples / 2]:F1} ns; {allocations.Average():F1} B/op");
        return completedWarmup + Samples * iterations;
    }
}

sealed class Fixture : IDisposable {
    private readonly int _entities;
    private readonly int _created;
    private readonly int _providerCalls;
    public World World { get; } = World.Create();
    public BehaviorRuntime Runtime { get; }
    public Entity Entity { get; }
    public Counters Counters { get; } = new();
    public int FactoryCalls { get; private set; }
    public int ExpectedDelta { get; }
    private static readonly ComponentType[] Tags = [Component<Tag0>.ComponentType, Component<Tag1>.ComponentType, Component<Tag2>.ComponentType, Component<Tag3>.ComponentType, Component<Tag4>.ComponentType, Component<Tag5>.ComponentType, Component<Tag6>.ComponentType, Component<Tag7>.ComponentType, Component<Tag8>.ComponentType];
    private static readonly BehaviorDescriptor[] Bindings = [
        Binding1Behavior.Descriptor,
        Binding2Behavior.Descriptor,
        Binding3Behavior.Descriptor,
        Binding4Behavior.Descriptor,
        Binding5Behavior.Descriptor,
        Binding6Behavior.Descriptor,
        Binding7Behavior.Descriptor,
        Binding8Behavior.Descriptor,
        Binding9Behavior.Descriptor,
        Binding10Behavior.Descriptor,
        Binding11Behavior.Descriptor,
        Binding12Behavior.Descriptor,
        Binding13Behavior.Descriptor,
        Binding14Behavior.Descriptor,
        Binding15Behavior.Descriptor
    ];
    public Fixture(int archetypes, int entities, int pool = 1, bool composite = false, int bindings = 1, bool trackFactoryCalls = false, int optionDelta = 1, int serviceDelta = 1, int effectCount = 2) {
        _entities = archetypes * entities;
        ExpectedDelta = composite ? optionDelta + serviceDelta + 1 + 2 * effectCount : 1;
        for (var i = 0; i < archetypes; i++) {
            var components = new[] { Component<Value>.ComponentType, Component<Auxiliary>.ComponentType }
                .Concat(Tags.Where((_, bit) => (i & (1 << bit)) != 0)).ToArray();
            for (var j = 0; j < entities; j++) Entity = World.Create(components);
        }
        BehaviorDescriptor[] descriptors = composite
            ? [CompositeBehavior.Descriptor, LeafBehavior.Descriptor,
                .. new[] { FirstEffectBehavior.Descriptor, SecondEffectBehavior.Descriptor }.Take(effectCount)]
            : [Tracked(Counters), .. Bindings.Take(bindings - 1)];
        if (trackFactoryCalls) descriptors = descriptors.Select(descriptor => descriptor with {
            Factory = binding => { FactoryCalls++; return descriptor.Factory(binding); }
        }).ToArray();
        Runtime = new BehaviorRuntime(World, descriptors: descriptors, initialPoolSize: 0,
            resources: new Dictionary<Type, object> { [typeof(Options)] = new Options { Delta = optionDelta } }, services: new Provider(Counters, serviceDelta));
        foreach (var archetype in World.Archetypes.AsSpan()) Runtime.Prepare(archetype, pool);
        _created = Counters.Created; _providerCalls = Counters.ProviderCalls;
    }
    public static BehaviorDescriptor Tracked(Counters counters) {
        var original = ProbeBehavior.Descriptor;
        return original with { Factory = binding => {
            counters.Created++;
            var behavior = (ProbeBehavior)original.Factory(binding); behavior.Counters = counters; return behavior;
        }};
    }
    public (long Value, long Auxiliary) Sum() {
        long value = 0, auxiliary = 0;
        var query = new QueryDescription().WithAll<Value, Auxiliary>();
        World.Query(in query, (ref Value v, ref Auxiliary a) => { value += v.X; auxiliary += a.X; });
        return (value, auxiliary);
    }
    public void VerifyDelta((long Value, long Auxiliary) before, int operations, int delta, bool composite) {
        var after = Sum();
        if (after.Value - before.Value != (long)operations * _entities * delta ||
            after.Auxiliary - before.Auxiliary != (composite ? (long)operations * _entities : 0)) throw new Exception("Business writes differ from baseline");
    }
    public void VerifyUniform(int expectedValue, int expectedAuxiliary) {
        var query = new QueryDescription().WithAll<Value, Auxiliary>();
        World.Query(in query, (ref Value value, ref Auxiliary auxiliary) => {
            if (value.X != expectedValue || auxiliary.X != expectedAuxiliary)
                throw new Exception("Equivalent workload produced a different per-entity result.");
        });
    }
    public void VerifyNoNewConstruction() {
        if (Counters.Created != _created || Counters.ProviderCalls != _providerCalls) throw new Exception("Hot path invoked factory/provider");
    }
    public void Dispose() {
        Runtime.Dispose();
        if (Counters.Created != Counters.Disposed) throw new Exception("Fixture cleanup mismatch");
        World.Dispose();
    }
}

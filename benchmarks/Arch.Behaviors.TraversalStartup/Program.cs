using Arch.Behaviors;
using Arch.Behaviors.Benchmarks;
using Arch.Core;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Value = Arch.Behaviors.Benchmarks.Value;

string Argument(string name, string fallback) {
    var index = Array.IndexOf(args, name);
    return index < 0 ? fallback : args[index + 1];
}
var count = int.Parse(Argument("--archetypes", "1"));
if (count is < 1 or > 512) throw new ArgumentOutOfRangeException(nameof(count));
var result = Observe(count);
// Observe has returned: its World/Runtime/report locals cannot keep these objects alive.
GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
var survivingArchetypes = result.WeakReferences.Count(reference => reference.TryGetTarget(out _));
var output = new {
    kind = "cold-traversal", archetypes = count,
    runtimeRef = Argument("--runtime-ref", "working-tree"),
    runtime = RuntimeInformation.FrameworkDescription, os = RuntimeInformation.OSDescription,
    tieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") ?? "default",
    probeSourceHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes("benchmarks/Arch.Behaviors.TraversalStartup/Program.cs"))),
    result.FirstNs, result.FirstAllocatedBytes, result.FirstRetainedBytes,
    result.SecondNs, result.SecondAllocatedBytes, result.SecondRetainedBytes,
    result.Created, result.Disposed, survivingArchetypes
};
File.WriteAllText(Argument("--output", "cold-traversal.json"), JsonSerializer.Serialize(output) + "\n");
Console.WriteLine(JsonSerializer.Serialize(output));

[MethodImpl(MethodImplOptions.NoInlining)]
static Observation Observe(int count) {
    using var world = World.Create();
    ComponentType[] tags = [Component<Tag0>.ComponentType, Component<Tag1>.ComponentType,
        Component<Tag2>.ComponentType, Component<Tag3>.ComponentType, Component<Tag4>.ComponentType,
        Component<Tag5>.ComponentType, Component<Tag6>.ComponentType, Component<Tag7>.ComponentType,
        Component<Tag8>.ComponentType];
    for (var i = 0; i < count; i++)
        world.Create(new[] { Component<Value>.ComponentType }.Concat(tags.Where((_, bit) => (i & (1 << bit)) != 0)).ToArray());
    var counters = new Counters();
    var descriptor = ProbeBehavior.Descriptor;
    using var runtime = new BehaviorRuntime(world, descriptors: [descriptor with { Factory = binding => {
        counters.Created++;
        var behavior = (ProbeBehavior)descriptor.Factory(binding); behavior.Counters = counters; return behavior;
    }}], initialPoolSize: 0);
    var references = new WeakReference<Archetype>[count];
    var index = 0;
    foreach (var archetype in world.Archetypes.AsSpan()) {
        references[index++] = new WeakReference<Archetype>(archetype);
        runtime.Prepare(archetype, 1);
    }
    // Allocate the caller's delegate before measuring the library operation.
    Action<IProbe> callback = static value => value.Touch();
    var heapBefore = GC.GetTotalMemory(true);
    var first = Measure(runtime, callback);
    var heapAfterFirst = GC.GetTotalMemory(true);
    var second = Measure(runtime, callback);
    var heapAfterSecond = GC.GetTotalMemory(true);
    if (first.Report.ProcessedEntityCount != count || second.Report.ProcessedEntityCount != count ||
        first.Report.SkippedArchetypes.Count != 0 || second.Report.SkippedArchetypes.Count != 0 ||
        runtime.ActiveLeaseCount != 0 || counters.Created != count) throw new Exception("Cold traversal changed work or lifecycle");
    var query = new QueryDescription().WithAll<Value>();
    world.Query(in query, (ref Value value) => { if (value.X != 2) throw new Exception("Cold traversal business write mismatch"); });
    GC.KeepAlive(first.Report); GC.KeepAlive(second.Report);
    runtime.Dispose();
    if (counters.Disposed != count) throw new Exception("Cold traversal cleanup mismatch");
    return new Observation(first.Nanoseconds, first.AllocatedBytes, heapAfterFirst - heapBefore,
        second.Nanoseconds, second.AllocatedBytes, heapAfterSecond - heapAfterFirst,
        counters.Created, counters.Disposed, references);
}

static (BehaviorIterationReport Report, double Nanoseconds, long AllocatedBytes) Measure(BehaviorRuntime runtime, Action<IProbe> callback) {
    var before = GC.GetAllocatedBytesForCurrentThread();
    var start = Stopwatch.GetTimestamp();
    var report = runtime.ForEach(callback);
    var nanoseconds = Stopwatch.GetElapsedTime(start).TotalNanoseconds;
    return (report, nanoseconds, GC.GetAllocatedBytesForCurrentThread() - before);
}

sealed record Observation(double FirstNs, long FirstAllocatedBytes, long FirstRetainedBytes,
    double SecondNs, long SecondAllocatedBytes, long SecondRetainedBytes,
    int Created, int Disposed, WeakReference<Archetype>[] WeakReferences);

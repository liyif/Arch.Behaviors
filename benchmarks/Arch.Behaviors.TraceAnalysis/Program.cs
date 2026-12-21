using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Etlx;
using System.Text.Json;

var path = args[0];
var etlx = TraceLog.CreateFromEventPipeDataFile(path);
using var log = new TraceLog(etlx);
double start = 0, end = double.MaxValue;
int thread = 0;
var phases = new List<object>();
foreach (var e in log.Events) {
    if (e.ProviderName != "Arch-Behaviors-Profiling") continue;
    var phase = Convert.ToString(e.PayloadByName("phase"));
    phases.Add(new { phase, e.TimeStampRelativeMSec, e.ThreadID });
    if (phase == "measurement-start") { start = e.TimeStampRelativeMSec; thread = e.ThreadID; }
    if (phase == "measurement-end") end = e.TimeStampRelativeMSec;
}
if (thread == 0 || end == double.MaxValue) throw new Exception("Missing measurement phase bounds.");
var exclusive = new Dictionary<string, int>();
var inclusive = new Dictionary<string, int>();
var stacks = new Dictionary<string, int>();
var allocations = new Dictionary<string, (long Bytes, int Samples)>();
var eventCounts = new Dictionary<string, int>();
int samples = 0, unresolved = 0;
foreach (var e in log.Events) {
    if (e.TimeStampRelativeMSec < start || e.TimeStampRelativeMSec > end) continue;
    var key = e.ProviderName + "/" + e.EventName;
    eventCounts[key] = eventCounts.GetValueOrDefault(key) + 1;
    if (e.EventName.Contains("AllocationTick")) {
        var type = Convert.ToString(e.PayloadByName("TypeName")) ?? "unknown";
        var amount = Convert.ToInt64(e.PayloadByName("AllocationAmount64") ?? e.PayloadByName("AllocationAmount") ?? 0);
        var old = allocations.GetValueOrDefault(type);
        allocations[type] = (old.Bytes + amount, old.Samples + 1);
    }
    if (!e.ProviderName.Contains("SampleProfiler") || e.ThreadID != thread) continue;
    var frames = new List<string>();
    for (var f = e.CallStack(); f is not null; f = f.Caller) {
        var name = f.CodeAddress.FullMethodName;
        if (string.IsNullOrEmpty(name)) name = f.CodeAddress.ModuleName + "!0x" + f.CodeAddress.Address.ToString("x");
        frames.Add(name);
    }
    if (frames.Count == 0) { unresolved++; continue; }
    samples++;
    exclusive[frames[0]] = exclusive.GetValueOrDefault(frames[0]) + 1;
    foreach (var name in frames.Distinct()) inclusive[name] = inclusive.GetValueOrDefault(name) + 1;
    var stack = string.Join(';', frames.AsEnumerable().Reverse());
    stacks[stack] = stacks.GetValueOrDefault(stack) + 1;
}
object[] Top(Dictionary<string,int> d) => d.OrderByDescending(x => x.Value).Take(40)
    .Select(x => (object)new { method = x.Key, samples = x.Value, percent = samples == 0 ? 0 : 100.0 * x.Value / samples }).ToArray();
var result = new { startMs = start, endMs = end, thread, samples, unresolved, phases,
    exclusive = Top(exclusive), inclusive = Top(inclusive),
    allocationSamples = allocations.OrderByDescending(x => x.Value.Bytes).Take(30)
        .Select(x => new { type = x.Key, estimatedBytes = x.Value.Bytes, samples = x.Value.Samples }), eventCounts };
File.WriteAllText(args[1], JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
File.WriteAllLines(args[1] + ".folded", stacks.Select(x => x.Key + " " + x.Value));
Console.WriteLine(JsonSerializer.Serialize(new { samples, unresolved, start, end, top = Top(exclusive).Take(10) }));

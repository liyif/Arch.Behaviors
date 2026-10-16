namespace Arch.Behaviors.Sample;

internal static class SampleOutput {
    public static void Title(string name, string description) => Console.WriteLine($"\n=== {name}: {description} ===");

    // Keep expected outcomes executable: a misleading sample should fail, not just print success.
    public static void Verify(bool condition, string description) {
        if (!condition) throw new InvalidOperationException($"Sample expectation failed: {description}");
        Console.WriteLine($"  [ok] {description}");
    }

    public static void Assembly(BehaviorAssemblyReport report) {
        Console.WriteLine($"  Graph: {report.Health}, {report.ReadyImplementations.Count} ready implementations");
        foreach (var issue in report.Issues) {
            var field = issue.FieldName is null ? "" : $".{issue.FieldName}";
            var cause = issue.Error?.GetBaseException().Message ?? issue.ProviderType?.Name ?? issue.DependencyType?.Name;
            Console.WriteLine($"    {issue.Kind}: {issue.ImplementationType.Name}{field} [{issue.Phase}] {cause}");
        }
    }

    public static void Iteration(string name, BehaviorIterationReport report) {
        Console.WriteLine($"  {name}: {report.ProcessedEntityCount} entities processed");
        foreach (var group in report.SkippedArchetypes.GroupBy(x => x.Reason))
            Console.WriteLine($"    {group.Count()} archetype(s) skipped: {group.Key}");
    }
}

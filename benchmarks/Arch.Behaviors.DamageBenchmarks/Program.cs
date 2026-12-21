using Arch.Behaviors.DamageBenchmarks;
using BenchmarkDotNet.Running;

if (args is ["--verify"]) {
    Verification.All();
    return;
}

var startup = args.Contains("--startup");
args = args.Where(arg => arg != "--startup").ToArray();
var summaries = BenchmarkSwitcher.FromTypes([startup ? typeof(StartupBenchmarks) : typeof(DamageBenchmarks)])
    .Run(args.Length == 0 ? ["--filter", "*"] : args).ToArray();
if (summaries.Any(s => s.HasCriticalValidationErrors || s.Reports.Any(r => !r.Success)))
    Environment.ExitCode = 1;

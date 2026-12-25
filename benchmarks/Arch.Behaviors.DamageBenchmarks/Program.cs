using Arch.Behaviors.DamageBenchmarks;
using BenchmarkDotNet.Running;

if (args is ["--verify"]) {
    Verification.All();
    return;
}

var suite = args.Contains("--dispatch") ? typeof(DispatchBenchmarks)
    : args.Contains("--specialization") ? typeof(SpecializationBenchmarks)
    : args.Contains("--startup") ? typeof(StartupBenchmarks) : typeof(DamageBenchmarks);
args = args.Where(arg => arg is not "--startup" and not "--specialization" and not "--dispatch").ToArray();
var summaries = BenchmarkSwitcher.FromTypes([suite])
    .Run(args.Length == 0 ? ["--filter", "*"] : args).ToArray();
if (summaries.Any(s => s.HasCriticalValidationErrors || s.Reports.Any(r => !r.Success)))
    Environment.ExitCode = 1;

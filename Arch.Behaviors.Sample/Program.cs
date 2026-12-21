using Arch.Behaviors.Sample.Gameplay;

namespace Arch.Behaviors.Sample;

internal static class Program {
    private static readonly (string Name, string Description, Func<Task> Run)[] Scenarios = [
        ("gameplay", "Components, One/Many, priority, exclusions and status traversal", () => { GameplayDemo.Run(); return Task.CompletedTask; }),
        ("services", "Templates, resources, scoped services and entity/graph state", () => { ServiceInjectionDemo.Run(); return Task.CompletedTask; }),
        ("groups", "Typed runtimes, shared World and ordered scoped disposal", BehaviorGroupsDemo.RunAsync),
        ("resilience", "Strong/weak dependencies, diagnostics, frozen selection and repair", DegradationDemo.RunAsync),
        ("async", "Async-only preparation, capability borrowing and cleanup", AsyncLifetimeDemo.RunAsync)
    ];

    private static async Task<int> Main(string[] args) {
        if (args.Length == 1 && args[0] is "--help" or "-h" or "--list") {
            PrintUsage();
            return 0;
        }
        var name = args.Length == 0 ? "all" : args[0];
        if (args.Length > 1 || (name != "all" && !Scenarios.Any(x => x.Name == name))) {
            Console.Error.WriteLine("Unknown scenario or too many arguments.");
            PrintUsage();
            return 2;
        }
        foreach (var scenario in Scenarios.Where(x => name == "all" || x.Name == name)) {
            SampleOutput.Title(scenario.Name, scenario.Description);
            await scenario.Run();
        }
        Console.WriteLine("\nAll selected scenarios passed.");
        return 0;
    }

    private static void PrintUsage() {
        Console.WriteLine("dotnet run --project Arch.Behaviors.Sample -- [all|gameplay|services|groups|resilience|async]");
        Console.WriteLine("No arguments runs every scenario. --list/--help shows this guide.");
        foreach (var scenario in Scenarios) Console.WriteLine($"  {scenario.Name,-12} {scenario.Description}");
    }
}

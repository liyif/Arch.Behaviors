# Arch.Behaviors.SourceGenerators

Roslyn incremental generator for Arch.Behaviors behavior implementations. The runtime package includes this analyzer; the standalone package is available for consumers that supply the runtime separately.

BehaviorGenerator discovers Arch.Behaviors.Attributes.BehaviorAttribute. BehaviorModelExtractor validates declarations and builds value-equatable models. The emitters generate ComponentRef bindings, collaborator/resource injection, templates for inheritable classes and descriptors for concrete implementations. Automatic registration applies only to non-generic concrete classes.

From the repository root:

```bash
dotnet build Arch.Behaviors.SourceGenerators/Arch.Behaviors.SourceGenerators.csproj
dotnet test Arch.Behaviors.Tests/Arch.Behaviors.Tests.csproj
dotnet run --project Arch.Behaviors.Sample/Arch.Behaviors.Sample.csproj
```

The tests and sample load the generator through analyzer-style ProjectReferences. Their obj directories contain generated source for inspection. Consumer overrides are protected; same-assembly overrides are protected internal.

Keep WellKnownSymbols, GeneratedTypeNames and the runtime declarations aligned. ARCHBEHAVIOR001–017 are the current diagnostic IDs. AnalyzerReleases.Shipped.md preserves previous identities; AnalyzerReleases.Unshipped.md records the naming transition. The root README documents usage and current runtime limitations.

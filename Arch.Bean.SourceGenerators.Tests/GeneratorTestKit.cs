using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Arch.Bean;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Arch.Bean.SourceGenerators.Tests;

/// <summary>
/// Builds a C# compilation pre-populated with the references the [Bean] model extractor needs
/// (the Arch + Arch.Bean assemblies plus the runtime framework) and runs the
/// <see cref="BeanGenerator"/> incremental generator over user-supplied source.
/// </summary>
internal static class GeneratorTestKit {
    private static readonly CSharpParseOptions ParseOptions =
        new CSharpParseOptions(LanguageVersion.Latest, DocumentationMode.None);

    private static MetadataReference[]? _references;
    private static readonly object _referencesLock = new();

    static GeneratorTestKit() {
        // Force-load assembly references used by the model extractor so that they appear in the
        // AppDomain.GetAssemblies() walk that ResolveReferences uses below.
        RuntimeHelpers.RunClassConstructor(typeof(IBean).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(global::Arch.Core.World).TypeHandle);
    }

    /// <summary>
    /// Builds a compilation + run result for the supplied source. Returns the compilation
    /// and a list of generator-emitted diagnostics (the compiler's diagnostics are also
    /// exposed on the compilation, but the generator's own diagnostics are what callers
    /// care about for the ARCHBEAN ids).
    /// </summary>
    public static async Task<GeneratorRunResult> RunAsync((string HintName, string Source)[] sources) {
        var references = ResolveReferences();
        var syntaxTrees = sources
            .Select(s => CSharpSyntaxTree.ParseText(SourceText.From(s.Source), ParseOptions, s.HintName));
        var compilation = CSharpCompilation.Create(
            "Arch.Bean.GeneratorTests",
            syntaxTrees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        // CSharpGeneratorDriver.Create(IIncrementalGenerator[]) is a params overload; tuning
        // parse options needs a second call via WithUpdatedParseOptions.
        var driver = CSharpGeneratorDriver.Create(new BeanGenerator())
            .WithUpdatedParseOptions(ParseOptions);
        var runDriver = driver.RunGenerators(compilation);
        var runResult = runDriver.GetRunResult();
        return await Task.FromResult(new GeneratorRunResult(compilation, runResult));
    }

    public static Task<GeneratorRunResult> RunAsync(string source, string hintName = "Test.cs") =>
        RunAsync(new[] { (hintName, source) });

    private static MetadataReference[] ResolveReferences() {
        lock (_referencesLock) {
            if (_references is not null) return _references;

            var byName = new Dictionary<string, Assembly>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) {
                if (asm.IsDynamic) continue;
                if (string.IsNullOrEmpty(asm.Location)) continue;
                if (byName.ContainsKey(asm.GetName().Name!)) continue;
                byName[asm.GetName().Name!] = asm;
            }

            var needed = new[] {
                "System.Private.CoreLib",
                "System.Runtime",
                "System.Console",
                "System.Linq",
                "System.Collections",
                "System.Threading",
                "Arch",
                "Arch.LowLevel",
                "Arch.Bean",
            };
            var knownFrameworks = new[] {
                "mscorlib",
                "netstandard",
                "System.Memory",
                "System.Numerics.Vectors",
                "System.Runtime",
                "System.Runtime.Extensions",
                "System.Text.RegularExpressions",
            };

            var refs = new HashSet<MetadataReference>(MetadataReferenceComparer.Instance);
            foreach (var name in needed.Concat(knownFrameworks).Distinct()) {
                if (byName.TryGetValue(name, out var asm))
                    refs.Add(MetadataReference.CreateFromFile(asm.Location));
            }

            _references = refs.ToArray();
            return _references;
        }
    }

    private sealed class MetadataReferenceComparer : IEqualityComparer<MetadataReference> {
        public static readonly MetadataReferenceComparer Instance = new();
        public bool Equals(MetadataReference? x, MetadataReference? y) =>
            x?.Equals(y) ?? (y is null);
        public int GetHashCode(MetadataReference obj) => obj.GetHashCode();
    }
}

/// <summary>Result of a generator run: the compilation + the Roslyn run result.</summary>
internal sealed class GeneratorRunResult {
    public GeneratorRunResult(Compilation compilation, GeneratorDriverRunResult driverResult) {
        Compilation = compilation;
        DriverResult = driverResult;
    }

    public Compilation Compilation { get; }
    public GeneratorDriverRunResult DriverResult { get; }

    /// <summary>Diagnostics reported by the source generator (excluding compiler diagnostics).</summary>
    public IReadOnlyList<Diagnostic> GeneratorDiagnostics => DriverResult.Diagnostics;

    /// <summary>The ids (e.g. "ARCHBEAN001") of all generator diagnostics, in declaration order.</summary>
    public IEnumerable<string> GeneratorDiagnosticIds => GeneratorDiagnostics
        .Where(d => d.Id.StartsWith("ARCHBEAN"))
        .OrderBy(d => d.Location.GetLineSpan().StartLinePosition.Line)
        .ThenBy(d => d.Id)
        .Select(d => d.Id);

    /// <summary>Diagnostic messages paired with their ids, for assertions on the rendered message.</summary>
    public IEnumerable<(string Id, string Message)> GeneratorDiagnosticMessages => GeneratorDiagnostics
        .Where(d => d.Id.StartsWith("ARCHBEAN"))
        .Select(d => (d.Id, d.GetMessage()));

    /// <summary>The full text of the generated source with the given hint name, or null if missing.</summary>
    public string? GeneratedSource(string hintName) {
        foreach (var r in DriverResult.Results) {
            foreach (var g in r.GeneratedSources) {
                if (g.HintName == hintName)
                    return g.SourceText.ToString();
            }
        }
        return null;
    }
}
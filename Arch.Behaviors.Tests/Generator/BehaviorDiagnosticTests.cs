extern alias GeneratorAssembly;

#region

using GeneratorAssembly::Arch.Behaviors.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Generator;

public class BehaviorDiagnosticTests {
    [Theory]
    [InlineData("[FromService] static object x;", "ARCHBEHAVIOR008")]
    [InlineData("[FromService] readonly object x;", "ARCHBEHAVIOR008")]
    [InlineData("[FromResource] const string x = \"a\";", "ARCHBEHAVIOR008")]
    [InlineData("[FromService, FromResource] object x;", "ARCHBEHAVIOR009")]
    [InlineData("[FromBehavior] IBehavior x;", "ARCHBEHAVIOR006")]
    [InlineData("[FromBehavior] Probe x;", "ARCHBEHAVIOR006")]
    [InlineData("[FromBehavior] System.Collections.Generic.IReadOnlyList<IProbe?> x;", "ARCHBEHAVIOR006")]
    [InlineData("[FromBehavior] IProbe?[] x;", "ARCHBEHAVIOR006")]
    [InlineData("[FromBehavior] IProbe[,] x;", "ARCHBEHAVIOR006")]
    [InlineData("[FromComponent] ComponentRef<int>? x;", "ARCHBEHAVIOR005")]
    [InlineData("[FromService] IProbe x;", "ARCHBEHAVIOR011")]
    [InlineData("[FromResource] Probe x;", "ARCHBEHAVIOR011")]
    [InlineData("public Probe(BehaviorBindingContext ctx) : base(ctx) {}", "ARCHBEHAVIOR012")]
    public void Unsupported_fields_or_reserved_constructor_produce_specific_diagnostics(string member, string id) {
        Diagnostics("[Behavior] public partial class Probe : BehaviorBase, IProbe { " + member + " }")
            .Should().Contain(x => x.Id == id);
    }

    [Theory]
    [InlineData("[Behavior] public partial class Probe<T> : BehaviorBase, IProbe {}", "ARCHBEHAVIOR010")]
    [InlineData("public class Outer { [Behavior] public partial class Probe : BehaviorBase, IProbe {} }", "ARCHBEHAVIOR010")]
    [InlineData("[Behavior, RequiresComponent(typeof(int)), ExcludesComponent(typeof(int))] public partial class Probe : BehaviorBase, IProbe {}", "ARCHBEHAVIOR013")]
    [InlineData("[Behavior, ExcludesComponent(typeof(int))] public partial class Probe : BehaviorBase, IProbe { [FromComponent] ComponentRef<int> value; }", "ARCHBEHAVIOR013")]
    public void Unsupported_declarations_produce_specific_diagnostics(string source, string id) =>
        Diagnostics(source).Should().Contain(x => x.Id == id);

    [Fact]
    public void A_ref_binding_constructor_does_not_conflict_with_the_generated_value_constructor() =>
        Diagnostics("[Behavior] public partial class Probe : BehaviorBase, IProbe { public Probe(ref BehaviorBindingContext ctx) : base(ctx) {} }")
            .Should().NotContain(x => x.Id == "ARCHBEHAVIOR012");

    private static IEnumerable<Diagnostic> Diagnostics(string declaration) {
        var source = "#nullable enable\nusing Arch.Behaviors; using Arch.Behaviors.Attributes; public interface IProbe : IBehavior {} " + declaration;
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path)).Cast<MetadataReference>().ToList();
        references.Add(MetadataReference.CreateFromFile(typeof(BehaviorBase).Assembly.Location));
        references.Add(MetadataReference.CreateFromFile(typeof(Arch.Core.World).Assembly.Location));
        var compilation = CSharpCompilation.Create("DiagnosticProbe", [CSharpSyntaxTree.ParseText(source)], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new BehaviorGenerator());
        driver = driver.RunGenerators(compilation);
        return driver.GetRunResult().Diagnostics;
    }
}

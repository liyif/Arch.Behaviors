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
    [InlineData("[FromBehavior(RequireAll = true)] IProbe x;", "ARCHBEHAVIOR015")]
    [InlineData("[FromBehavior(RequireAll = true)] IProbe? x;", "ARCHBEHAVIOR015")]
    [InlineData("[FromBehavior] IBehaviorInstance x;", "ARCHBEHAVIOR006")]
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
        Diagnostics("[Behavior] public sealed partial class Probe : BehaviorBase, IProbe { " + member + " }")
            .Should().Contain(x => x.Id == id);
    }

    [Theory]
    [InlineData("[Behavior] partial struct A : IProbe, System.IDisposable { public void Dispose() {} }", "ARCHBEHAVIOR018")]
    [InlineData("[Behavior] partial struct A : IProbe, System.IAsyncDisposable { public System.Threading.Tasks.ValueTask DisposeAsync() => default; }", "ARCHBEHAVIOR018")]
    [InlineData("[Behavior] partial struct A<T> : IProbe where T : IProbe { [FromBehavior] T[] values; }", "ARCHBEHAVIOR017")]
    [InlineData("[Behavior] partial struct A<T> : IProbe where T : IProbe { [FromService] T value; }", "ARCHBEHAVIOR017")]
    [InlineData("[Behavior] partial struct A<T> : IProbe where T : IProbe { [FromComponent] ComponentRef<T> value; }", "ARCHBEHAVIOR017")]
    [InlineData("[Behavior] partial struct A<T> : IProbe where T : IProbe { [FromResource] T value; }", "ARCHBEHAVIOR017")]
    [InlineData("[Behavior] partial struct A<T> : IProbe where T : IProbe { [FromBehavior(RequireAll = true)] T value; }", "ARCHBEHAVIOR015")]
    [InlineData("[Behavior] partial struct A<T> : IProbe where T : IBehavior { [FromBehavior] T value; }", "ARCHBEHAVIOR017")]
    [InlineData("interface IB : IBehavior {} [Behavior] partial struct A<T> : IProbe where T : IProbe, IB { [FromBehavior] T value; }", "ARCHBEHAVIOR017")]
    [InlineData("interface IB<T> : IBehavior {} [Behavior] partial struct A<T> : IB<T> where T : IProbe { [FromBehavior] T value; }", "ARCHBEHAVIOR017")]
    [InlineData("[Behavior] partial struct A<T> : IProbe where T : IProbe {}", "ARCHBEHAVIOR010")]
    [InlineData("[Behavior] public sealed partial class Probe : BehaviorBase {}", "ARCHBEHAVIOR004")]
    [InlineData("[Behavior, BehaviorGroup<int>] public abstract partial class Probe : BehaviorBase {}", "ARCHBEHAVIOR016")]
    [InlineData("[Behavior] public sealed partial class Probe<T> : BehaviorBase, IProbe {}", "ARCHBEHAVIOR010")]
    [InlineData("public class Outer { [Behavior] public sealed partial class Probe : BehaviorBase, IProbe {} }", "ARCHBEHAVIOR010")]
    [InlineData("[Behavior, RequiresComponent(typeof(int)), ExcludesComponent(typeof(int))] public sealed partial class Probe : BehaviorBase, IProbe {}", "ARCHBEHAVIOR013")]
    [InlineData("[Behavior, ExcludesComponent(typeof(int))] public sealed partial class Probe : BehaviorBase, IProbe { [FromComponent] ComponentRef<int> value; }", "ARCHBEHAVIOR013")]
    public void Unsupported_declarations_produce_specific_diagnostics(string source, string id) =>
        Diagnostics(source).Should().Contain(x => x.Id == id);

    [Fact]
    public void A_ref_binding_constructor_does_not_conflict_with_the_generated_value_constructor() =>
        Diagnostics("[Behavior] public sealed partial class Probe : BehaviorBase, IProbe { public Probe(ref BehaviorBindingContext ctx) : base(ctx) {} }")
            .Should().NotContain(x => x.Id == "ARCHBEHAVIOR012");

    [Theory]
    [InlineData("[Behavior] public partial class Probe : BehaviorBase, IProbe {}", "ARCHBEHAVIOR003")]
    [InlineData("public abstract class PlainBase : BehaviorBase {} [Behavior] public sealed partial class Probe : PlainBase, IProbe {}", "ARCHBEHAVIOR014")]
    [InlineData("[Behavior] public partial class ConcreteBase : BehaviorBase, IProbe {} [Behavior] public sealed partial class Probe : ConcreteBase {}", "ARCHBEHAVIOR014")]
    [InlineData("[Behavior, RequiresComponent(typeof(int))] public abstract partial class Root : BehaviorBase {} [Behavior, ExcludesComponent(typeof(int))] public sealed partial class Probe : Root, IProbe {}", "ARCHBEHAVIOR013")]
    [InlineData("[Behavior, ExcludesComponent(typeof(int))] public abstract partial class Root : BehaviorBase {} [Behavior] public sealed partial class Probe : Root, IProbe { [FromComponent] ComponentRef<int> value; }", "ARCHBEHAVIOR013")]
    public void Template_authoring_and_inherited_conflicts_are_diagnosed(string declaration, string id) =>
        Diagnostics(declaration).Should().Contain(x => x.Id == id);

    [Theory]
    [InlineData("missing")]
    [InlineData("old-schema")]
    [InlineData("null-conditions")]
    [InlineData("wrong-property")]
    [InlineData("private-constructor")]
    [InlineData("sealed-method")]
    [InlineData("sealed-external")]
    public void Incompatible_templates_in_an_emitted_foreign_assembly_are_rejected(string defect) {
        var attribute = defect == "missing" ? "" : "[BehaviorTemplateMetadata(" +
            (defect == "old-schema" ? "1" : "2") + ", " +
            (defect == "null-conditions" ? "null" : "new System.Type[0]") + ", new System.Type[0], false, 0)]";
        var propertyType = defect == "wrong-property" ? "int" : "BehaviorTemplateDescriptor";
        var constructorAccess = defect == "private-constructor" ? "private" : "protected";
        var methodSeal = defect == "sealed-method" ? "sealed " : "";
        var foreignSource = "using Arch.Behaviors; using Arch.Behaviors.Attributes; using Arch.Core; " +
            "public interface IForeign : IBehavior {} [Behavior] " + attribute +
            " public abstract class ForeignBase : BehaviorBase, IForeign { " +
            constructorAccess + " ForeignBase(BehaviorBindingContext ctx) : base(ctx) {} " +
            "public static " + propertyType + " Template => default; " +
            "protected " + methodSeal + "override void BindComponents(ref Chunk chunk) {} " +
            "protected " + (defect == "sealed-external" ? "sealed " : "") + "override void ResolveExternalDependencies() {} protected override void ConnectBehaviors(BehaviorGraph graph) {} }";
        var compilation = CSharpCompilation.Create("ForeignTemplates_" + defect.Replace('-', '_'),
            [CSharpSyntaxTree.ParseText(foreignSource)], References(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var emitted = compilation.Emit(stream);
        emitted.Success.Should().BeTrue(string.Join("; ", emitted.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error)));
        var reference = MetadataReference.CreateFromImage(stream.ToArray());
        Diagnostics("[Behavior] public sealed partial class Probe : ForeignBase {}", reference)
            .Should().Contain(x => x.Id == "ARCHBEHAVIOR014").And.NotContain(x => x.Id == "CS8785");
    }

    [Fact]
    public void Cross_assembly_exported_component_conditions_detect_derived_conflicts() {
        Diagnostics("[Behavior, RequiresComponent(typeof(Arch.Behaviors.Tests.TemplateLibrary.ExternalExcludedComponent))] public sealed partial class Probe : Arch.Behaviors.Tests.TemplateLibrary.ExternalRootTemplate {}",
            MetadataReference.CreateFromFile(typeof(Arch.Behaviors.Tests.TemplateLibrary.ExternalRootTemplate).Assembly.Location))
            .Should().Contain(x => x.Id == "ARCHBEHAVIOR013");
    }

    private static IEnumerable<Diagnostic> Diagnostics(string declaration, MetadataReference? extra = null) {
        var source = "#nullable enable\nusing Arch.Behaviors; using Arch.Behaviors.Attributes; public interface IProbe : IBehavior {} " + declaration;
        var references = References();
        if (extra is not null) references.Add(extra);
        var compilation = CSharpCompilation.Create("DiagnosticProbe", [CSharpSyntaxTree.ParseText(source)], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new BehaviorGenerator());
        driver = driver.RunGenerators(compilation);
        return driver.GetRunResult().Diagnostics;
    }
    private static List<MetadataReference> References() {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path)).Cast<MetadataReference>().ToList();
        references.Add(MetadataReference.CreateFromFile(typeof(BehaviorBase).Assembly.Location));
        references.Add(MetadataReference.CreateFromFile(typeof(Arch.Core.World).Assembly.Location));
        return references;
    }

}

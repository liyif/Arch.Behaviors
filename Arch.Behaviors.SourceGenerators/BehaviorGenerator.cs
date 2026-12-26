// BehaviorGenerator.cs

using Arch.Behaviors.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Arch.Behaviors.SourceGenerators;

[Generator]
public sealed class BehaviorGenerator : IIncrementalGenerator {

    public void Initialize(IncrementalGeneratorInitializationContext context) {
        // A consumer assembly may never see private fields on an ordinary base class.
        // Diagnose them where they are declared, even when all descendants live elsewhere.
        var unboundFields = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static (node, _) => node is VariableDeclaratorSyntax {
                Parent.Parent: FieldDeclarationSyntax { AttributeLists.Count: > 0 }
            },
            transform: static (ctx, ct) => BehaviorModelExtractor.CheckUngeneratedField(ctx, ct));
        context.RegisterSourceOutput(unboundFields, static (spc, diagnostic) => {
            if (diagnostic is { } error) spc.ReportDiagnostic(error.ToDiagnostic());
        });

        var extractions = context.SyntaxProvider.ForAttributeWithMetadataName(
            "Arch.Behaviors.Attributes.BehaviorAttribute",
            predicate: static (node, _) => node is ClassDeclarationSyntax,
            transform: static (ctx, ct) => BehaviorModelExtractor.Extract(ctx, ct));

        context.RegisterSourceOutput(extractions, static (spc, extraction) => {
            foreach (var diag in extraction.Diagnostics)
                spc.ReportDiagnostic(diag.ToDiagnostic());

            if (extraction.Model is not { } model) return;

            // Code-generation side plugs in here:
            spc.AddSource($"{model.HintName}.g.cs", BehaviorSourceEmitter.Emit(model));
        });
    }
}

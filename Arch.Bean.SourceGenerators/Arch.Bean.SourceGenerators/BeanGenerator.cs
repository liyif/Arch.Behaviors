// BeanGenerator.cs

using Arch.Bean.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Arch.Bean.SourceGenerators;

[Generator]
public sealed class BeanGenerator : IIncrementalGenerator {
    private readonly string BeanAttributeMetadataName = typeof(BeanAttribute).FullName!;

    public void Initialize(IncrementalGeneratorInitializationContext context) {
        var extractions = context.SyntaxProvider.ForAttributeWithMetadataName(
            BeanAttributeMetadataName,
            predicate: static (node, _) => node is ClassDeclarationSyntax,
            transform: static (ctx, ct) => ModelExtractor.Extract(ctx, ct));

        context.RegisterSourceOutput(extractions, static (spc, extraction) => {
            foreach (var diag in extraction.Diagnostics)
                spc.ReportDiagnostic(diag.ToDiagnostic());

            if (extraction.Model is not { } model) return;

            // Code-generation side plugs in here:
            // spc.AddSource($"{model.HintName}.g.cs", Emitter.Emit(model));
        });
    }
}
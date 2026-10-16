using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Arch.Behaviors.SourceGenerators;

internal static class BehaviorModelExtractor {
    private static readonly SymbolDisplayFormat FullyQualified =
        SymbolDisplayFormat.FullyQualifiedFormat;

    public static BehaviorExtractionResult Extract(GeneratorAttributeSyntaxContext ctx, CancellationToken ct) {
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticModel>();
        var known = WellKnownSymbols.From(ctx.SemanticModel.Compilation);

        if (ctx.TargetSymbol is not INamedTypeSymbol type)
            return new BehaviorExtractionResult(null, EquatableArray<DiagnosticModel>.Empty);

        var declLocation = SourceLocationModel.From(type.Locations.FirstOrDefault() ?? Location.None);

        // --- class-level validity ---
        var isPartial = ctx.TargetNode is ClassDeclarationSyntax cds &&
                        cds.Modifiers.Any(m => m.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.PartialKeyword));
        if (!isPartial)
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.NotPartial.Id, declLocation, type.Name));

        if (type.IsAbstract || type.IsStatic)
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.AbstractOrStatic.Id, declLocation, type.Name));

        if (!DerivesFrom(type, known.BehaviorBase))
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.NotBehaviorBase.Id, declLocation, type.Name));

        // Include parents of declared contracts, excluding the common marker itself.
        var contracts = type.Interfaces
            .SelectMany(contract => contract.AllInterfaces.Concat(new[] { contract }))
            .Where(contract => !SymbolEqualityComparer.Default.Equals(contract, known.IBehavior)
                && ImplementsIBehavior(contract, known.IBehavior))
            .Select(i => i.ToDisplayString(FullyQualified))
            .Distinct()
            .ToImmutableArray();

        if (contracts.Length == 0)
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.NoBehaviorContract.Id, declLocation, type.Name));

        // --- fields: [FromComponent] and [FromBehavior] ---
        var components = ImmutableArray.CreateBuilder<ComponentFieldModel>();
        var behaviorInjections = ImmutableArray.CreateBuilder<BehaviorInjectionFieldModel>();
        var resources = ImmutableArray.CreateBuilder<ExternalInjectionFieldModel>();
        var services = ImmutableArray.CreateBuilder<ExternalInjectionFieldModel>();

        foreach (var member in type.GetMembers()) {
            ct.ThrowIfCancellationRequested();
            if (member is not IFieldSymbol field) continue;

            if (HasAttribute(field, known.FromComponentAttribute)) {
                var loc = SourceLocationModel.From(field.Locations.FirstOrDefault() ?? Location.None);
                if (TryGetRefElement(field.Type, known.ComponentRefT, out var componentTypeName))
                    components.Add(new ComponentFieldModel(field.Name, componentTypeName));
                else
                    diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.ComponentFieldNotComponentRef.Id, loc, field.Name));
            }
            else if (HasAttribute(field, known.FromBehaviorAttribute)) {
                var loc = SourceLocationModel.From(field.Locations.FirstOrDefault() ?? Location.None);
                if (TryResolveBehaviorInjection(field.Type, known, out var contractTypeName, out var cardinality, out var isArray))
                    behaviorInjections.Add(new BehaviorInjectionFieldModel(field.Name, contractTypeName, cardinality, isArray));
                else
                    diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.InjectionTargetNotBehavior.Id, loc, field.Name));
            }
            else if (HasAttribute(field, known.FromResourceAttribute) || HasAttribute(field, known.FromServiceAttribute)) {
                var typeFq = field.Type
                    .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                    .ToDisplayString(FullyQualified);
                var isNullable = field.Type.NullableAnnotation == NullableAnnotation.Annotated;
                var target = HasAttribute(field, known.FromServiceAttribute) ? services : resources;
                target.Add(new ExternalInjectionFieldModel(field.Name, typeFq, isNullable));
            }
        }

        // --- [RequiresComponent] / [ExcludesComponent]: components only ---
        var require = CollectConditionComponents(
            type, known.RequiresComponentAttribute, known, declLocation, diagnostics);
        var except = CollectConditionComponents(
            type, known.ExcludesComponentAttribute, known, declLocation, diagnostics);

        // --- [BehaviorPriority(n)] independent attribute ---
        var priority = ReadPriority(type, known.BehaviorPriorityAttribute);

        // BehaviorBase.BindComponents/InjectDependencies are 'protected internal abstract'. An impl in the same assembly as
        // BehaviorBase must override with 'protected internal' to match; an impl in a foreign assembly
        // cannot reach 'internal' and must use 'protected' alone. The generator picks based on the
        // containing-assembly comparison so the emitted source compiles in both scenarios.
        var sameAssemblyAsBehaviorBase = known.BehaviorBase is not null
            && SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, known.BehaviorBase.ContainingAssembly);

        var ns = type.ContainingNamespace is { IsGlobalNamespace: false } n
            ? n.ToDisplayString()
            : "";
        var hintName = (type.ToDisplayString(FullyQualified)
            .Replace("global::", "")
            .Replace('<', '_').Replace('>', '_').Replace(',', '_'));

        var model = new BehaviorDeclarationModel {
            Namespace = ns,
            ClassName = type.Name,
            Accessibility = AccessibilityKeyword(type.DeclaredAccessibility),
            HintName = hintName,
            Contracts = contracts.ToEquatableArray(),
            ComponentBindings = components.ToImmutable().ToEquatableArray(),
            BehaviorInjections = behaviorInjections.ToImmutable().ToEquatableArray(),
            ResourceInjections = resources.ToImmutable().ToEquatableArray(),
            ServiceInjections = services.ToImmutable().ToEquatableArray(),
            RequiredComponents = require,
            ExcludedComponents = except,
            Priority = priority,
            AutoRegister = !type.GetAttributes().Any(attribute =>
                SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, known.BehaviorAttribute)
                && attribute.NamedArguments.Any(argument => argument.Key == "AutoRegister" && argument.Value.Value is false)),
            SameAssemblyAsBehaviorBase = sameAssemblyAsBehaviorBase,
        };

        return new BehaviorExtractionResult(model, diagnostics.ToImmutable().ToEquatableArray());
    }

    // --- condition collection (components only) ---

    private static EquatableArray<string> CollectConditionComponents(
        INamedTypeSymbol type,
        INamedTypeSymbol? conditionAttr,
        WellKnownSymbols known,
        SourceLocationModel? loc,
        ImmutableArray<DiagnosticModel>.Builder diagnostics) {
        if (conditionAttr is null) return EquatableArray<string>.Empty;

        var result = ImmutableArray.CreateBuilder<string>();
        foreach (var attr in type.GetAttributes()) {
            if (!SymbolEqualityComparer.Default.Equals(attr.AttributeClass, conditionAttr)) continue;
            if (attr.ConstructorArguments.Length == 0) continue;
            if (attr.ConstructorArguments[0].Value is not INamedTypeSymbol referenced) continue;

            // RequiredComponents/ExcludedComponents accept components only; a behavior interface here is an error.
            if (ImplementsIBehavior(referenced, known.IBehavior)) {
                diagnostics.Add(new DiagnosticModel(
                    BehaviorDiagnostics.ConditionTargetNotComponent.Id, loc,
                    referenced.ToDisplayString(FullyQualified)));
                continue;
            }
            result.Add(referenced.ToDisplayString(FullyQualified));
        }
        return result.ToImmutable().ToEquatableArray();
    }

    private static int ReadPriority(INamedTypeSymbol type, INamedTypeSymbol? priorityAttr) {
        if (priorityAttr is null) return 0;
        foreach (var attr in type.GetAttributes()) {
            if (!SymbolEqualityComparer.Default.Equals(attr.AttributeClass, priorityAttr)) continue;
            if (attr.ConstructorArguments.Length > 0 &&
                attr.ConstructorArguments[0].Value is int p)
                return p;
        }
        return 0;
    }

    // --- type-shape helpers (all run against symbols, results discarded after extraction) ---

    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol? baseType) {
        if (baseType is null) return false;
        for (var t = type.BaseType; t is not null; t = t.BaseType)
            if (SymbolEqualityComparer.Default.Equals(t, baseType))
                return true;
        return false;
    }

    private static bool ImplementsIBehavior(ITypeSymbol type, INamedTypeSymbol? behaviorInterface) {
        if (behaviorInterface is null) return false;
        if (SymbolEqualityComparer.Default.Equals(type, behaviorInterface)) return true;
        return type.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i, behaviorInterface));
    }

    private static bool HasAttribute(ISymbol symbol, INamedTypeSymbol? attr) {
        if (attr is null) return false;
        return symbol.GetAttributes()
            .Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, attr));
    }

    private static bool TryGetRefElement(ITypeSymbol fieldType, INamedTypeSymbol? refT, out string componentTypeName) {
        componentTypeName = "";
        if (refT is null) return false;
        if (fieldType is INamedTypeSymbol { IsGenericType: true } named &&
            SymbolEqualityComparer.Default.Equals(named.ConstructedFrom, refT)) {
            componentTypeName = named.TypeArguments[0].ToDisplayString(FullyQualified);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Resolves an [FromBehavior] field's declared type into a behavior interface + cardinality.
    /// IFoo → One, IFoo? → Optional, IEnumerable/IReadOnlyList/array of IFoo → Many.
    /// </summary>
    private static bool TryResolveBehaviorInjection(
        ITypeSymbol fieldType, WellKnownSymbols known,
        out string contractTypeName, out DependencyCardinalityModel cardinality, out bool isArray) {
        contractTypeName = "";
        cardinality = DependencyCardinalityModel.One;
        isArray = false;

        var isOptional = fieldType.NullableAnnotation == NullableAnnotation.Annotated;

        // Many: array of a behavior interface.
        if (fieldType is IArrayTypeSymbol array) {
            if (!ImplementsIBehavior(array.ElementType, known.IBehavior)) return false;
            contractTypeName = array.ElementType
                .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                .ToDisplayString(FullyQualified);
            cardinality = DependencyCardinalityModel.Many;
            isArray = true;
            return true;
        }

        // Many: IEnumerable<T> / IReadOnlyList<T> of a behavior interface.
        if (fieldType is INamedTypeSymbol { IsGenericType: true } generic) {
            var def = generic.ConstructedFrom;
            var isCollection =
                (known.IEnumerableT is not null && SymbolEqualityComparer.Default.Equals(def, known.IEnumerableT)) ||
                (known.IReadOnlyListT is not null && SymbolEqualityComparer.Default.Equals(def, known.IReadOnlyListT));
            if (isCollection) {
                var element = generic.TypeArguments[0];
                if (!ImplementsIBehavior(element, known.IBehavior)) return false;
                contractTypeName = element
                    .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                    .ToDisplayString(FullyQualified);
                cardinality = DependencyCardinalityModel.Many;
                return true;
            }
        }

        // One / Optional: a direct behavior interface.
        if (ImplementsIBehavior(fieldType, known.IBehavior)) {
            contractTypeName = fieldType.WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                .ToDisplayString(FullyQualified);
            cardinality = isOptional ? DependencyCardinalityModel.Optional : DependencyCardinalityModel.One;
            return true;
        }

        return false;
    }

    private static string AccessibilityKeyword(Accessibility a) => a switch {
        Accessibility.Public => "public",
        Accessibility.Internal => "internal",
        Accessibility.Protected => "protected",
        Accessibility.ProtectedOrInternal => "protected internal",
        Accessibility.ProtectedAndInternal => "private protected",
        Accessibility.Private => "private",
        _ => "internal"
    };
}

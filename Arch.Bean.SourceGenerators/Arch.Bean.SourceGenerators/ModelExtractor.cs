using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Arch.Bean.SourceGenerators;

internal static class ModelExtractor {
    private static readonly SymbolDisplayFormat FullyQualified =
        SymbolDisplayFormat.FullyQualifiedFormat;

    public static BeanExtraction Extract(GeneratorAttributeSyntaxContext ctx, CancellationToken ct) {
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var known = KnownTypes.From(ctx.SemanticModel.Compilation);

        if (ctx.TargetSymbol is not INamedTypeSymbol type)
            return new BeanExtraction(null, EquatableArray<DiagnosticInfo>.Empty);

        var declLocation = LocationInfo.From(type.Locations.FirstOrDefault() ?? Location.None);

        // --- class-level validity ---
        var isPartial = ctx.TargetNode is ClassDeclarationSyntax cds &&
                        cds.Modifiers.Any(m => m.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.PartialKeyword));
        if (!isPartial)
            diagnostics.Add(new DiagnosticInfo(Diagnostics.NotPartial.Id, declLocation, type.Name));

        if (type.IsAbstract || type.IsStatic)
            diagnostics.Add(new DiagnosticInfo(Diagnostics.AbstractOrStatic.Id, declLocation, type.Name));

        if (!DerivesFrom(type, known.BeanBase))
            diagnostics.Add(new DiagnosticInfo(Diagnostics.NotBeanBase.Id, declLocation, type.Name));

        // --- implemented bean interfaces (directly declared) ---
        var beanInterfaces = type.Interfaces
            .Where(i => ImplementsIBean(i, known.IBean))
            .Select(i => i.ToDisplayString(FullyQualified))
            .Distinct()
            .ToImmutableArray();

        if (beanInterfaces.Length == 0)
            diagnostics.Add(new DiagnosticInfo(Diagnostics.NoBeanInterface.Id, declLocation, type.Name));

        // --- fields: [Component] and [Autowired] ---
        var components = ImmutableArray.CreateBuilder<ComponentField>();
        var autowired = ImmutableArray.CreateBuilder<AutowiredField>();
        var resources = ImmutableArray.CreateBuilder<ResourceField>();

        foreach (var member in type.GetMembers()) {
            ct.ThrowIfCancellationRequested();
            if (member is not IFieldSymbol field) continue;

            if (HasAttribute(field, known.ComponentAttribute)) {
                var loc = LocationInfo.From(field.Locations.FirstOrDefault() ?? Location.None);
                if (TryGetRefElement(field.Type, known.RefT, out var elementFq))
                    components.Add(new ComponentField(field.Name, elementFq));
                else
                    diagnostics.Add(new DiagnosticInfo(Diagnostics.ComponentFieldNotRef.Id, loc, field.Name));
            }
            else if (HasAttribute(field, known.AutowiredAttribute)) {
                var loc = LocationInfo.From(field.Locations.FirstOrDefault() ?? Location.None);
                if (TryResolveAutowired(field.Type, known, out var interfaceFq, out var cardinality, out var isArray))
                    autowired.Add(new AutowiredField(field.Name, interfaceFq, cardinality, isArray));
                else
                    diagnostics.Add(new DiagnosticInfo(Diagnostics.AutowiredNotBean.Id, loc, field.Name));
            }else if (HasAttribute(field, known.ResourceAttribute)) {
                var typeFq = field.Type
                    .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                    .ToDisplayString(FullyQualified);
                var isNullable = field.Type.NullableAnnotation == NullableAnnotation.Annotated;
                resources.Add(new ResourceField(field.Name, typeFq, isNullable));
            }
        }

        // --- [Require] / [Except]: components only ---
        var require = CollectConditionComponents(
            type, known.RequireAttribute, known, declLocation, diagnostics);
        var except = CollectConditionComponents(
            type, known.ExceptAttribute, known, declLocation, diagnostics);

        // --- [Priority(n)] independent attribute ---
        var priority = ReadPriority(type, known.PriorityAttribute);

        // BeanBase.Bind/Wire are 'protected internal abstract'. An impl in the same assembly as
        // BeanBase must override with 'protected internal' to match; an impl in a foreign assembly
        // cannot reach 'internal' and must use 'protected' alone. The generator picks based on the
        // containing-assembly comparison so the emitted source compiles in both scenarios.
        var sameAssemblyAsBeanBase = known.BeanBase is not null
            && SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, known.BeanBase.ContainingAssembly);

        var ns = type.ContainingNamespace is { IsGlobalNamespace: false } n
            ? n.ToDisplayString()
            : "";
        var hintName = (type.ToDisplayString(FullyQualified)
            .Replace("global::", "")
            .Replace('<', '_').Replace('>', '_').Replace(',', '_'));

        var model = new BeanModel {
            Namespace = ns,
            ClassName = type.Name,
            Accessibility = AccessibilityKeyword(type.DeclaredAccessibility),
            HintName = hintName,
            ImplementedInterfaces = beanInterfaces.ToEquatableArray(),
            Components = components.ToImmutable().ToEquatableArray(),
            Autowired = autowired.ToImmutable().ToEquatableArray(),
            Resources = resources.ToImmutable().ToEquatableArray(),
            RequireComponents = require,
            ExceptComponents = except,
            Priority = priority,
            SameAssemblyAsBeanBase = sameAssemblyAsBeanBase,
        };

        return new BeanExtraction(model, diagnostics.ToImmutable().ToEquatableArray());
    }

    // --- condition collection (components only) ---

    private static EquatableArray<string> CollectConditionComponents(
        INamedTypeSymbol type,
        INamedTypeSymbol? conditionAttr,
        KnownTypes known,
        LocationInfo? loc,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics) {
        if (conditionAttr is null) return EquatableArray<string>.Empty;

        var result = ImmutableArray.CreateBuilder<string>();
        foreach (var attr in type.GetAttributes()) {
            if (!SymbolEqualityComparer.Default.Equals(attr.AttributeClass, conditionAttr)) continue;
            if (attr.ConstructorArguments.Length == 0) continue;
            if (attr.ConstructorArguments[0].Value is not INamedTypeSymbol referenced) continue;

            // Require/Except accept components only; a bean interface here is an error.
            if (ImplementsIBean(referenced, known.IBean)) {
                diagnostics.Add(new DiagnosticInfo(
                    Diagnostics.RequireExceptNotComponent.Id, loc,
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

    private static bool ImplementsIBean(ITypeSymbol type, INamedTypeSymbol? iBean) {
        if (iBean is null) return false;
        if (SymbolEqualityComparer.Default.Equals(type, iBean)) return true;
        return type.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i, iBean));
    }

    private static bool HasAttribute(ISymbol symbol, INamedTypeSymbol? attr) {
        if (attr is null) return false;
        return symbol.GetAttributes()
            .Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, attr));
    }

    private static bool TryGetRefElement(ITypeSymbol fieldType, INamedTypeSymbol? refT, out string elementFq) {
        elementFq = "";
        if (refT is null) return false;
        if (fieldType is INamedTypeSymbol { IsGenericType: true } named &&
            SymbolEqualityComparer.Default.Equals(named.ConstructedFrom, refT)) {
            elementFq = named.TypeArguments[0].ToDisplayString(FullyQualified);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Resolves an [Autowired] field's declared type into a bean interface + cardinality.
    /// IFoo → One, IFoo? → Optional, IEnumerable/IReadOnlyList/array of IFoo → Many.
    /// </summary>
    private static bool TryResolveAutowired(
        ITypeSymbol fieldType, KnownTypes known,
        out string interfaceFq, out Cardinality cardinality, out bool isArray) {
        interfaceFq = "";
        cardinality = Cardinality.One;
        isArray = false;

        var isOptional = fieldType.NullableAnnotation == NullableAnnotation.Annotated;

        // Many: array of a bean interface.
        if (fieldType is IArrayTypeSymbol array) {
            if (!ImplementsIBean(array.ElementType, known.IBean)) return false;
            interfaceFq = array.ElementType
                .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                .ToDisplayString(FullyQualified);
            cardinality = Cardinality.Many;
            isArray = true;
            return true;
        }

        // Many: IEnumerable<T> / IReadOnlyList<T> of a bean interface.
        if (fieldType is INamedTypeSymbol { IsGenericType: true } generic) {
            var def = generic.ConstructedFrom;
            var isCollection =
                (known.IEnumerableT is not null && SymbolEqualityComparer.Default.Equals(def, known.IEnumerableT)) ||
                (known.IReadOnlyListT is not null && SymbolEqualityComparer.Default.Equals(def, known.IReadOnlyListT));
            if (isCollection) {
                var element = generic.TypeArguments[0];
                if (!ImplementsIBean(element, known.IBean)) return false;
                interfaceFq = element
                    .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                    .ToDisplayString(FullyQualified);
                cardinality = Cardinality.Many;
                return true;
            }
        }

        // One / Optional: a direct bean interface.
        if (ImplementsIBean(fieldType, known.IBean)) {
            interfaceFq = fieldType.WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                .ToDisplayString(FullyQualified);
            cardinality = isOptional ? Cardinality.Optional : Cardinality.One;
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

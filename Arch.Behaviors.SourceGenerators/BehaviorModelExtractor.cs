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
        var isPartial = ctx.TargetNode is TypeDeclarationSyntax cds &&
                        cds.Modifiers.Any(m => m.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.PartialKeyword));
        if (!isPartial)
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.NotPartial.Id, declLocation, type.Name));

        if (type.IsStatic || (!type.IsAbstract && !type.IsSealed))
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.AbstractOrStatic.Id, declLocation, type.Name));

        var isStruct = type.TypeKind == TypeKind.Struct;
        if (isStruct && type.AllInterfaces.Any(i => i.ToDisplayString() is "System.IDisposable" or "System.IAsyncDisposable"))
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.DisposableStruct.Id, declLocation, type.Name));
        if (!isStruct && !DerivesFrom(type, known.BehaviorBase))
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.NotBehaviorBase.Id, declLocation, type.Name));

        if (type.ContainingType is not null || type.IsRecord || type.IsReadOnly || type.IsRefLikeType ||
            (isStruct && type.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.Runtime.InteropServices.StructLayoutAttribute")) ||
            (type.IsGenericType && type.IsAbstract))
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.UnsupportedDeclaration.Id, declLocation, type.Name));
        if (type.InstanceConstructors.Any(ctor => !ctor.IsImplicitlyDeclared && ctor.Parameters.Length == 1 &&
            ctor.Parameters[0].RefKind == RefKind.None && ctor.Parameters[0].Type.ToDisplayString() == "Arch.Behaviors.BehaviorBindingContext"))
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.ReservedConstructor.Id, declLocation, type.Name));

        foreach (var contract in type.AllInterfaces.Where(i => ImplementsIBehavior(i, known.IBehavior) && ContainsParameter(i)))
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.UnsupportedParameter.Id, declLocation, contract.Name));

        // Include parents of declared contracts, excluding the common marker itself.
        var contracts = type.Interfaces
            .SelectMany(contract => contract.AllInterfaces.Concat(new[] { contract }))
            .Where(contract => IsBusinessInterface(contract, known))
            .Select(i => i.ToDisplayString(FullyQualified))
            .Distinct()
            .ToImmutableArray();

        if (!type.IsAbstract && !type.AllInterfaces.Any(i => IsBusinessInterface(i, known)))
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.NoBehaviorContract.Id, declLocation, type.Name));

        // --- fields: [FromComponent] and [FromBehavior] ---
        var components = ImmutableArray.CreateBuilder<ComponentFieldModel>();
        var behaviorInjections = ImmutableArray.CreateBuilder<BehaviorInjectionFieldModel>();
        var resources = ImmutableArray.CreateBuilder<ExternalInjectionFieldModel>();
        var services = ImmutableArray.CreateBuilder<ExternalInjectionFieldModel>();

        foreach (var member in type.GetMembers()) {
            ct.ThrowIfCancellationRequested();
            if (member is not IFieldSymbol field) continue;

            var sources = new[] { known.FromComponentAttribute, known.FromBehaviorAttribute, known.FromResourceAttribute, known.FromServiceAttribute }
                .Count(attribute => HasAttribute(field, attribute));
            if (sources == 0) continue;
            var fieldLocation = SourceLocationModel.From(field.Locations.FirstOrDefault() ?? Location.None);
            if (sources != 1)
                diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.MultipleInjectionSources.Id, fieldLocation, field.Name));
            if (field.IsStatic || field.IsReadOnly || field.IsConst)
                diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.InvalidInjectionField.Id, fieldLocation, field.Name));
            if (ContainsParameter(field.Type)) {
                var nullableValue = field.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };
                var element = nullableValue ? ((INamedTypeSymbol)field.Type).TypeArguments[0] : field.Type;
                if (!HasAttribute(field, known.FromBehaviorAttribute) || element is not ITypeParameterSymbol parameter ||
                    parameter.ConstraintTypes.Length != 1 || !IsBusinessInterface(parameter.ConstraintTypes[0], known) ||
                    ContainsParameter(parameter.ConstraintTypes[0]) || parameter.HasUnmanagedTypeConstraint ||
                    (parameter.HasConstructorConstraint && !parameter.HasValueTypeConstraint) || parameter.HasNotNullConstraint) {
                    diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.UnsupportedParameter.Id, fieldLocation, field.Name));
                    continue;
                }
                var optional = nullableValue || field.NullableAnnotation == NullableAnnotation.Annotated;
                var attribute = field.GetAttributes().First(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, known.FromBehaviorAttribute));
                if (attribute.NamedArguments.Any(a => a.Key == "RequireAll" && a.Value.Value is true))
                    diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.InvalidRequireAll.Id, fieldLocation, field.Name));
                behaviorInjections.Add(new BehaviorInjectionFieldModel("@" + field.Name,
                    parameter.ConstraintTypes[0].ToDisplayString(FullyQualified),
                    optional ? DependencyCardinalityModel.Optional : DependencyCardinalityModel.One,
                    false, false, parameter.Ordinal, nullableValue));
            }
            else if (HasAttribute(field, known.FromComponentAttribute)) {
                var loc = SourceLocationModel.From(field.Locations.FirstOrDefault() ?? Location.None);
                if (TryGetRefElement(field.Type, known.ComponentRefT, out var componentTypeName))
                    components.Add(new ComponentFieldModel("@" + field.Name, componentTypeName));
                else
                    diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.ComponentFieldNotComponentRef.Id, loc, field.Name));
            }
            else if (HasAttribute(field, known.FromBehaviorAttribute)) {
                var loc = SourceLocationModel.From(field.Locations.FirstOrDefault() ?? Location.None);
                if (TryResolveBehaviorInjection(field.Type, known, out var contractTypeName, out var cardinality, out var isArray)) {
                    var attribute = field.GetAttributes().First(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, known.FromBehaviorAttribute));
                    var requireAll = attribute.NamedArguments.Any(a => a.Key == "RequireAll" && a.Value.Value is true);
                    if (requireAll && cardinality != DependencyCardinalityModel.Many)
                        diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.InvalidRequireAll.Id, loc, field.Name));
                    behaviorInjections.Add(new BehaviorInjectionFieldModel("@" + field.Name, contractTypeName, cardinality, isArray, requireAll));
                }
                else
                    diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.InjectionTargetNotBehavior.Id, loc, field.Name));
            }
            else if (HasAttribute(field, known.FromResourceAttribute) || HasAttribute(field, known.FromServiceAttribute)) {
                if (ImplementsIBehavior(field.Type, known.IBehavior))
                    diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.ExternalBehaviorDependency.Id, fieldLocation, field.Name));
                var typeFq = field.Type
                    .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                    .ToDisplayString(FullyQualified);
                var isNullable = field.Type.NullableAnnotation == NullableAnnotation.Annotated;
                var target = HasAttribute(field, known.FromServiceAttribute) ? services : resources;
                target.Add(new ExternalInjectionFieldModel("@" + field.Name, typeFq, isNullable));
            }
        }

        foreach (var parameter in type.TypeParameters)
            if (diagnostics.Count == 0 && !behaviorInjections.Any(x => x.ParameterIndex == parameter.Ordinal))
                diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.UnsupportedDeclaration.Id, declLocation, type.Name));

        // --- [RequiresComponent] / [ExcludesComponent]: components only ---
        var require = CollectConditionComponents(
            type, known.RequiresComponentAttribute, known, declLocation, diagnostics);
        var except = CollectConditionComponents(
            type, known.ExcludesComponentAttribute, known, declLocation, diagnostics);

        var inheritedRequired = ImmutableArray.CreateBuilder<string>();
        var inheritedExcluded = ImmutableArray.CreateBuilder<string>();
        var inheritedPriority = isStruct ? null : ReadTemplateBases(type, known, declLocation, diagnostics, inheritedRequired, inheritedExcluded);
        var effectiveRequired = require.Concat(components.Select(x => x.ComponentTypeName)).Concat(inheritedRequired).Distinct().ToArray();
        var effectiveExcluded = except.Concat(inheritedExcluded).Distinct().ToArray();
        if (effectiveRequired.Intersect(effectiveExcluded).Any())
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.ConflictingConditions.Id, declLocation, type.Name));

        // --- [BehaviorPriority(n)] independent attribute ---
        var priority = ReadPriority(type, known.BehaviorPriorityAttribute) ?? inheritedPriority;

        // BehaviorBase.BindComponents/ConnectBehaviors are 'protected internal abstract'. An impl in the same assembly as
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

        var groups = type.GetAttributes().Select(attr => attr.AttributeClass)
            .OfType<INamedTypeSymbol>()
            .Where(attr => SymbolEqualityComparer.Default.Equals(attr.OriginalDefinition, known.BehaviorGroupAttribute))
            .Select(attr => attr.TypeArguments[0].ToDisplayString(FullyQualified)).Distinct().ToEquatableArray();
        if (type.IsAbstract && groups.Count != 0)
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.GroupOnTemplate.Id, declLocation, type.Name));

        var model = new BehaviorDeclarationModel {
            Groups = groups,
            IsStruct = isStruct,
            Parameters = type.TypeParameters.Select(p => "@" + p.Name).ToEquatableArray(),
            Namespace = ns,
            ClassName = "@" + type.Name,
            Accessibility = AccessibilityKeyword(type.DeclaredAccessibility),
            HintName = hintName,
            Contracts = contracts.ToEquatableArray(),
            ComponentBindings = components.ToImmutable().ToEquatableArray(),
            BehaviorInjections = behaviorInjections.ToImmutable().ToEquatableArray(),
            ResourceInjections = resources.ToImmutable().ToEquatableArray(),
            ServiceInjections = services.ToImmutable().ToEquatableArray(),
            RequiredComponents = require,
            ExcludedComponents = except,
            Priority = priority ?? 0,
            HasPriority = ReadPriority(type, known.BehaviorPriorityAttribute).HasValue,
            IsTemplate = type.IsAbstract,
            BaseTemplateType = isStruct || SymbolEqualityComparer.Default.Equals(type.BaseType, known.BehaviorBase)
                ? null : type.BaseType?.ToDisplayString(FullyQualified),
            AutoRegister = !type.GetAttributes().Any(attribute =>
                SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, known.BehaviorAttribute)
                && attribute.NamedArguments.Any(argument => argument.Key == "AutoRegister" && argument.Value.Value is false)),
            SameAssemblyAsBehaviorBase = sameAssemblyAsBehaviorBase,
        };

        return new BehaviorExtractionResult(diagnostics.Count == 0 ? model : null, diagnostics.ToImmutable().ToEquatableArray());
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

    private static int? ReadTemplateBases(INamedTypeSymbol type, WellKnownSymbols known,
        SourceLocationModel? location, ImmutableArray<DiagnosticModel>.Builder diagnostics,
        ImmutableArray<string>.Builder required, ImmutableArray<string>.Builder excluded) {
        int? priority = null;
        for (var parent = type.BaseType; parent is not null && !SymbolEqualityComparer.Default.Equals(parent, known.BehaviorBase);
             parent = parent.BaseType) {
            if (!parent.IsAbstract || parent.IsGenericType || parent.ContainingType is not null || !HasAttribute(parent, known.BehaviorAttribute)) {
                diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.InvalidTemplateBase.Id, location, type.Name));
                break;
            }
            if (!SymbolEqualityComparer.Default.Equals(parent.ContainingAssembly, type.ContainingAssembly)) {
                var metadata = parent.GetAttributes().FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, known.BehaviorTemplateMetadataAttribute));
                var args = metadata?.ConstructorArguments ?? ImmutableArray<TypedConstant>.Empty;
                var hasMethods = parent.GetMembers("Template").OfType<IPropertySymbol>().Any(p => p.IsStatic
                        && p.DeclaredAccessibility == Accessibility.Public && p.Type.ToDisplayString() == "Arch.Behaviors.BehaviorTemplateDescriptor"
                        && p.GetMethod?.DeclaredAccessibility == Accessibility.Public)
                    && parent.InstanceConstructors.Any(c => AccessibleFromDerived(c) && c.Parameters.Length == 1 && c.Parameters[0].RefKind == RefKind.None
                        && c.Parameters[0].Type.ToDisplayString() == "Arch.Behaviors.BehaviorBindingContext")
                    && parent.GetMembers("BindComponents").OfType<IMethodSymbol>().Any(m => CompatibleTemplateMethod(m, "Arch.Core.Chunk", RefKind.Ref))
                    && parent.GetMembers("ResolveExternalDependencies").OfType<IMethodSymbol>().Any(m => m.IsOverride && !m.IsAbstract && !m.IsSealed && AccessibleFromDerived(m) && m.Parameters.Length == 0 && m.ReturnsVoid)
                    && parent.GetMembers("ConnectBehaviors").OfType<IMethodSymbol>().Any(m => CompatibleTemplateMethod(m, "Arch.Behaviors.BehaviorGraph", RefKind.None));
                if (args.Length != 5 || args[0].Value is not 2 || !hasMethods || args[1].IsNull || args[2].IsNull) {
                    diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.InvalidTemplateBase.Id, location, type.Name));
                    break;
                }
                foreach (var value in args[1].Values) if (value.Value is ITypeSymbol component) required.Add(component.ToDisplayString(FullyQualified));
                foreach (var value in args[2].Values) if (value.Value is ITypeSymbol component) excluded.Add(component.ToDisplayString(FullyQualified));
                if (!priority.HasValue && args[3].Value is true && args[4].Value is int p) priority = p;
                continue; // each assembly exports only its own level, including private component types
            }
            priority ??= ReadPriority(parent, known.BehaviorPriorityAttribute);
            required.AddRange(CollectConditionComponents(parent, known.RequiresComponentAttribute, known, location, diagnostics));
            excluded.AddRange(CollectConditionComponents(parent, known.ExcludesComponentAttribute, known, location, diagnostics));
            foreach (var field in parent.GetMembers().OfType<IFieldSymbol>())
                if (HasAttribute(field, known.FromComponentAttribute) && TryGetRefElement(field.Type, known.ComponentRefT, out var component))
                    required.Add(component);
        }
        return priority;
    }

    private static bool AccessibleFromDerived(ISymbol symbol) => symbol.DeclaredAccessibility is
        Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal;

    private static bool CompatibleTemplateMethod(IMethodSymbol method, string parameterType, RefKind refKind) =>
        method.IsOverride && !method.IsAbstract && !method.IsSealed && AccessibleFromDerived(method) && method.ReturnsVoid
        && method.Parameters.Length == 1 && method.Parameters[0].RefKind == refKind
        && method.Parameters[0].Type.ToDisplayString() == parameterType;

    private static int? ReadPriority(INamedTypeSymbol type, INamedTypeSymbol? priorityAttr) {
        if (priorityAttr is null) return null;
        foreach (var attr in type.GetAttributes()) {
            if (!SymbolEqualityComparer.Default.Equals(attr.AttributeClass, priorityAttr)) continue;
            if (attr.ConstructorArguments.Length > 0 &&
                attr.ConstructorArguments[0].Value is int p)
                return p;
        }
        return null;
    }

    // --- type-shape helpers (all run against symbols, results discarded after extraction) ---

    private static bool ContainsParameter(ITypeSymbol type) => type switch {
        ITypeParameterSymbol => true,
        IArrayTypeSymbol array => ContainsParameter(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Any(ContainsParameter) ||
            (named.ContainingType is not null && ContainsParameter(named.ContainingType)),
        _ => false
    };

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
        if (fieldType.NullableAnnotation != NullableAnnotation.Annotated && fieldType is INamedTypeSymbol { IsGenericType: true } named &&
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
            if (array.Rank != 1 || !IsBusinessInterface(array.ElementType, known) || array.ElementType.NullableAnnotation == NullableAnnotation.Annotated) return false;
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
                if (!IsBusinessInterface(element, known) || element.NullableAnnotation == NullableAnnotation.Annotated) return false;
                contractTypeName = element
                    .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                    .ToDisplayString(FullyQualified);
                cardinality = DependencyCardinalityModel.Many;
                return true;
            }
        }

        // One / Optional: a direct behavior interface.
        if (IsBusinessInterface(fieldType, known)) {
            contractTypeName = fieldType.WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                .ToDisplayString(FullyQualified);
            cardinality = isOptional ? DependencyCardinalityModel.Optional : DependencyCardinalityModel.One;
            return true;
        }

        return false;
    }

    private static bool IsBusinessInterface(ITypeSymbol type, WellKnownSymbols known) =>
        type.TypeKind == TypeKind.Interface && !SymbolEqualityComparer.Default.Equals(type, known.IBehavior)
        && !SymbolEqualityComparer.Default.Equals(type, known.IBehaviorInstance)
        && ImplementsIBehavior(type, known.IBehavior);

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

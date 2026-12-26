using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Arch.Behaviors.SourceGenerators;

internal static class BehaviorModelExtractor {
    private static readonly SymbolDisplayFormat FullyQualified =
        SymbolDisplayFormat.FullyQualifiedFormat;

    public static DiagnosticModel? CheckUngeneratedField(GeneratorSyntaxContext ctx, CancellationToken ct) {
        if (ctx.SemanticModel.GetDeclaredSymbol(ctx.Node, ct) is not IFieldSymbol field) return null;
        var type = field.ContainingType;
        if (type.IsSealed || type.BaseType is null || type.BaseType.SpecialType == SpecialType.System_Object) return null;
        var known = WellKnownSymbols.From(ctx.SemanticModel.Compilation);
        if (HasAttribute(type, known.BehaviorAttribute) || !DerivesFrom(type, known.BehaviorBase)
            || !HasInjectionSource(field, known)) return null;
        return new DiagnosticModel(BehaviorDiagnostics.UngeneratedInjection.Id,
            SourceLocationModel.From(ctx.Node.GetLocation()), field.ToDisplayString());
    }

    private static bool HasInjectionSource(IFieldSymbol field, WellKnownSymbols known) =>
        HasAttribute(field, known.FromComponentAttribute) || HasAttribute(field, known.FromBehaviorAttribute)
        || HasAttribute(field, known.FromResourceAttribute) || HasAttribute(field, known.FromServiceAttribute);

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

        if (type.IsStatic)
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.StaticBehavior.Id, declLocation, type.Name));

        var isBehavior = DerivesFrom(type, known.BehaviorBase);
        if (!isBehavior)
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.NotBehaviorBase.Id, declLocation, type.Name));

        if (type.ContainingType is not null)
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.UnsupportedDeclaration.Id, declLocation, type.Name));
        if (type.InstanceConstructors.Any(ctor => !ctor.IsImplicitlyDeclared && ctor.Parameters.Length == 1 &&
            ctor.Parameters[0].RefKind == RefKind.None && ctor.Parameters[0].Type.ToDisplayString() == "Arch.Behaviors.BehaviorBindingContext"))
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.ReservedConstructor.Id, declLocation, type.Name));

        var bases = isBehavior ? ReadTemplateBases(type, known, declLocation, diagnostics) : new BaseInfo();
        // Contracts introduced on ordinary intermediate classes belong to the next generated layer.
        var businessInterfaces = type.AllInterfaces.Where(i => IsBusinessInterface(i, known));
        if (!type.IsAbstract && !businessInterfaces.Any())
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.NoBehaviorContract.Id, declLocation, type.Name));

        var contracts = businessInterfaces
            .Where(i => bases.Template is null || !bases.Template.AllInterfaces.Contains(i, SymbolEqualityComparer.Default))
            .Select(i => i.ToDisplayString(FullyQualified))
            .Distinct();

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
            if (HasAttribute(field, known.FromComponentAttribute)) {
                var loc = SourceLocationModel.From(field.Locations.FirstOrDefault() ?? Location.None);
                if (TryGetRefElement(field.Type, known.ComponentRefT, out var component))
                    components.Add(new ComponentFieldModel("@" + field.Name, component.ToDisplayString(FullyQualified), ContainsTypeParameter(component)));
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

        // --- [RequiresComponent] / [ExcludesComponent]: components only ---
        var require = CollectConditionComponents(
            type, known.RequiresComponentAttribute, known, declLocation, diagnostics);
        var except = CollectConditionComponents(
            type, known.ExcludesComponentAttribute, known, declLocation, diagnostics);

        var effectiveRequired = require.Concat(components.Select(x => x.ComponentTypeName)).Concat(bases.Required).Distinct().ToArray();
        var effectiveExcluded = except.Concat(bases.Excluded).Distinct().ToArray();
        if (effectiveRequired.Intersect(effectiveExcluded).Any())
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.ConflictingConditions.Id, declLocation, type.Name));

        // --- [BehaviorPriority(n)] independent attribute ---
        var priority = ReadPriority(type, known.BehaviorPriorityAttribute) ?? bases.Priority;

        // BehaviorBase.BindComponents/ConnectBehaviors are 'protected internal abstract'. An impl in the same assembly as
        // BehaviorBase must override with 'protected internal' to match; an impl in a foreign assembly
        // cannot reach 'internal' and must use 'protected' alone. The generator picks based on the
        // containing-assembly comparison so the emitted source compiles in both scenarios.
        var sameAssemblyAsBehaviorBase = known.BehaviorBase is not null
            && SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, known.BehaviorBase.ContainingAssembly);

        var ns = type.ContainingNamespace is { IsGlobalNamespace: false } n
            ? n.ToDisplayString()
            : "";
        var hintName = (ns.Length == 0 ? "" : ns + ".") + type.Name + (type.Arity == 0 ? "" : "." + type.Arity);

        var groups = type.GetAttributes().Select(attr => attr.AttributeClass)
            .OfType<INamedTypeSymbol>()
            .Where(attr => SymbolEqualityComparer.Default.Equals(attr.OriginalDefinition, known.BehaviorGroupAttribute))
            .Select(attr => attr.TypeArguments[0].ToDisplayString(FullyQualified)).Distinct().ToEquatableArray();
        if ((type.IsAbstract || type.IsGenericType) && groups.Count != 0)
            diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.GroupOnTemplate.Id, declLocation, type.Name));

        var model = new BehaviorDeclarationModel {
            Groups = groups,
            Namespace = ns,
            ClassName = "@" + type.Name,
            TypeParameters = type.Arity == 0 ? "" : "<" + string.Join(", ", type.TypeParameters.Select(t => "@" + t.Name)) + ">",
            ImplementationType = type.ToDisplayString(FullyQualified),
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
            IsAbstract = type.IsAbstract,
            IsSealed = type.IsSealed,
            BaseTemplateType = bases.Template?.ToDisplayString(FullyQualified),
            InheritsDescriptor = bases.InheritsDescriptor,
            HasBaseBinder = bases.Template is not null || bases.HasBinder,
            HasBaseConnector = bases.Template is not null || bases.HasConnector,
            HasBaseResolver = bases.Template is not null || bases.HasResolver,
            AutoRegister = !type.IsAbstract && !type.IsGenericType && !type.GetAttributes().Any(attribute =>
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

    private sealed class BaseInfo {
        public INamedTypeSymbol? Template;
        public bool InheritsDescriptor;
        public bool HasBinder, HasConnector, HasResolver;
        public int? Priority;
        public readonly ImmutableArray<string>.Builder Required = ImmutableArray.CreateBuilder<string>();
        public readonly ImmutableArray<string>.Builder Excluded = ImmutableArray.CreateBuilder<string>();
    }

    private static BaseInfo ReadTemplateBases(INamedTypeSymbol type, WellKnownSymbols known,
        SourceLocationModel? location, ImmutableArray<DiagnosticModel>.Builder diagnostics) {
        var result = new BaseInfo();
        for (var parent = type.BaseType; parent is not null && !SymbolEqualityComparer.Default.Equals(parent, known.BehaviorBase);
             parent = parent.BaseType) {
            var foreign = !SymbolEqualityComparer.Default.Equals(parent.ContainingAssembly, type.ContainingAssembly);
            var generated = HasAttribute(parent, known.BehaviorAttribute);
            // Only the immediate plain base receives our generated base(ctx) call.
            // A generated base in this compilation has no constructor symbol yet.
            var needsConstructor = generated ? foreign : SymbolEqualityComparer.Default.Equals(parent, type.BaseType);
            if (needsConstructor && !HasBindingConstructor(parent, foreign)) {
                diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.InvalidTemplateBase.Id, location, type.Name));
                break;
            }
            if (!generated) {
                if (foreign) {
                    foreach (var field in parent.GetMembers().OfType<IFieldSymbol>().Where(f => HasInjectionSource(f, known)))
                        diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.UngeneratedInjection.Id, location, field.ToDisplayString()));
                }

                result.HasBinder |= parent.GetMembers("BindComponents").OfType<IMethodSymbol>().Any(m => CompatibleTemplateMethod(m, "Arch.Core.Chunk", RefKind.Ref));
                result.HasConnector |= parent.GetMembers("ConnectBehaviors").OfType<IMethodSymbol>().Any(m => CompatibleTemplateMethod(m, "Arch.Behaviors.BehaviorGraph", RefKind.None));
                result.HasResolver |= parent.GetMembers("ResolveExternalDependencies").OfType<IMethodSymbol>().Any(CompatibleResolver);
                continue;
            }

            result.Template ??= parent;
            result.InheritsDescriptor |= !parent.IsAbstract;
            if (foreign) {
                var metadata = parent.GetAttributes().FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, known.BehaviorTemplateMetadataAttribute));
                var args = metadata?.ConstructorArguments ?? ImmutableArray<TypedConstant>.Empty;
                var hasTemplate = parent.GetMembers("Template").OfType<IPropertySymbol>().Any(p => p.IsStatic
                    && p.DeclaredAccessibility == Accessibility.Public && p.Type.ToDisplayString() == "Arch.Behaviors.BehaviorTemplateDescriptor"
                    && p.GetMethod?.DeclaredAccessibility == Accessibility.Public);
                if (args.Length != 5 || args[0].Value is not 2 || !hasTemplate || args[1].IsNull || args[2].IsNull
                    || !HasBindingProtocol(parent, known)) {
                    diagnostics.Add(new DiagnosticModel(BehaviorDiagnostics.InvalidTemplateBase.Id, location, type.Name));
                    break;
                }
                foreach (var value in args[1].Values) if (value.Value is ITypeSymbol component) result.Required.Add(component.ToDisplayString(FullyQualified));
                foreach (var value in args[2].Values) if (value.Value is ITypeSymbol component) result.Excluded.Add(component.ToDisplayString(FullyQualified));
                if (!result.Priority.HasValue && args[3].Value is true && args[4].Value is int p) result.Priority = p;
                continue;
            }
            result.Priority ??= ReadPriority(parent, known.BehaviorPriorityAttribute);
            result.Required.AddRange(CollectConditionComponents(parent, known.RequiresComponentAttribute, known, location, diagnostics));
            result.Excluded.AddRange(CollectConditionComponents(parent, known.ExcludesComponentAttribute, known, location, diagnostics));
            foreach (var field in parent.GetMembers().OfType<IFieldSymbol>())
                if (HasAttribute(field, known.FromComponentAttribute) && TryGetRefElement(field.Type, known.ComponentRefT, out var component))
                    result.Required.Add(component.ToDisplayString(FullyQualified));
        }
        return result;
    }

    private static bool HasBindingConstructor(INamedTypeSymbol parent, bool foreign) =>
        parent.InstanceConstructors.Any(c =>
            (AccessibleFromDerived(c) || (!foreign && c.DeclaredAccessibility is Accessibility.Internal or Accessibility.ProtectedAndInternal))
            && c.Parameters.Length == 1 && c.Parameters[0].RefKind == RefKind.None
            && c.Parameters[0].Type.ToDisplayString() == "Arch.Behaviors.BehaviorBindingContext");

    // A generated layer with no local work may inherit any of the three overrides.
    private static bool HasBindingProtocol(INamedTypeSymbol parent, WellKnownSymbols known) {
        IMethodSymbol? FindOverride(string name) {
            for (var current = parent; current is not null && !SymbolEqualityComparer.Default.Equals(current, known.BehaviorBase); current = current.BaseType) {
                var method = current.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault(m => m.IsOverride);
                if (method is not null) return method;
            }
            return null;
        }
        return FindOverride("BindComponents") is { } binder && CompatibleTemplateMethod(binder, "Arch.Core.Chunk", RefKind.Ref)
            && FindOverride("ResolveExternalDependencies") is { } resolver && CompatibleResolver(resolver)
            && FindOverride("ConnectBehaviors") is { } connector && CompatibleTemplateMethod(connector, "Arch.Behaviors.BehaviorGraph", RefKind.None);
    }

    private static bool CompatibleResolver(IMethodSymbol m) =>
        m.IsOverride && !m.IsAbstract && !m.IsSealed && AccessibleFromDerived(m) && m.Parameters.Length == 0 && m.ReturnsVoid;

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

    private static bool ContainsTypeParameter(ITypeSymbol type) => type switch {
        ITypeParameterSymbol => true,
        IArrayTypeSymbol array => ContainsTypeParameter(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Any(ContainsTypeParameter)
            || (named.ContainingType is not null && ContainsTypeParameter(named.ContainingType)),
        _ => false
    };

    private static bool TryGetRefElement(ITypeSymbol fieldType, INamedTypeSymbol? refT, out ITypeSymbol component) {
        component = null!;
        if (refT is null) return false;
        if (fieldType.NullableAnnotation != NullableAnnotation.Annotated && fieldType is INamedTypeSymbol { IsGenericType: true } named &&
            SymbolEqualityComparer.Default.Equals(named.ConstructedFrom, refT)) {
            component = named.TypeArguments[0];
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

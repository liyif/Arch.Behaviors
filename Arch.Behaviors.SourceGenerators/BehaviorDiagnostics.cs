
using System;
using Microsoft.CodeAnalysis;

namespace Arch.Behaviors.SourceGenerators;

internal static class BehaviorDiagnostics {
    private const string Category = "Arch.Behaviors";

    public static readonly DiagnosticDescriptor NotPartial = new(
        "ARCHBEHAVIOR001", "Behavior class must be partial",
        "[Behavior] class '{0}' must be declared partial so generated members can be merged in",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor NotBehaviorBase = new(
        "ARCHBEHAVIOR002", "Behavior class must derive from BehaviorBase",
        "[Behavior] class '{0}' must derive from BehaviorBase",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor AbstractOrStatic = new(
        "ARCHBEHAVIOR003", "Behavior must be sealed or an abstract template",
        "[Behavior] class '{0}' must be sealed or an abstract template, and must not be static",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor NoBehaviorContract = new(
        "ARCHBEHAVIOR004", "Behavior class implements no behavior interface",
        "[Behavior] class '{0}' does not implement any IBehavior-derived interface, so it cannot be registered",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor ComponentFieldNotComponentRef = new(
        "ARCHBEHAVIOR005", "Component field must be ComponentRef<T>",
        "[FromComponent] field '{0}' must be of type Arch.Behaviors.ComponentRef<T>",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor InjectionTargetNotBehavior = new(
        "ARCHBEHAVIOR006", "FromBehavior field must target a behavior interface",
        "[FromBehavior] field '{0}' must target an IBehavior-derived interface (optionally nullable or a collection of one)",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor ConditionTargetNotComponent = new(
        "ARCHBEHAVIOR007", "RequiresComponent/ExcludesComponent must reference a component",
        "'{0}' is not a component type; [RequiresComponent] and [ExcludesComponent] accept component types only",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor InvalidInjectionField = new(
        "ARCHBEHAVIOR008", "Injected field must be writable",
        "Injected field '{0}' must be a writable instance field", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor MultipleInjectionSources = new(
        "ARCHBEHAVIOR009", "Injected field has multiple sources",
        "Injected field '{0}' must have exactly one injection source", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor UnsupportedDeclaration = new(
        "ARCHBEHAVIOR010", "Unsupported behavior declaration",
        "Behavior '{0}' must be a top-level partial class or mutable struct. Only concrete behaviors with bound type parameters can be generic.", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor ExternalBehaviorDependency = new(
        "ARCHBEHAVIOR011", "External dependency cannot be a behavior",
        "External dependency '{0}' cannot target a behavior type", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor ReservedConstructor = new(
        "ARCHBEHAVIOR012", "Binding constructor is generated",
        "Behavior '{0}' declares the reserved BehaviorBindingContext constructor", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor ConflictingConditions = new(
        "ARCHBEHAVIOR013", "Component conditions conflict",
        "Behavior '{0}' both requires and excludes the same component", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor InvalidTemplateBase = new(
        "ARCHBEHAVIOR014", "Behavior base must be a compatible generated template",
        "Behavior '{0}' has a base that is not an abstract [Behavior] template with compatible generated metadata/methods (schema 2); rebuild its assembly with the matching generator",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor InvalidRequireAll = new(
        "ARCHBEHAVIOR015", "RequireAll needs a behavior collection",
        "[FromBehavior(RequireAll = true)] field '{0}' must be a behavior collection", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor GroupOnTemplate = new(
        "ARCHBEHAVIOR016", "Groups require a concrete behavior",
        "Template '{0}' cannot register a behavior group. Apply [BehaviorGroup<T>] to its concrete implementations.",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor UnsupportedParameter = new(
        "ARCHBEHAVIOR017", "Unsupported behavior type parameter",
        "'{0}' must bind a single closed business interface through a single-value [FromBehavior] field",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor DisposableStruct = new(
        "ARCHBEHAVIOR018", "Behavior values cannot own resources",
        "Behavior struct '{0}' cannot implement IDisposable or IAsyncDisposable",
        Category, DiagnosticSeverity.Error, true);

    public static DiagnosticDescriptor ById(string id) => id switch {
        "ARCHBEHAVIOR001" => NotPartial,
        "ARCHBEHAVIOR002" => NotBehaviorBase,
        "ARCHBEHAVIOR003" => AbstractOrStatic,
        "ARCHBEHAVIOR004" => NoBehaviorContract,
        "ARCHBEHAVIOR005" => ComponentFieldNotComponentRef,
        "ARCHBEHAVIOR006" => InjectionTargetNotBehavior,
        "ARCHBEHAVIOR007" => ConditionTargetNotComponent,
        "ARCHBEHAVIOR008" => InvalidInjectionField,
        "ARCHBEHAVIOR009" => MultipleInjectionSources,
        "ARCHBEHAVIOR010" => UnsupportedDeclaration,
        "ARCHBEHAVIOR011" => ExternalBehaviorDependency,
        "ARCHBEHAVIOR012" => ReservedConstructor,
        "ARCHBEHAVIOR013" => ConflictingConditions,
        "ARCHBEHAVIOR014" => InvalidTemplateBase,
        "ARCHBEHAVIOR015" => InvalidRequireAll,
        "ARCHBEHAVIOR016" => GroupOnTemplate,
        "ARCHBEHAVIOR017" => UnsupportedParameter,
        "ARCHBEHAVIOR018" => DisposableStruct,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };
}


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
        "ARCHBEHAVIOR003", "Behavior class must be concrete",
        "[Behavior] class '{0}' must not be abstract or static",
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
        "ARCHBEHAVIOR006", "BehaviorInjections field must target a behavior interface",
        "[FromBehavior] field '{0}' must target an IBehavior-derived interface (optionally nullable or a collection of one)",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor ConditionTargetNotComponent = new(
        "ARCHBEHAVIOR007", "RequiredComponents/ExcludedComponents must reference a component",
        "'{0}' is not a component type; [RequiresComponent] and [ExcludesComponent] accept component types only",
        Category, DiagnosticSeverity.Error, true);

    public static DiagnosticDescriptor ById(string id) => id switch {
        "ARCHBEHAVIOR001" => NotPartial,
        "ARCHBEHAVIOR002" => NotBehaviorBase,
        "ARCHBEHAVIOR003" => AbstractOrStatic,
        "ARCHBEHAVIOR004" => NoBehaviorContract,
        "ARCHBEHAVIOR005" => ComponentFieldNotComponentRef,
        "ARCHBEHAVIOR006" => InjectionTargetNotBehavior,
        "ARCHBEHAVIOR007" => ConditionTargetNotComponent,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };
}

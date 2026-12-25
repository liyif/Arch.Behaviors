namespace Arch.Behaviors.SourceGenerators;

// BehaviorDeclarationModel.cs

/// <summary>Cardinality inferred from the shape of an <c>[FromBehavior]</c> field's type.</summary>
internal enum DependencyCardinalityModel { One, Optional, Many }

/// <summary>A resolved, value-equatable snapshot of one <c>[Behavior]</c> class.</summary>
internal sealed record BehaviorDeclarationModel {
    public required string Namespace;              // "" for global namespace
    public required string ClassName;              // simple name
    public required bool IsStruct;
    public required EquatableArray<string> Parameters;
    public bool IsGeneric => Parameters.Count != 0;
    public string TypeArguments => IsGeneric ? "<" + string.Join(", ", Parameters) + ">" : "";
    public string QualifiedName => "global::" + (Namespace.Length == 0 ? "" : Namespace + ".") + ClassName;
    public string Definition => QualifiedName + (IsGeneric ? "<" + new string(',', Parameters.Count - 1) + ">" : "");
    public string MethodPrefix => IsStruct ? "void global::Arch.Behaviors.IBehaviorInstance." :
        (SameAssemblyAsBehaviorBase ? "protected internal override void " : "protected override void ");
    public required string Accessibility;          // e.g. "internal", "public"
    public required string HintName;               // dot-safe, collision-free file hint

    /// <summary>Fully-qualified names of declared business contracts and their transitive parents, excluding IBehavior.</summary>
    public required EquatableArray<string> Contracts;

    public required EquatableArray<ComponentFieldModel> ComponentBindings;
    public required EquatableArray<BehaviorInjectionFieldModel> BehaviorInjections;

    /// <summary>Fully-qualified component type names from [RequiresComponent] (components only).</summary>
    public required EquatableArray<string> RequiredComponents;

    /// <summary>Fully-qualified component type names from [ExcludesComponent] (components only).</summary>
    public required EquatableArray<string> ExcludedComponents;

    public required EquatableArray<ExternalInjectionFieldModel> ResourceInjections;
    public required EquatableArray<ExternalInjectionFieldModel> ServiceInjections;

    public required int Priority;
    public required bool AutoRegister;
    public required EquatableArray<string> Groups;
    public required bool IsTemplate;
    public required string? BaseTemplateType;
    public required bool HasPriority;

    /// <summary>
    /// True if this impl resides in the same assembly as <c>BehaviorBase</c>. When true, the emitted
    /// <c>BindComponents</c>/<c>ConnectBehaviors</c> overrides are <c>protected internal override</c> (matching
    /// <c>BehaviorBase.BindComponents</c>'s <c>protected internal abstract</c> accessibility); otherwise
    /// <c>protected override</c>, since <c>internal</c> would be unreachable from a foreign assembly.
    /// </summary>
    public required bool SameAssemblyAsBehaviorBase;
}

/// <summary>A <c>[FromComponent] ComponentRef&lt;T&gt; _field</c> declaration.</summary>
internal readonly record struct ComponentFieldModel(string FieldName, string ComponentTypeName);

/// <summary>An <c>[FromBehavior]</c> field depending on a behavior interface.</summary>
internal readonly record struct BehaviorInjectionFieldModel(
    string FieldName,
    string ContractTypeName,
    DependencyCardinalityModel Cardinality,
    bool IsArray,
    bool RequireAll,
    int ParameterIndex = -1,
    bool NullableValue = false);

/// <summary>A resource or service field assigned once during graph construction.</summary>
internal readonly record struct ExternalInjectionFieldModel(
    string FieldName,
    string TypeName,
    bool IsNullable);

/// <summary>An equatable source location, kept out of the model's hot path but usable for diagnostics.</summary>
internal readonly record struct SourceLocationModel(string FilePath, int StartLine, int StartChar, int Length) {
    public static SourceLocationModel? From(Microsoft.CodeAnalysis.Location location) {
        if (location.SourceTree is null) return null;
        var span = location.GetLineSpan();
        var text = location.SourceSpan;
        return new SourceLocationModel(
            span.Path, span.StartLinePosition.Line, span.StartLinePosition.Character, text.Length);
    }

    public Microsoft.CodeAnalysis.Location ToLocation() =>
        Microsoft.CodeAnalysis.Location.Create(
            FilePath,
            new Microsoft.CodeAnalysis.Text.TextSpan(0, Length),
            new Microsoft.CodeAnalysis.Text.LinePositionSpan(
                new Microsoft.CodeAnalysis.Text.LinePosition(StartLine, StartChar),
                new Microsoft.CodeAnalysis.Text.LinePosition(StartLine, StartChar + Length)));
}

/// <summary>What extraction hands to the pipeline: an optional model plus any diagnostics to report.</summary>
internal readonly record struct BehaviorExtractionResult(
    BehaviorDeclarationModel? Model,
    EquatableArray<DiagnosticModel> Diagnostics);

/// <summary>An equatable diagnostic payload (DiagnosticDescriptor + Location aren't safe to cache).</summary>
internal readonly record struct DiagnosticModel(string DescriptorId, SourceLocationModel? Location, string MessageArg) {
    public Microsoft.CodeAnalysis.Diagnostic ToDiagnostic() {
        var descriptor = BehaviorDiagnostics.ById(DescriptorId);
        var loc = Location?.ToLocation() ?? Microsoft.CodeAnalysis.Location.None;
        return Microsoft.CodeAnalysis.Diagnostic.Create(descriptor, loc, MessageArg);
    }
}

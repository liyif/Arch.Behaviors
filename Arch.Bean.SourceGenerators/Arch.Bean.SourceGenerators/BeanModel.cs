namespace Arch.Bean.SourceGenerators;

// BeanModel.cs

/// <summary>Cardinality inferred from the shape of an <c>[Autowired]</c> field's type.</summary>
internal enum Cardinality { One, Optional, Many }

/// <summary>A resolved, value-equatable snapshot of one <c>[Bean]</c> class.</summary>
internal sealed record BeanModel {
    public required string Namespace;              // "" for global namespace
    public required string ClassName;              // simple name
    public required string Accessibility;          // e.g. "internal", "public"
    public required string HintName;               // dot-safe, collision-free file hint

    /// <summary>Fully-qualified names of the IBean-derived interfaces the class declares.</summary>
    public required EquatableArray<string> ImplementedInterfaces;

    public required EquatableArray<ComponentField> Components;
    public required EquatableArray<AutowiredField> Autowired;

    /// <summary>Fully-qualified component type names from [Require] (components only).</summary>
    public required EquatableArray<string> RequireComponents;

    /// <summary>Fully-qualified component type names from [Except] (components only).</summary>
    public required EquatableArray<string> ExceptComponents;
    
    public required EquatableArray<ResourceField> Resources;

    public required int Priority;

    /// <summary>
    /// True if this impl resides in the same assembly as <c>BeanBase</c>. When true, the emitted
    /// <c>Bind</c>/<c>Wire</c> overrides are <c>protected internal override</c> (matching
    /// <c>BeanBase.Bind</c>'s <c>protected internal abstract</c> accessibility); otherwise
    /// <c>protected override</c>, since <c>internal</c> would be unreachable from a foreign assembly.
    /// </summary>
    public required bool SameAssemblyAsBeanBase;
}

/// <summary>A <c>[Component] Ref&lt;T&gt; _field</c> declaration.</summary>
internal readonly record struct ComponentField(string FieldName, string ComponentTypeFq);

/// <summary>An <c>[Autowired]</c> field depending on a bean interface.</summary>
internal readonly record struct AutowiredField(
    string FieldName,
    string InterfaceFq,
    Cardinality Cardinality,
    bool IsArray);   // Many + array target → needs .ToArray() at the assignment site

/// <summary>A <c>[Resource]</c> field pulling a world-scoped object from the Beans resource store.</summary>
internal readonly record struct ResourceField(
    string FieldName,
    string ResourceTypeFq,
    bool IsNullable);   // drives whether a null-forgiving '!' is emitted

/// <summary>An equatable source location, kept out of the model's hot path but usable for diagnostics.</summary>
internal readonly record struct LocationInfo(string FilePath, int StartLine, int StartChar, int Length) {
    public static LocationInfo? From(Microsoft.CodeAnalysis.Location location) {
        if (location.SourceTree is null) return null;
        var span = location.GetLineSpan();
        var text = location.SourceSpan;
        return new LocationInfo(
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
internal readonly record struct BeanExtraction(
    BeanModel? Model,
    EquatableArray<DiagnosticInfo> Diagnostics);

/// <summary>An equatable diagnostic payload (DiagnosticDescriptor + Location aren't safe to cache).</summary>
internal readonly record struct DiagnosticInfo(string DescriptorId, LocationInfo? Location, string MessageArg) {
    public Microsoft.CodeAnalysis.Diagnostic ToDiagnostic() {
        var descriptor = Diagnostics.ById(DescriptorId);
        var loc = Location?.ToLocation() ?? Microsoft.CodeAnalysis.Location.None;
        return Microsoft.CodeAnalysis.Diagnostic.Create(descriptor, loc, MessageArg);
    }
}
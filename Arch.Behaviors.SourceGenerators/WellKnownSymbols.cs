// WellKnownSymbols.cs
using Microsoft.CodeAnalysis;

namespace Arch.Behaviors.SourceGenerators;

/// <summary>Symbols the extractor needs, resolved once per compilation.</summary>
internal sealed class WellKnownSymbols {
    public required INamedTypeSymbol? IBehavior;
    public required INamedTypeSymbol? IBehaviorInstance;
    public required INamedTypeSymbol? BehaviorBase;
    public required INamedTypeSymbol? ComponentRefT;
    public required INamedTypeSymbol? BehaviorAttribute;
    public required INamedTypeSymbol? BehaviorGroupAttribute;
    public required INamedTypeSymbol? BehaviorTemplateMetadataAttribute;
    public required INamedTypeSymbol? RequiresComponentAttribute;
    public required INamedTypeSymbol? ExcludesComponentAttribute;
    public required INamedTypeSymbol? BehaviorPriorityAttribute;
    public required INamedTypeSymbol? FromComponentAttribute;
    public required INamedTypeSymbol? FromBehaviorAttribute;
    public required INamedTypeSymbol? FromResourceAttribute;
    public required INamedTypeSymbol? FromServiceAttribute;

    // Collection interfaces used to detect Many-cardinality autowiring.
    public required INamedTypeSymbol? IEnumerableT;
    public required INamedTypeSymbol? IReadOnlyListT;

    public static WellKnownSymbols From(Compilation c) => new() {
        IBehaviorInstance = c.GetTypeByMetadataName("Arch.Behaviors.IBehaviorInstance"),
        IBehavior = c.GetTypeByMetadataName("Arch.Behaviors.IBehavior"),
        BehaviorBase = c.GetTypeByMetadataName("Arch.Behaviors.BehaviorBase"),
        ComponentRefT = c.GetTypeByMetadataName("Arch.Behaviors.ComponentRef`1"),
        BehaviorTemplateMetadataAttribute = c.GetTypeByMetadataName("Arch.Behaviors.Attributes.BehaviorTemplateMetadataAttribute"),
        BehaviorGroupAttribute = c.GetTypeByMetadataName("Arch.Behaviors.Attributes.BehaviorGroupAttribute`1"),
        BehaviorAttribute = c.GetTypeByMetadataName("Arch.Behaviors.Attributes.BehaviorAttribute"),
        RequiresComponentAttribute = c.GetTypeByMetadataName("Arch.Behaviors.Attributes.RequiresComponentAttribute"),
        ExcludesComponentAttribute = c.GetTypeByMetadataName("Arch.Behaviors.Attributes.ExcludesComponentAttribute"),
        BehaviorPriorityAttribute = c.GetTypeByMetadataName("Arch.Behaviors.Attributes.BehaviorPriorityAttribute"),
        FromComponentAttribute = c.GetTypeByMetadataName("Arch.Behaviors.Attributes.FromComponentAttribute"),
        FromBehaviorAttribute = c.GetTypeByMetadataName("Arch.Behaviors.Attributes.FromBehaviorAttribute"),
        FromResourceAttribute = c.GetTypeByMetadataName("Arch.Behaviors.Attributes.FromResourceAttribute"),
        FromServiceAttribute = c.GetTypeByMetadataName("Arch.Behaviors.Attributes.FromServiceAttribute"),
        IEnumerableT = c.GetTypeByMetadataName("System.Collections.Generic.IEnumerable`1"),
        IReadOnlyListT = c.GetTypeByMetadataName("System.Collections.Generic.IReadOnlyList`1"),
    };
}

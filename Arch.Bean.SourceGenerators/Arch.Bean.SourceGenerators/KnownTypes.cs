// KnownTypes.cs
using Microsoft.CodeAnalysis;

namespace Arch.Bean.SourceGenerators;

/// <summary>Symbols the extractor needs, resolved once per compilation.</summary>
internal sealed class KnownTypes {
    public required INamedTypeSymbol? IBean;
    public required INamedTypeSymbol? BeanBase;
    public required INamedTypeSymbol? RefT;
    public required INamedTypeSymbol? BeanAttribute;
    public required INamedTypeSymbol? RequireAttribute;
    public required INamedTypeSymbol? ExceptAttribute;
    public required INamedTypeSymbol? PriorityAttribute;
    public required INamedTypeSymbol? ComponentAttribute;
    public required INamedTypeSymbol? AutowiredAttribute;
    public required INamedTypeSymbol? ResourceAttribute;

    // Collection interfaces used to detect Many-cardinality autowiring.
    public required INamedTypeSymbol? IEnumerableT;
    public required INamedTypeSymbol? IReadOnlyListT;

    public static KnownTypes From(Compilation c) => new() {
        IBean = c.GetTypeByMetadataName("Arch.Bean.IBean"),
        BeanBase = c.GetTypeByMetadataName("Arch.Bean.BeanBase"),
        RefT = c.GetTypeByMetadataName("Arch.Bean.Ref`1"),
        BeanAttribute = c.GetTypeByMetadataName("Arch.Bean.Attributes.BeanAttribute"),
        RequireAttribute = c.GetTypeByMetadataName("Arch.Bean.Attributes.RequireAttribute"),
        ExceptAttribute = c.GetTypeByMetadataName("Arch.Bean.Attributes.ExceptAttribute"),
        PriorityAttribute = c.GetTypeByMetadataName("Arch.Bean.Attributes.PriorityAttribute"),
        ComponentAttribute = c.GetTypeByMetadataName("Arch.Bean.Attributes.ComponentAttribute"),
        AutowiredAttribute = c.GetTypeByMetadataName("Arch.Bean.Attributes.AutowiredAttribute"),
        ResourceAttribute = c.GetTypeByMetadataName("Arch.Bean.Attributes.ResourceAttribute"),
        IEnumerableT = c.GetTypeByMetadataName("System.Collections.Generic.IEnumerable`1"),
        IReadOnlyListT = c.GetTypeByMetadataName("System.Collections.Generic.IReadOnlyList`1"),
    };
}
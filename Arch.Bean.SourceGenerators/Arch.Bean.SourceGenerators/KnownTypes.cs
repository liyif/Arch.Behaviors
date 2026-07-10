// KnownTypes.cs
using System.Collections.Generic;
using Arch.Bean;
using Arch.Bean.Attributes;
using Arch.Core;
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

    // Collection interfaces used to detect Many-cardinality autowiring.
    public required INamedTypeSymbol? IEnumerableT;
    public required INamedTypeSymbol? IReadOnlyListT;

    public static KnownTypes From(Compilation c) => new() {
        IBean = c.GetTypeByMetadataName(typeof(IBean).FullName!),
        BeanBase = c.GetTypeByMetadataName(typeof(BeanBase).FullName!),
        RefT = c.GetTypeByMetadataName(typeof(Ref<>).FullName!),
        BeanAttribute = c.GetTypeByMetadataName(typeof(BeanAttribute).FullName!),
        RequireAttribute = c.GetTypeByMetadataName(typeof(RequireAttribute).FullName!),
        ExceptAttribute = c.GetTypeByMetadataName(typeof(ExceptAttribute).FullName!),
        PriorityAttribute = c.GetTypeByMetadataName(typeof(PriorityAttribute).FullName!),
        ComponentAttribute = c.GetTypeByMetadataName(typeof(ComponentAttribute).FullName!),
        AutowiredAttribute = c.GetTypeByMetadataName(typeof(AutowiredAttribute).FullName!),
        IEnumerableT = c.GetTypeByMetadataName(typeof(IEnumerable<>).FullName!),
        IReadOnlyListT = c.GetTypeByMetadataName(typeof(IReadOnlyList<>).FullName!),
    };
}
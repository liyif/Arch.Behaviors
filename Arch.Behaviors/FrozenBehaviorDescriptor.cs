#region

#endregion

namespace Arch.Behaviors;

internal readonly record struct FrozenRegisteredType(Type Type, int Id, Func<IBehavior[], object>? CollectionFactory = null) {
    internal static FrozenRegisteredType From(RegisteredType type) => new(type.Type, type.Id, type.CollectionFactory);
    internal RegisteredType Export() => new() { Type = Type, Id = Id, CollectionFactory = CollectionFactory };
}

internal readonly record struct FrozenComponentDependency(
    FrozenRegisteredType ComponentType, string FieldName, Type DeclaringType);
internal readonly record struct FrozenBehaviorDependency(
    FrozenRegisteredType InterfaceType, DependencyCardinality Cardinality, string FieldName, Type DeclaringType, bool RequireAll, int ParameterIndex = -1);
internal readonly record struct FrozenExternalDependency(
    Type DependencyType, string FieldName, DependencySource Source, bool IsOptional, Type DeclaringType);

/// <summary>Immutable execution metadata. Mutable declarations only enter and leave by value copies.</summary>
internal sealed record FrozenBehaviorDescriptor {
    internal FrozenBehaviorDescriptor(BehaviorDescriptor declaration) {
        Type = declaration.Type;
        Factory = declaration.Factory;
        Priority = declaration.Priority;
        SchemaVersion = declaration.SchemaVersion;
        Contracts = Array.AsReadOnly(declaration.Contracts.Select(FrozenRegisteredType.From).Distinct().ToArray());
        RequiredComponents = Array.AsReadOnly(declaration.RequiredComponents.Select(FrozenRegisteredType.From).ToArray());
        ExcludedComponents = Array.AsReadOnly(declaration.ExcludedComponents.Select(FrozenRegisteredType.From).ToArray());
        ComponentDependencies = Array.AsReadOnly(declaration.ComponentDependencies.Select(x =>
            new FrozenComponentDependency(FrozenRegisteredType.From(x.ComponentType), x.FieldName, x.DeclaringType!)).ToArray());
        BehaviorDependencies = Array.AsReadOnly(declaration.BehaviorDependencies.Select(x =>
            new FrozenBehaviorDependency(FrozenRegisteredType.From(x.InterfaceType), x.Cardinality, x.FieldName, x.DeclaringType!, x.RequireAll, x.ParameterIndex)).ToArray());
        ExternalDependencies = Array.AsReadOnly(declaration.ExternalDependencies.Select(x =>
            new FrozenExternalDependency(x.DependencyType, x.FieldName, x.Source, x.IsOptional, x.DeclaringType!)).ToArray());
    }

    internal Type Type { get; private init; }
    internal Func<BehaviorBindingContext, IBehaviorInstance> Factory { get; }
    internal int Priority { get; }
    internal int SchemaVersion { get; }
    internal IReadOnlyList<FrozenRegisteredType> Contracts { get; }
    internal IReadOnlyList<FrozenRegisteredType> RequiredComponents { get; }
    internal IReadOnlyList<FrozenRegisteredType> ExcludedComponents { get; }
    internal IReadOnlyList<FrozenComponentDependency> ComponentDependencies { get; private init; }
    internal IReadOnlyList<FrozenBehaviorDependency> BehaviorDependencies { get; private init; }
    internal IReadOnlyList<FrozenExternalDependency> ExternalDependencies { get; private init; }

    internal Func<BehaviorBindingContext, IBehaviorInstance>? ClosedFactory { get; private init; }

    // Keep the caller's factory (including wrappers) and share immutable metadata.
    // Inherited template fields retain the type that originally declared them.
    internal FrozenBehaviorDescriptor Close(Type closed, Func<BehaviorBindingContext, IBehaviorInstance> factory) =>
        this with {
            Type = closed, ClosedFactory = factory,
            ComponentDependencies = Array.AsReadOnly(ComponentDependencies.Select(x =>
                x.DeclaringType == Type ? x with { DeclaringType = closed } : x).ToArray()),
            BehaviorDependencies = Array.AsReadOnly(BehaviorDependencies.Select(x =>
                x.DeclaringType == Type ? x with { DeclaringType = closed } : x).ToArray()),
            ExternalDependencies = Array.AsReadOnly(ExternalDependencies.Select(x =>
                x.DeclaringType == Type ? x with { DeclaringType = closed } : x).ToArray())
        };

    internal BehaviorDescriptor Export() => new() {
        Type = Type,
        Factory = Factory,
        Priority = Priority,
        SchemaVersion = SchemaVersion,
        Contracts = Array.AsReadOnly(Contracts.Select(x => x.Export()).ToArray()),
        RequiredComponents = Array.AsReadOnly(RequiredComponents.Select(x => x.Export()).ToArray()),
        ExcludedComponents = Array.AsReadOnly(ExcludedComponents.Select(x => x.Export()).ToArray()),
        ComponentDependencies = Array.AsReadOnly(ComponentDependencies.Select(x => new ComponentDependency {
            ComponentType = x.ComponentType.Export(), FieldName = x.FieldName, DeclaringType = x.DeclaringType
        }).ToArray()),
        BehaviorDependencies = Array.AsReadOnly(BehaviorDependencies.Select(x => new BehaviorDependency {
            InterfaceType = x.InterfaceType.Export(), FieldName = x.FieldName, DeclaringType = x.DeclaringType,
            ParameterIndex = x.ParameterIndex, RequireAll = x.RequireAll, Cardinality = x.Cardinality
        }).ToArray()),
        ExternalDependencies = Array.AsReadOnly(ExternalDependencies.Select(x => new ExternalDependency {
            DependencyType = x.DependencyType, FieldName = x.FieldName, DeclaringType = x.DeclaringType,
            Source = x.Source, IsOptional = x.IsOptional
        }).ToArray())
    };
}

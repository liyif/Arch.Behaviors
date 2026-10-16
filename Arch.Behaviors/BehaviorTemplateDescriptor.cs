#region

#endregion

namespace Arch.Behaviors;

/// <summary>Generated local declarations; Create freezes them before exporting template metadata.</summary>
public sealed record BehaviorTemplateDeclaration {
    public int SchemaVersion;
    public required Type Type;
    public int Priority;
    public IReadOnlyList<RegisteredType> Contracts = Array.Empty<RegisteredType>();
    public IReadOnlyList<RegisteredType> RequiredComponents = Array.Empty<RegisteredType>();
    public IReadOnlyList<RegisteredType> ExcludedComponents = Array.Empty<RegisteredType>();
    public IReadOnlyList<ComponentDependency> ComponentDependencies = Array.Empty<ComponentDependency>();
    public IReadOnlyList<BehaviorDependency> BehaviorDependencies = Array.Empty<BehaviorDependency>();
    public IReadOnlyList<ExternalDependency> ExternalDependencies = Array.Empty<ExternalDependency>();
}

/// <summary>Immutable generated template metadata. Templates have no factory and never register.</summary>
public sealed class BehaviorTemplateDescriptor {
    public const int CurrentSchemaVersion = 2;
    private readonly FrozenRegisteredType[] _contracts, _required, _excluded;
    private readonly FrozenComponentDependency[] _components;
    private readonly FrozenBehaviorDependency[] _behaviors;
    private readonly FrozenExternalDependency[] _externals;

    private BehaviorTemplateDescriptor(BehaviorTemplateDeclaration local, BehaviorTemplateDescriptor? parent) {
        if (local.SchemaVersion != CurrentSchemaVersion)
            throw new ArgumentException($"Template '{local.Type}' schema {local.SchemaVersion} does not match {CurrentSchemaVersion}; rebuild its assembly with the matching generator.");
        if (!local.Type.IsAbstract || local.Type.ContainsGenericParameters || !typeof(BehaviorBase).IsAssignableFrom(local.Type))
            throw new ArgumentException("Behavior templates must be abstract, non-generic BehaviorBase types.");
        if (local.Type.BaseType != (parent?.TemplateType ?? typeof(BehaviorBase)))
            throw new ArgumentException("Template metadata must include its immediate generated base template.");
        TemplateType = local.Type;
        Priority = local.Priority;
        _contracts = (parent?._contracts ?? Array.Empty<FrozenRegisteredType>()).Concat(local.Contracts.Select(FrozenRegisteredType.From)).Distinct().ToArray();
        _required = (parent?._required ?? Array.Empty<FrozenRegisteredType>()).Concat(local.RequiredComponents.Select(FrozenRegisteredType.From)).Distinct().ToArray();
        _excluded = (parent?._excluded ?? Array.Empty<FrozenRegisteredType>()).Concat(local.ExcludedComponents.Select(FrozenRegisteredType.From)).Distinct().ToArray();
        _components = (parent?._components ?? Array.Empty<FrozenComponentDependency>()).Concat(local.ComponentDependencies.Select(x =>
            new FrozenComponentDependency(FrozenRegisteredType.From(x.ComponentType), x.FieldName, x.DeclaringType ?? local.Type))).ToArray();
        _behaviors = (parent?._behaviors ?? Array.Empty<FrozenBehaviorDependency>()).Concat(local.BehaviorDependencies.Select(x =>
            new FrozenBehaviorDependency(FrozenRegisteredType.From(x.InterfaceType), x.Cardinality, x.FieldName, x.DeclaringType ?? local.Type, x.RequireAll))).ToArray();
        _externals = (parent?._externals ?? Array.Empty<FrozenExternalDependency>()).Concat(local.ExternalDependencies.Select(x =>
            new FrozenExternalDependency(x.DependencyType, x.FieldName, x.Source, x.IsOptional, x.DeclaringType ?? local.Type))).ToArray();
        Contracts = Array.AsReadOnly(_contracts.Select(x => x.Type).ToArray());
        RequiredComponents = Array.AsReadOnly(_required.Concat(_components.Select(x => x.ComponentType)).Select(x => x.Type).Distinct().ToArray());
        ExcludedComponents = Array.AsReadOnly(_excluded.Select(x => x.Type).ToArray());
        Dependencies = Array.AsReadOnly(_components.Select(x => new BehaviorDependencyReport(x.DeclaringType, x.FieldName,
                x.ComponentType.Type, DependencySource.Component))
            .Concat(_behaviors.Select(x => new BehaviorDependencyReport(x.DeclaringType, x.FieldName, x.InterfaceType.Type,
                DependencySource.Behavior, x.Cardinality == DependencyCardinality.Optional, x.Cardinality, x.RequireAll)))
            .Concat(_externals.Select(x => new BehaviorDependencyReport(x.DeclaringType, x.FieldName, x.DependencyType, x.Source, x.IsOptional))).ToArray());
    }

    public Type TemplateType { get; }
    public int SchemaVersion => CurrentSchemaVersion;
    public int Priority { get; }
    public IReadOnlyList<Type> Contracts { get; }
    public IReadOnlyList<Type> RequiredComponents { get; }
    public IReadOnlyList<Type> ExcludedComponents { get; }
    public IReadOnlyList<BehaviorDependencyReport> Dependencies { get; }

    public static BehaviorTemplateDescriptor Create(BehaviorTemplateDeclaration declaration, BehaviorTemplateDescriptor? parent = null) =>
        new(declaration ?? throw new ArgumentNullException(nameof(declaration)), parent);

    public static BehaviorDescriptor Apply(BehaviorTemplateDescriptor parent, BehaviorDescriptor local) {
        if (parent is null) throw new ArgumentNullException(nameof(parent));
        if (local is null) throw new ArgumentNullException(nameof(local));
        if (local.Type.BaseType != parent.TemplateType)
            throw new ArgumentException("Concrete descriptor must compose its immediate generated base template.");
        return local with {
            Contracts = parent._contracts.Select(x => x.Export()).Concat(local.Contracts).ToArray(),
            RequiredComponents = parent._required.Select(x => x.Export()).Concat(local.RequiredComponents).ToArray(),
            ExcludedComponents = parent._excluded.Select(x => x.Export()).Concat(local.ExcludedComponents).ToArray(),
            ComponentDependencies = parent._components.Select(x => new ComponentDependency {
                ComponentType = x.ComponentType.Export(), FieldName = x.FieldName, DeclaringType = x.DeclaringType
            }).Concat(local.ComponentDependencies).ToArray(),
            BehaviorDependencies = parent._behaviors.Select(x => new BehaviorDependency {
                InterfaceType = x.InterfaceType.Export(), FieldName = x.FieldName, DeclaringType = x.DeclaringType, RequireAll = x.RequireAll, Cardinality = x.Cardinality
            }).Concat(local.BehaviorDependencies).ToArray(),
            ExternalDependencies = parent._externals.Select(x => new ExternalDependency {
                DependencyType = x.DependencyType, FieldName = x.FieldName, DeclaringType = x.DeclaringType,
                Source = x.Source, IsOptional = x.IsOptional
            }).Concat(local.ExternalDependencies).ToArray()
        };
    }
}

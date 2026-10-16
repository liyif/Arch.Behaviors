#region

#endregion

namespace Arch.Behaviors;

public enum BehaviorResolutionStatus { None, Unique, Ambiguous }
public enum BehaviorExclusionReason { MissingComponent, ExcludedComponentPresent, MissingRequiredBehavior }

/// <summary>A factory-free, immutable explanation of one archetype's behavior resolution.</summary>
public sealed class BehaviorResolutionReport {
    internal BehaviorResolutionReport(IEnumerable<Type> components,
        IEnumerable<BehaviorImplementationReport> implementations, IEnumerable<BehaviorContractReport> contracts,
        IEnumerable<BehaviorResolutionProblem> problems,
        IEnumerable<BehaviorAssemblyIssue>? staticIssues = null, IEnumerable<BehaviorStrongDependency>? strongDependencies = null) {
        StaticIssues = Array.AsReadOnly((staticIssues ?? Array.Empty<BehaviorAssemblyIssue>()).ToArray());
        StrongDependencies = Array.AsReadOnly((strongDependencies ?? Array.Empty<BehaviorStrongDependency>()).ToArray());
        Components = Array.AsReadOnly(components.ToArray());
        Implementations = Array.AsReadOnly(implementations.ToArray());
        Contracts = Array.AsReadOnly(contracts.ToArray());
        Problems = Array.AsReadOnly(problems.ToArray());
    }

    public IReadOnlyList<Type> Components { get; }
    public IReadOnlyList<BehaviorImplementationReport> Implementations { get; }
    public IReadOnlyList<BehaviorContractReport> Contracts { get; }
    public IReadOnlyList<BehaviorResolutionProblem> Problems { get; }
    /// <summary>A healthy subset can be published even when individual implementations are blocked.</summary>
    public bool CanInstantiate => true;
    public IReadOnlyList<BehaviorAssemblyIssue> StaticIssues { get; }
    public IReadOnlyList<BehaviorStrongDependency> StrongDependencies { get; }
    public bool HasAmbiguities => Contracts.Any(x => x.Status == BehaviorResolutionStatus.Ambiguous);
}

public sealed class BehaviorImplementationReport {
    internal BehaviorImplementationReport(FrozenBehaviorDescriptor descriptor, bool applicable,
        IEnumerable<BehaviorExclusionReport> exclusions, IEnumerable<BehaviorDependencyReport> dependencies) {
        ImplementationType = descriptor.Type;
        IsApplicable = applicable;
        Priority = descriptor.Priority;
        RequiredComponents = Array.AsReadOnly(descriptor.RequiredComponents
            .Concat(descriptor.ComponentDependencies.Select(x => x.ComponentType)).Select(x => x.Type).Distinct().ToArray());
        ExcludedComponents = Array.AsReadOnly(descriptor.ExcludedComponents.Select(x => x.Type).Distinct().ToArray());
        Exclusions = Array.AsReadOnly(exclusions.ToArray());
        Dependencies = Array.AsReadOnly(dependencies.ToArray());
    }

    public Type ImplementationType { get; }
    public bool IsApplicable { get; }
    public int Priority { get; }
    public IReadOnlyList<Type> RequiredComponents { get; }
    public IReadOnlyList<Type> ExcludedComponents { get; }
    public IReadOnlyList<BehaviorExclusionReport> Exclusions { get; }
    public IReadOnlyList<BehaviorDependencyReport> Dependencies { get; }
}

public sealed class BehaviorExclusionReport {
    internal BehaviorExclusionReport(BehaviorExclusionReason reason, Type dependencyType, string? fieldName,
        IEnumerable<Type>? providers = null) {
        Reason = reason;
        DependencyType = dependencyType;
        FieldName = fieldName;
        RegisteredProviders = Array.AsReadOnly((providers ?? Array.Empty<Type>()).ToArray());
    }

    public BehaviorExclusionReason Reason { get; }
    public Type DependencyType { get; }
    public string? FieldName { get; }
    /// <summary>Provider types link to their own implementation reports without recursive object cycles.</summary>
    public IReadOnlyList<Type> RegisteredProviders { get; }
}

public sealed class BehaviorDependencyReport {
    internal BehaviorDependencyReport(Type declaringType, string fieldName, Type dependencyType,
        DependencySource source, bool optional = false, DependencyCardinality? cardinality = null, bool requireAll = false) {
        DeclaringType = declaringType;
        FieldName = fieldName;
        DependencyType = dependencyType;
        Source = source;
        IsOptional = optional;
        Cardinality = cardinality;
        RequireAll = requireAll;
    }

    public Type DeclaringType { get; }
    public string FieldName { get; }
    public Type DependencyType { get; }
    public DependencySource Source { get; }
    public bool IsOptional { get; }
    public DependencyCardinality? Cardinality { get; }
    public bool RequireAll { get; }
}

public sealed class BehaviorContractReport {
    internal BehaviorContractReport(Type contractType, BehaviorResolutionStatus status, Type? selected,
        IEnumerable<BehaviorImplementationReport> candidates, IEnumerable<Type> registeredProviders) {
        ContractType = contractType;
        Status = status;
        SelectedImplementationType = selected;
        Candidates = Array.AsReadOnly(candidates.ToArray());
        RegisteredProviders = Array.AsReadOnly(registeredProviders.ToArray());
    }

    public Type ContractType { get; }
    public BehaviorResolutionStatus Status { get; }
    public Type? SelectedImplementationType { get; }
    public IReadOnlyList<BehaviorImplementationReport> Candidates { get; }
    public IReadOnlyList<Type> RegisteredProviders { get; }
}

public sealed class BehaviorResolutionProblem {
    internal BehaviorResolutionProblem(Type implementation, Type declaringType, string field, Type contract,
        IEnumerable<Type> candidates) {
        ImplementationType = implementation;
        DeclaringType = declaringType;
        FieldName = field;
        ContractType = contract;
        Candidates = Array.AsReadOnly(candidates.ToArray());
    }
    public Type ImplementationType { get; }
    public Type DeclaringType { get; }
    public string FieldName { get; }
    public Type ContractType { get; }
    public IReadOnlyList<Type> Candidates { get; }
    public override string ToString() => $"{ImplementationType}: {DeclaringType}.{FieldName} requires unique {ContractType}; candidates: {string.Join(", ", Candidates.Select(x => x.FullName))}";
}

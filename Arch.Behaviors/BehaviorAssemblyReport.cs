#region

#endregion

namespace Arch.Behaviors;

public enum BehaviorAvailability { Missing, Ambiguous, Unavailable, Ready }
public enum BehaviorHealth { Complete, Degraded }
public enum BehaviorIssueKind { AmbiguousDependency, MissingResource, Construction, ExternalDependency, StrongDependency, OptionalDependency, ManyDependency, Cleanup, GenericClosure }

/// <summary>One failure or field degradation. Provider links form a bounded diagnostic graph.</summary>
public sealed record BehaviorAssemblyIssue(
    Type ImplementationType, BehaviorIssueKind Kind, string Phase,
    Type? DeclaringType = null, string? FieldName = null, Type? DependencyType = null,
    Type? ProviderType = null, Exception? Error = null, bool Retryable = false) {
    public string? TypeParameter { get; init; }
    public string? ClosureFailure { get; init; }
}

public sealed record BehaviorStrongDependency(Type ConsumerType, Type ProviderType, Type DeclaringType, string FieldName);
public sealed record BehaviorExternalField(Type ImplementationType, Type DeclaringType, string FieldName);

/// <summary>Immutable observations from one assembly attempt; contains no behavior instances.</summary>
public sealed class BehaviorAssemblyReport {
    internal BehaviorAssemblyReport(BehaviorResolutionReport plan, IEnumerable<Type> ready,
        IEnumerable<BehaviorAssemblyIssue> issues, IEnumerable<BehaviorExternalField> optionalFields) {
        Plan = plan;
        ReadyImplementations = Array.AsReadOnly(ready.ToArray());
        Issues = Array.AsReadOnly(issues.ToArray());
        ResolvedOptionalExternalFields = Array.AsReadOnly(optionalFields.ToArray());
    }
    public BehaviorResolutionReport Plan { get; }
    public IReadOnlyList<Type> ReadyImplementations { get; }
    public IReadOnlyList<BehaviorAssemblyIssue> Issues { get; }
    public IReadOnlyList<BehaviorExternalField> ResolvedOptionalExternalFields { get; }
    public BehaviorHealth Health => Issues.Count == 0 ? BehaviorHealth.Complete : BehaviorHealth.Degraded;
    public bool CanRetry => Issues.Any(x => x.Retryable);
    public BehaviorAvailability GetBehaviorStatus<TContract>() where TContract : IBehavior => GetBehaviorStatus(typeof(TContract));
    public BehaviorAvailability GetBehaviorStatus(Type contractType) {
        var contract = Plan.Contracts.FirstOrDefault(x => x.ContractType == contractType);
        return contract?.Status switch {
            BehaviorResolutionStatus.Unique => ReadyImplementations.Contains(contract.SelectedImplementationType!)
                ? BehaviorAvailability.Ready : BehaviorAvailability.Unavailable,
            BehaviorResolutionStatus.Ambiguous => BehaviorAvailability.Ambiguous,
            _ => BehaviorAvailability.Missing
        };
    }
    internal bool Improves(BehaviorAssemblyReport old) =>
        old.ReadyImplementations.All(ReadyImplementations.Contains) &&
        old.ResolvedOptionalExternalFields.All(ResolvedOptionalExternalFields.Contains) &&
        (ReadyImplementations.Count > old.ReadyImplementations.Count || ResolvedOptionalExternalFields.Count > old.ResolvedOptionalExternalFields.Count);
}

/// <summary>Preparation distinguishes static validation from actual instance observations.</summary>
public sealed class BehaviorPreparationReport {
    internal BehaviorPreparationReport(BehaviorResolutionReport plan, int created, IEnumerable<BehaviorAssemblyReport> observed,
        IEnumerable<Exception>? notifications = null) {
        Plan = plan;
        CreatedCount = created;
        Graphs = Array.AsReadOnly(observed.ToArray());
        NotificationErrors = Array.AsReadOnly((notifications ?? Array.Empty<Exception>()).ToArray());
    }
    public BehaviorResolutionReport Plan { get; }
    public int CreatedCount { get; }
    public IReadOnlyList<BehaviorAssemblyReport> Graphs { get; }
    public IReadOnlyList<Exception> NotificationErrors { get; }
    public bool HasObservations => Graphs.Count != 0;
    public BehaviorPreparationReport RequireReady<TContract>() where TContract : IBehavior {
        if (!HasObservations || Graphs.Any(x => x.GetBehaviorStatus<TContract>() != BehaviorAvailability.Ready))
            throw new InvalidOperationException($"Required capability '{typeof(TContract)}' is not Ready in every observed graph (observed: {Graphs.Count}).");
        return this;
    }
    public BehaviorPreparationReport ThrowIfIncomplete() {
        if (!HasObservations || Plan.StaticIssues.Count != 0 || Graphs.Any(x => x.Health != BehaviorHealth.Complete))
            throw new InvalidOperationException("Behavior preparation is incomplete; inspect the preparation report (zero observations do not validate services).");
        return this;
    }
}

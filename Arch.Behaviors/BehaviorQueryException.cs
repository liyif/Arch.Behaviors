#region

#endregion

namespace Arch.Behaviors;

/// <summary>A failed single-value query, including the immutable plan for full candidate diagnostics.</summary>
public sealed class BehaviorQueryException : InvalidOperationException {
    internal BehaviorQueryException(int contractId, BehaviorAvailability availability, BehaviorResolutionReport report, BehaviorAssemblyReport? assembly = null)
        : base(MessageFor(contractId, availability, report)) {
        ContractType = BehaviorCatalog.GetContractType(contractId);
        ContractId = contractId;
        Availability = availability;
        AssemblyReport = assembly;
        Status = availability == BehaviorAvailability.Ambiguous ? BehaviorResolutionStatus.Ambiguous
            : availability == BehaviorAvailability.Missing ? BehaviorResolutionStatus.None : BehaviorResolutionStatus.Unique;
        Report = report;
    }
    public BehaviorAvailability Availability { get; }
    public BehaviorAssemblyReport? AssemblyReport { get; }
    public int ContractId { get; }
    public Type? ContractType { get; }
    public BehaviorResolutionStatus Status { get; }
    public BehaviorResolutionReport Report { get; }

    private static string MessageFor(int id, BehaviorAvailability availability, BehaviorResolutionReport report) {
        var type = BehaviorCatalog.GetContractType(id);
        var identity = type?.ToString() ?? $"ID {id}";
        var signature = string.Join(", ", report.Components.Select(x => x.FullName));
        if (availability == BehaviorAvailability.Missing)
            return $"MissingBehavior: No behavior provides '{identity}' on [{signature}]. Inspect Report for exclusions.";
        if (availability == BehaviorAvailability.Unavailable)
            return $"UnavailableBehavior: selected provider for '{identity}' failed on [{signature}]. Inspect AssemblyReport for causes.";
        var candidates = report.Contracts.FirstOrDefault(x => x.ContractType == type)?.Candidates ?? Array.Empty<BehaviorImplementationReport>();
        return $"AmbiguousBehavior: contract '{identity}' is ambiguous on [{signature}]; candidates: " +
            string.Join("; ", candidates.Select(x => $"{x.ImplementationType} requires [{string.Join(", ", x.RequiredComponents.Select(t => t.Name))}] excludes [{string.Join(", ", x.ExcludedComponents.Select(t => t.Name))}] priority {x.Priority}"));
    }
}

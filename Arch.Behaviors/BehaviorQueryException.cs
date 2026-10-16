#region

#endregion

namespace Arch.Behaviors;

/// <summary>A failed single-value query, including the immutable plan for full candidate diagnostics.</summary>
public sealed class BehaviorQueryException : InvalidOperationException {
    internal BehaviorQueryException(int contractId, BehaviorResolutionStatus status, BehaviorResolutionReport report)
        : base(MessageFor(contractId, status, report)) {
        ContractType = BehaviorCatalog.GetContractType(contractId);
        ContractId = contractId;
        Status = status;
        Report = report;
    }
    public int ContractId { get; }
    public Type? ContractType { get; }
    public BehaviorResolutionStatus Status { get; }
    public BehaviorResolutionReport Report { get; }

    private static string MessageFor(int id, BehaviorResolutionStatus status, BehaviorResolutionReport report) {
        var type = BehaviorCatalog.GetContractType(id);
        var identity = type?.ToString() ?? $"ID {id}";
        var signature = string.Join(", ", report.Components.Select(x => x.FullName));
        if (status == BehaviorResolutionStatus.None)
            return $"MissingBehavior: No behavior provides '{identity}' on [{signature}]. Inspect Report for exclusions.";
        var candidates = report.Contracts.FirstOrDefault(x => x.ContractType == type)?.Candidates ?? Array.Empty<BehaviorImplementationReport>();
        return $"AmbiguousBehavior: contract '{identity}' is ambiguous on [{signature}]; candidates: " +
            string.Join("; ", candidates.Select(x => $"{x.ImplementationType} requires [{string.Join(", ", x.RequiredComponents.Select(t => t.Name))}] excludes [{string.Join(", ", x.ExcludedComponents.Select(t => t.Name))}] priority {x.Priority}"));
    }
}

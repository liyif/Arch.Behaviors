#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public enum BehaviorBorrowFailure { None, Missing, Ambiguous, Unavailable, Busy, AsyncPreparationRequired }
public sealed record BehaviorIterationSkip(Archetype Archetype, BehaviorBorrowFailure Reason);
public sealed class BehaviorIterationReport {
    internal BehaviorIterationReport(int processed, IEnumerable<BehaviorIterationSkip>? skips) {
        ProcessedEntityCount = processed;
        SkippedArchetypes = skips is null ? Array.Empty<BehaviorIterationSkip>() : Array.AsReadOnly(skips.ToArray());
    }
    public int ProcessedEntityCount { get; }
    public IReadOnlyList<BehaviorIterationSkip> SkippedArchetypes { get; }
}

public sealed class BehaviorRepairReport {
    internal BehaviorRepairReport(int replaced, int retained, IEnumerable<BehaviorAssemblyReport> attempts,
        IEnumerable<Exception> cleanup, IEnumerable<Exception> notifications) {
        ReplacedCount = replaced;
        RetainedCount = retained;
        Attempts = Array.AsReadOnly(attempts.ToArray());
        CleanupErrors = Array.AsReadOnly(cleanup.ToArray());
        NotificationErrors = Array.AsReadOnly(notifications.ToArray());
    }
    public bool Committed => true;
    public int ReplacedCount { get; }
    public int RetainedCount { get; }
    public IReadOnlyList<BehaviorAssemblyReport> Attempts { get; }
    public IReadOnlyList<Exception> CleanupErrors { get; }
    public IReadOnlyList<Exception> NotificationErrors { get; }
}

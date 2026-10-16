#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public partial class BehaviorRuntime {
    /// <summary>Replaces degraded idle graphs only when readiness improves without losing capabilities or optional fields.</summary>
    public async ValueTask<BehaviorRepairReport> RepairAsync(Archetype archetype, CancellationToken cancellationToken = default) {
        EnsureAvailable();
        ValidateArchetype(archetype);
        cancellationToken.ThrowIfCancellationRequested();
        if (ActiveLeaseCount != 0) throw new InvalidOperationException("Return all active leases before repairing this runtime.");
        // Prepare(0) creates metadata/pool only; maintenance never implicitly prewarms.
        if (!Pools.TryGetValue(archetype, out var pool)) {
            Prepare(archetype, 0);
            pool = Pools[archetype];
        }
        _operationInProgress = true;
        try {
            var targets = pool.Buffer.Where(x => x.Report.CanRetry).ToArray();
            var candidates = new List<BehaviorGraph>();
            var replacements = new Dictionary<BehaviorGraph, BehaviorGraph>();
            var reports = new List<BehaviorAssemblyReport>();
            var cleanup = new List<Exception>();
            try {
                cancellationToken.ThrowIfCancellationRequested();
                foreach (var old in targets) {
                    var candidate = await BehaviorGraph.CreateAsync(pool).ConfigureAwait(false);
                    candidates.Add(candidate);
                    reports.Add(candidate.Report);
                    cancellationToken.ThrowIfCancellationRequested();
                    if (candidate.Report.Improves(old.Report)) replacements.Add(old, candidate);
                }
                // Clean rejected candidates before commit. Cancellation here retains the entire old pool.
                foreach (var candidate in candidates.Where(x => !replacements.ContainsValue(x))) {
                    var failures = await candidate.DestroyAsync().ConfigureAwait(false);
                    cleanup.AddRange(failures);
                    var fatal = failures.FirstOrDefault(x => !BehaviorGraph.IsLocalFailure(x));
                    if (fatal is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(fatal).Throw();
                    cancellationToken.ThrowIfCancellationRequested();
                }
            }
            catch (Exception error) {
                foreach (var candidate in candidates.AsEnumerable().Reverse())
                    cleanup.AddRange(await candidate.DestroyAsync().ConfigureAwait(false));
                BehaviorGraph.RethrowWithCleanup(error, cleanup);
                throw;
            }
            // Commit once. No candidate or old behavior code is run while queue ownership is changed.
            var idle = pool.Buffer.ToArray();
            pool.Buffer.Clear();
            foreach (var old in idle) pool.Buffer.Enqueue(replacements.TryGetValue(old, out var candidate) ? candidate : old);
            foreach (var pair in replacements) pool.Graphs[pool.Graphs.IndexOf(pair.Key)] = pair.Value;
            // Post-commit failures cannot restore disposed old graphs. All cleanup continues and is reported.
            foreach (var old in replacements.Keys.Reverse()) cleanup.AddRange(await old.DestroyAsync().ConfigureAwait(false));
            IReadOnlyList<Exception> notifications;
            try { notifications = NotifyPool(pool); }
            catch (Exception error) { error.Data["BehaviorRepairCommitted"] = true; throw; }
            return new BehaviorRepairReport(replacements.Count, targets.Length - replacements.Count, reports, cleanup, notifications);
        }
        finally { _operationInProgress = false; }
    }
}

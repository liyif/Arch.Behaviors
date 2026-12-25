#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public partial class BehaviorRuntime {
    private readonly record struct ChunkRange(BehaviorGraph Graph, int Start, int End);

    /// <summary>Visits ready entities in parallel, with an exclusive graph per range of chunks.
    /// Returns after all workers have stopped. Callback exceptions propagate as AggregateException.</summary>
    /// <param name="action">Synchronous callback. The caller must ensure that shared services,
    /// resources, captured state and component access are safe for concurrent use.</param>
    /// <param name="maxDegreeOfParallelism">Positive concurrency limit, or -1 for the processor count.</param>
    /// <remarks>Keep the World structurally stable. Do not reenter this runtime from a callback.
    /// Graphs are borrowed and returned on the calling thread. No service scopes are created.</remarks>
    public BehaviorIterationReport ParallelForEach<TContract>(Action<TContract> action, int maxDegreeOfParallelism = -1)
        where TContract : IBehavior {
        EnsureAvailable();
        ArgumentNullException.ThrowIfNull(action);
        var degree = maxDegreeOfParallelism == -1 ? Environment.ProcessorCount : maxDegreeOfParallelism;
        if (degree < 1) throw new ArgumentOutOfRangeException(nameof(maxDegreeOfParallelism));

        var contractId = BehaviorContract<TContract>.Id;
        var work = new List<ChunkRange>();
        List<BehaviorIterationSkip>? skips = null;
        var processed = 0;
        try {
            foreach (var archetype in World.Archetypes.AsSpan().ToArray()) {
                if (archetype.EntityCount == 0) continue;
                var plan = GetResolutionPlanCore(archetype);
                var first = work.Count;
                var limit = Math.Min(degree, archetype.ChunkCount);
                work.EnsureCapacity(first + limit);
                for (var i = 0; i < limit; i++) {
                    if (!TryBorrow(archetype, plan, contractId, out var lease, out var reason)) {
                        if (work.Count == first)
                            (skips ??= new()).Add(new BehaviorIterationSkip(archetype, reason));
                        break;
                    }
                    // The work list owns the borrow until every callback has stopped.
                    work.Add(new ChunkRange(lease.Graph, 0, 0));
                }

                // A partially ready or async-only pool may provide fewer graphs than requested.
                if (work.Count == first) continue;
                var start = 0;
                for (var i = first; i < work.Count; i++) {
                    var end = start + (archetype.ChunkCount - start) / (work.Count - i);
                    work[i] = new ChunkRange(work[i].Graph, start, end);
                    start = end;
                }
                processed += archetype.EntityCount;
            }

            if (work.Count != 0) {
                _operationInProgress = true;
                var options = new ParallelOptions { MaxDegreeOfParallelism = degree };
                Parallel.For(0, work.Count, options, i => RunRange(work[i], contractId, action));
            }
            return new BehaviorIterationReport(processed, skips);
        }
        finally {
            _operationInProgress = false;
            foreach (var range in work) range.Graph.Pool.Return(range.Graph);
        }
    }

    private static void RunRange<TContract>(ChunkRange range, int contractId, Action<TContract> action)
        where TContract : IBehavior {
        var graph = range.Graph;
        var archetype = graph.Pool.Archetype;
        var behavior = graph.GetReadyBehavior<TContract>(contractId);
        for (var chunk = range.Start; chunk < range.End; chunk++) {
            graph.BindChunk(chunk);
            var rows = archetype.GetChunk(chunk).Count;
            for (var row = 0; row < rows; row++) {
                graph.MoveToIndex(row);
                action(behavior);
            }
        }
    }
}

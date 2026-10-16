#region

using System.Runtime.CompilerServices;
using Arch.Core;

#endregion

namespace Arch.Behaviors;

public class BehaviorGraph {
    private ulong _leaseGeneration;
    private bool _isLeased, _canQuery, _destroyed, _resolvingExternal;
    private int _constructingIndex = -1;
    private readonly BehaviorBase?[] _slots;
    private readonly bool[] _unavailable;
    private readonly List<int> _createdOrder = new();
    private readonly List<BehaviorAssemblyIssue> _issues = new();
    private readonly HashSet<BehaviorExternalField> _resolvedOptional = new();
    private BehaviorBase[] _behaviors = Array.Empty<BehaviorBase>();
    private IReadOnlyList<BehaviorBase> _view = Array.Empty<BehaviorBase>();
    private BehaviorAssemblyReport _report = null!;
    private readonly Dictionary<int, object> _typedCollections = new();
    private readonly Dictionary<int, IReadOnlyList<IBehavior>> _collections = new();

    internal Type? ConstructingImplementation => _constructingIndex < 0 ? null : Pool.SurvivingDescriptors[_constructingIndex].Type;
    public ArchetypeBehaviorPool Pool { get; }
    public BehaviorBindingContext Binding { get; }
    public IReadOnlyList<BehaviorBase> Behaviors { get { EnsureQueryable(); return _view; } }
    public BehaviorAssemblyReport Report { get { EnsureQueryable(); return _report; } }
    internal bool RequiresAsyncCleanup => _slots.Any(x => x is IAsyncDisposable && x is not IDisposable);

    private BehaviorGraph(ArchetypeBehaviorPool pool) {
        Pool = pool;
        Binding = new BehaviorBindingContext(this);
        _slots = new BehaviorBase?[pool.SurvivingDescriptors.Length];
        _unavailable = (bool[])pool.Plan.StaticUnavailable.Clone();
        _issues.AddRange(pool.Report.StaticIssues);
    }

    internal static BehaviorGraph Create(ArchetypeBehaviorPool pool) {
        var graph = new BehaviorGraph(pool);
        try {
            graph.ConstructCandidates();
            foreach (var index in graph._createdOrder.AsEnumerable().Reverse())
                if (graph._unavailable[index]) graph.RecordCleanup(index, graph.CleanupOne(index));
            graph.Connect();
            return graph;
        }
        catch (Exception error) {
            var failures = graph.Destroy();
            RethrowWithCleanup(error, failures);
            throw;
        }
    }

    internal static async ValueTask<BehaviorGraph> CreateAsync(ArchetypeBehaviorPool pool) {
        var graph = new BehaviorGraph(pool);
        try {
            graph.ConstructCandidates();
            foreach (var index in graph._createdOrder.AsEnumerable().Reverse())
                if (graph._unavailable[index]) graph.RecordCleanup(index, await graph.CleanupOneAsync(index).ConfigureAwait(false));
            graph.Connect();
            return graph;
        }
        catch (Exception error) {
            var failures = await graph.DestroyAsync().ConfigureAwait(false);
            RethrowWithCleanup(error, failures);
            throw;
        }
    }

    internal static bool IsLocalFailure(Exception error) => error is not OperationCanceledException
        and not OutOfMemoryException and not BehaviorAssemblyProtocolException;

    internal static void RethrowWithCleanup(Exception error, List<Exception> failures) {
        if (failures.Count == 0) return;
        if (error is OperationCanceledException) { error.Data["BehaviorCleanupErrors"] = failures.AsReadOnly(); return; }
        throw new AggregateException(new[] { error }.Concat(failures));
    }

    private void ConstructCandidates() {
        for (var i = 0; i < _slots.Length; i++) {
            if (_unavailable[i]) continue;
            var descriptor = Pool.SurvivingDescriptors[i];
            _constructingIndex = i;
            try {
                var behavior = descriptor.Factory(Binding);
                if (behavior is null || behavior.GetType() != descriptor.Type)
                    throw new InvalidOperationException("Factory must deliver a non-null instance of its declared concrete type.");
                if (!ReferenceEquals(behavior.Binding, Binding) || !Pool.Runtime.TakeOwnership(behavior))
                    throw new InvalidOperationException("Factory delivered an instance already bound to another graph or already owned.");
                _slots[i] = behavior;
                _createdOrder.Add(i);
            }
            catch (Exception error) when (IsLocalFailure(error)) {
                _unavailable[i] = true;
                _issues.Add(new BehaviorAssemblyIssue(descriptor.Type, BehaviorIssueKind.Construction, "Construction",
                    Error: new BehaviorConstructionException(descriptor.Type, Pool.Report.Components, error), Retryable: true));
            }
        }
        Pool.Plan.Propagate(_unavailable);
        _resolvingExternal = true;
        try {
            for (var i = 0; i < _slots.Length; i++) {
                if (_unavailable[i]) continue;
                _constructingIndex = i;
                try { _slots[i]!.ResolveExternalDependencies(); }
                catch (Exception error) when (IsLocalFailure(error)) {
                    _unavailable[i] = true;
                    // Field failures are already contextual; custom descriptor failures also remain visible.
                    _issues.Add(new BehaviorAssemblyIssue(Pool.SurvivingDescriptors[i].Type,
                        BehaviorIssueKind.ExternalDependency, "ExternalResolution",
                        (error as BehaviorInjectionException)?.DeclaringType, (error as BehaviorInjectionException)?.FieldName,
                        (error as BehaviorInjectionException)?.DependencyType, Error: error, Retryable: true));
                }
            }
        }
        finally { _resolvingExternal = false; _constructingIndex = -1; }
        Pool.Plan.Propagate(_unavailable);
    }

    internal T? ResolveExternal<T>(DependencySource source, bool optional, Type? declaringType, string? fieldName) {
        if (!_resolvingExternal || _constructingIndex < 0)
            throw new InvalidOperationException("External dependencies can only be resolved during generated external preparation.");
        var descriptor = Pool.SurvivingDescriptors[_constructingIndex];
        if (!descriptor.ExternalDependencies.Any(x => x.Source == source && x.DependencyType == typeof(T)
                && x.IsOptional == optional && x.DeclaringType == declaringType && x.FieldName == fieldName))
            throw new BehaviorAssemblyProtocolException("External field does not match frozen descriptor metadata.");
        try {
            object? value;
            if (source == DependencySource.Service) value = Pool.Runtime.Services?.GetService(typeof(T));
            else Pool.Runtime.Resources.TryGetValue(typeof(T), out value);
            if (value is null) {
                if (optional) return default;
                throw new InvalidOperationException($"Required {source} '{typeof(T)}' is missing or null.");
            }
            if (!typeof(T).IsInstanceOfType(value))
                throw new InvalidOperationException($"{source} requested '{typeof(T)}' but received '{value.GetType()}'.");
            if (optional) _resolvedOptional.Add(new BehaviorExternalField(descriptor.Type, declaringType!, fieldName!));
            return (T)value;
        }
        catch (Exception error) when (IsLocalFailure(error)) {
            var contextual = new BehaviorInjectionException(descriptor.Type, declaringType, fieldName, source, typeof(T),
                "ExternalResolution", Pool.Report.Components, error);
            if (!optional) throw contextual;
            _issues.Add(new BehaviorAssemblyIssue(descriptor.Type, BehaviorIssueKind.ExternalDependency, "ExternalResolution",
                declaringType, fieldName, typeof(T), Error: contextual, Retryable: source == DependencySource.Service));
            return default;
        }
    }

    private void Connect() {
        foreach (var edge in Pool.Report.StrongDependencies)
            if (IsUnavailable(edge.ConsumerType) && IsUnavailable(edge.ProviderType))
                _issues.Add(new BehaviorAssemblyIssue(edge.ConsumerType, BehaviorIssueKind.StrongDependency, "Propagation",
                    edge.DeclaringType, edge.FieldName, ProviderType: edge.ProviderType));
        for (var i = 0; i < _slots.Length; i++) {
            if (_unavailable[i]) continue;
            var descriptor = Pool.SurvivingDescriptors[i];
            foreach (var dependency in descriptor.BehaviorDependencies) {
                var id = dependency.InterfaceType.Id;
                if (dependency.Cardinality == DependencyCardinality.Optional) {
                    var status = GetStatus(id);
                    if (status is BehaviorAvailability.Ambiguous or BehaviorAvailability.Unavailable)
                        _issues.Add(new BehaviorAssemblyIssue(descriptor.Type, BehaviorIssueKind.OptionalDependency, "Connection",
                            dependency.DeclaringType, dependency.FieldName, dependency.InterfaceType.Type));
                }
                else if (dependency.Cardinality == DependencyCardinality.Many && !dependency.RequireAll &&
                    (uint)id < (uint)Pool.SparseList.Length)
                    foreach (var provider in Pool.SparseList[id] ?? Array.Empty<int>())
                        if (_unavailable[provider]) _issues.Add(new BehaviorAssemblyIssue(descriptor.Type,
                            BehaviorIssueKind.ManyDependency, "Connection", dependency.DeclaringType, dependency.FieldName,
                            dependency.InterfaceType.Type, Pool.SurvivingDescriptors[provider].Type));
            }
        }
        _behaviors = _slots.Where(x => x is not null).Select(x => x!).ToArray();
        _view = Array.AsReadOnly(_behaviors);
        BuildCollections();
        _canQuery = true; // Only generated direct assignments are permitted in this phase.
        foreach (var behavior in _behaviors) behavior.ConnectBehaviors(this);
        _report = new BehaviorAssemblyReport(Pool.Report, _behaviors.Select(x => x.GetType()), _issues,
            _resolvedOptional.Where(x => !IsUnavailable(x.ImplementationType)));
        _issues.Clear();
        _resolvedOptional.Clear();
    }

    private bool IsUnavailable(Type type) {
        return !Pool.Plan.TypeIndices.TryGetValue(type, out var index) || _unavailable[index];
    }

    private Exception? CleanupOne(int index) {
        var behavior = _slots[index];
        if (behavior is null) return null;
        try { (behavior as IDisposable)?.Dispose(); return null; }
        catch (Exception error) { return error; }
        finally { Pool.Runtime.ReleaseOwnership(behavior); _slots[index] = null; }
    }
    private async ValueTask<Exception?> CleanupOneAsync(int index) {
        var behavior = _slots[index];
        if (behavior is null) return null;
        try {
            if (behavior is IAsyncDisposable asynchronous) await asynchronous.DisposeAsync().ConfigureAwait(false);
            else (behavior as IDisposable)?.Dispose();
            return null;
        }
        catch (Exception error) { return error; }
        finally { Pool.Runtime.ReleaseOwnership(behavior); _slots[index] = null; }
    }
    private void RecordCleanup(int index, Exception? error) {
        if (error is null) return;
        if (!IsLocalFailure(error)) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
        _issues.Add(new BehaviorAssemblyIssue(Pool.SurvivingDescriptors[index].Type, BehaviorIssueKind.Cleanup, "Cleanup", Error: error));
    }
    private void Clear() {
        _collections.Clear(); _typedCollections.Clear();
        _behaviors = Array.Empty<BehaviorBase>(); _view = Array.Empty<BehaviorBase>();
        _issues.Clear(); _resolvedOptional.Clear();
    }
    internal List<Exception> Destroy() {
        var failures = new List<Exception>();
        if (_destroyed) return failures;
        _destroyed = true; _canQuery = false; Binding.ClearBinding();
        foreach (var index in _createdOrder.AsEnumerable().Reverse()) {
            var error = CleanupOne(index);
            if (error is not null) failures.Add(error);
        }
        Clear();
        return failures;
    }
    internal async ValueTask<List<Exception>> DestroyAsync() {
        var failures = new List<Exception>();
        if (_destroyed) return failures;
        _destroyed = true; _canQuery = false; Binding.ClearBinding();
        foreach (var index in _createdOrder.AsEnumerable().Reverse()) {
            var error = await CleanupOneAsync(index).ConfigureAwait(false);
            if (error is not null) failures.Add(error);
        }
        Clear();
        return failures;
    }
    private void EnsureQueryable() {
        if (_destroyed) throw new ObjectDisposedException(nameof(BehaviorGraph));
        if (!_canQuery) throw new InvalidOperationException("Behavior factories cannot query a graph before all instances are created and prepared.");
    }

    internal ulong BeginLease() {
        Binding.ClearBinding();
        Pool.Runtime.LeaseStarted();
        _isLeased = true;
        return ++_leaseGeneration;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsLeaseActive(ulong generation) {
        return _isLeased && _leaseGeneration == generation;
    }

    internal bool TryEndLease(ulong generation) {
        if (!IsLeaseActive(generation)) return false;
        Pool.Runtime.EnsureAvailable();
        Binding.ClearBinding();
        Pool.Runtime.LeaseEnded();
        _isLeased = false;
        return true;
    }

    private BehaviorAvailability GetStatus(int id) {
        if ((uint)id >= (uint)Pool.Sparse.Length || Pool.Sparse[id] < 0) return BehaviorAvailability.Missing;
        if (!Pool.SparseUnique[id]) return BehaviorAvailability.Ambiguous;
        return _unavailable[Pool.Sparse[id]] ? BehaviorAvailability.Unavailable : BehaviorAvailability.Ready;
    }
    public BehaviorAvailability GetBehaviorStatus(int contractId) { EnsureQueryable(); return GetStatus(contractId); }
    public BehaviorAvailability GetBehaviorStatus<TContract>() where TContract : IBehavior => GetBehaviorStatus(BehaviorContract<TContract>.Id);
    public bool HasUniqueBehavior(int contractId) => GetBehaviorStatus(contractId) == BehaviorAvailability.Ready;
    public IBehavior? TryGetBehavior(int contractId) => GetBehaviorStatus(contractId) == BehaviorAvailability.Ready ? _slots[Pool.Sparse[contractId]] : null;
    public TContract? TryGetBehavior<TContract>() where TContract : IBehavior => TryGetBehavior(BehaviorContract<TContract>.Id) is TContract value ? value : default;
    public IBehavior GetBehavior(int contractId) => TryGetBehavior(contractId) ?? throw new BehaviorQueryException(contractId, GetStatus(contractId), Pool.Report, _report);
    public TContract GetBehavior<TContract>() where TContract : IBehavior => (TContract)GetBehavior(BehaviorContract<TContract>.Id);

    private void BuildCollections() {
        foreach (var contract in Pool.Descriptors.SelectMany(x => x.Contracts).GroupBy(x => x.Id).Select(x => x.First())) {
            if ((uint)contract.Id >= (uint)Pool.SparseList.Length || Pool.SparseList[contract.Id] is not { } indices) continue;
            var values = indices.Where(i => !_unavailable[i]).Select(i => (IBehavior)_slots[i]!).ToArray();
            _collections.Add(contract.Id, Array.AsReadOnly(values));
            _typedCollections.Add(contract.Id, contract.CollectionFactory!(values));
        }
    }
    public IReadOnlyList<IBehavior> GetBehaviors(int contractId) {
        EnsureQueryable();
        return _collections.TryGetValue(contractId, out var values) ? values : Array.Empty<IBehavior>();
    }
    public IReadOnlyList<TContract> GetBehaviors<TContract>() where TContract : IBehavior {
        EnsureQueryable();
        return _typedCollections.TryGetValue(BehaviorContract<TContract>.Id, out var values)
            ? (IReadOnlyList<TContract>)values : Array.Empty<TContract>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BindChunk(int chunkIndex) {
        EnsureQueryable();
        if (!_isLeased) throw new InvalidOperationException("Binding requires an active lease.");
        Binding.ClearBinding();
        Binding.ChunkIndex = chunkIndex;
        Binding.EntityIndex = 0;
        ref var chunk = ref Binding.Archetype.GetChunk(chunkIndex);
        foreach (var behavior in _behaviors) behavior.BindComponents(ref chunk);
        Binding.MarkBound();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MoveToIndex(int entityIndex) {
        Binding.EnsureBound();
        Binding.EntityIndex = entityIndex;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MoveTo(Entity entity) {
        BehaviorRuntime.ValidateEntity(Binding.World, entity);
        var data = Binding.World.GetEntityData(entity);
        if (!ReferenceEquals(data.Archetype, Pool.Archetype))
            throw new ArgumentException("Entity does not belong to this lease's archetype. Borrow a new lease for the entity.", nameof(entity));
        BindChunk(data.Slot.ChunkIndex);
        MoveToIndex(data.Slot.Index);
    }
}

internal sealed class BehaviorAssemblyProtocolException(string message) : InvalidOperationException(message);

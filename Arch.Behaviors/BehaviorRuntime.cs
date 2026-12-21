#region

using System.Buffers;
using Arch.Core;

#endregion

namespace Arch.Behaviors;

public partial class BehaviorRuntime : IDisposable, IAsyncDisposable {
    private readonly BehaviorConfiguration _configuration;
    private readonly Dictionary<Archetype, BehaviorResolutionPlan> _plans = new();
    public delegate void BehaviorPoolExhaustedHandler(ArchetypeBehaviorPool pool);
    public delegate void BehaviorAmbiguityHandler(ArchetypeBehaviorPool pool, Signature signature, int interfaceId);

    public BehaviorRuntime(World world, IServiceProvider? services = null, BehaviorOptions? options = null)
        : this(world, options?.Resources, options?.Descriptors ?? BehaviorCatalog.Descriptors,
            options?.InitialPoolSize ?? BehaviorOptions.DefaultPoolSize, services, options?.Descriptors is null) { }

    public BehaviorRuntime(World world, IReadOnlyList<BehaviorDescriptor> descriptors,
        IReadOnlyDictionary<Type, object>? resources = null,
        int initialPoolSize = BehaviorOptions.DefaultPoolSize, IServiceProvider? services = null)
        : this(world, resources, descriptors, initialPoolSize, services, false) { }

    internal BehaviorRuntime(World world, IReadOnlyDictionary<Type, object>? resources,
        IEnumerable<BehaviorDescriptor> descriptors, int initialPoolSize, IServiceProvider? services, bool automaticOrder) {
        if (world is null) throw new ArgumentNullException(nameof(world));
        if (initialPoolSize < 0) throw new ArgumentOutOfRangeException(nameof(initialPoolSize));
        World = world;
        Services = services;
        var resourceCopy = resources?.ToDictionary(x => x.Key, x => x.Value) ?? new Dictionary<Type, object>();
        foreach (var entry in resourceCopy)
            if (entry.Value is not null && !entry.Key.IsInstanceOfType(entry.Value))
                throw new ArgumentException($"Resource mapping for '{entry.Key}' contains incompatible value type '{entry.Value.GetType()}'.", nameof(resources));
        Resources = new System.Collections.ObjectModel.ReadOnlyDictionary<Type, object>(resourceCopy);
        _configuration = new BehaviorConfiguration(descriptors, automaticOrder);
        Pools = new Dictionary<Archetype, ArchetypeBehaviorPool>();
        InitialPoolSize = initialPoolSize;
    }

    public World World { get; }
    private Dictionary<Archetype, ArchetypeBehaviorPool> Pools { get; }
    /// <summary>Detached declaration copies. Mutating these values cannot change execution metadata.</summary>
    public IReadOnlyList<BehaviorDescriptor> Descriptors => _configuration.Export();
    internal IReadOnlyList<FrozenBehaviorDescriptor> FrozenDescriptors => _configuration.Descriptors;
    public int InitialPoolSize { get; }
    public IReadOnlyDictionary<Type, object> Resources { get; }

    /// <summary>Caller-owned service provider. It must remain valid throughout all use of this runtime and its graphs.</summary>
    public IServiceProvider? Services { get; }

    public event BehaviorPoolExhaustedHandler? PoolExhausted;
    public event BehaviorAmbiguityHandler? ResolutionAmbiguity;

    public IReadOnlyList<Exception> LastNotificationErrors { get; private set; } = Array.Empty<Exception>();
    public event Action<ArchetypeBehaviorPool>? AssemblyCompleted;

    private IReadOnlyList<Exception> NotifyPool(ArchetypeBehaviorPool pool, bool exhausted = false, bool createdPool = false) {
        var errors = new List<Exception>();
        void Observe(Action action) {
            try { action(); }
            catch (Exception error) when (BehaviorGraph.IsLocalFailure(error)) { errors.Add(error); }
        }
        if (exhausted && PoolExhausted is { } exhaustedHandlers)
            foreach (BehaviorPoolExhaustedHandler handler in exhaustedHandlers.GetInvocationList()) Observe(() => handler(pool));
        if (createdPool && ResolutionAmbiguity is { } ambiguityHandlers)
            foreach (var contract in pool.Report.Contracts.Where(x => x.Status == BehaviorResolutionStatus.Ambiguous)) {
                var id = FrozenDescriptors.SelectMany(x => x.Contracts).First(x => x.Type == contract.ContractType).Id;
                foreach (BehaviorAmbiguityHandler handler in ambiguityHandlers.GetInvocationList()) Observe(() => handler(pool, pool.Signature, id));
            }
        if (AssemblyCompleted is { } completedHandlers)
            foreach (Action<ArchetypeBehaviorPool> handler in completedHandlers.GetInvocationList()) Observe(() => handler(pool));
        LastNotificationErrors = Array.AsReadOnly(errors.ToArray());
        return LastNotificationErrors;
    }

    /// <summary>Compiles a read-only report without constructing behavior or service instances.</summary>
    public BehaviorResolutionReport Explain(Archetype archetype) => GetResolutionPlan(archetype).Report;

    internal BehaviorResolutionPlan GetResolutionPlan(Archetype archetype) {
        EnsureAvailable();
        ValidateArchetype(archetype);
        return GetResolutionPlanCore(archetype);
    }

    // For public entrypoints after validation, or archetypes obtained from this World's snapshot.
    private BehaviorResolutionPlan GetResolutionPlanCore(Archetype archetype) {
        if (_plans.TryGetValue(archetype, out var existing)) return existing;
        var signature = archetype.Signature.Components;
        var components = new FrozenRegisteredType[signature.Length];
        for (var i = 0; i < signature.Length; i++)
            components[i] = new FrozenRegisteredType(signature[i].Type, signature[i].Id);
        var plan = BehaviorPlanCompiler.Compile(FrozenDescriptors, components, Resources);
        _plans.Add(archetype, plan);
        return plan;
    }

    private void ValidateArchetype(Archetype archetype) {
        if (archetype is null) throw new ArgumentNullException(nameof(archetype));
        var signature = archetype.Signature;
        if (World.TryGetArchetype(in signature, out var current) && ReferenceEquals(current, archetype)) return;
        throw new ArgumentException("Archetype does not belong to this runtime's world.", nameof(archetype));
    }

    public BehaviorLease Borrow(Archetype archetype) {
        return GetPool(archetype).Rent();
    }

    public BehaviorLease Borrow(Entity entity) {
        EnsureAvailable();
        ValidateEntity(World, entity);
        var data = World.GetEntityData(entity);
        var lease = Borrow(data.Archetype);
        try {
            return lease.MoveTo(entity);
        }
        catch {
            lease.Dispose();
            throw;
        }
    }

    internal static void ValidateEntity(World world, Entity entity) {
        if (entity.WorldId != world.Id)
            throw new ArgumentException("Entity belongs to a different world.", nameof(entity));
        if (!world.IsAlive(entity))
            throw new ArgumentException("Entity is no longer alive in this world.", nameof(entity));
    }

    public BehaviorIterationReport ForEach<TContract>(Action<TContract> action) where TContract : IBehavior {
        EnsureAvailable();
        if (action is null) throw new ArgumentNullException(nameof(action));
        var processed = 0;
        List<BehaviorIterationSkip>? skips = null;
        var count = World.Archetypes.Count;
        if (count == 0) return new BehaviorIterationReport(0, null);
        var contractId = BehaviorContract<TContract>.Id;
        var snapshot = ArrayPool<Archetype>.Shared.Rent(count);
        try {
            World.Archetypes.AsSpan().CopyTo(snapshot);
            for (var index = 0; index < count; index++) {
                var archetype = snapshot[index];
                if (archetype.EntityCount == 0) continue;
                var plan = GetResolutionPlanCore(archetype);
                if (!TryBorrow(archetype, plan, contractId, out var lease, out var reason)) {
                    (skips ??= new List<BehaviorIterationSkip>()).Add(new BehaviorIterationSkip(archetype, reason));
                    continue;
                }
                using (lease) {
                    var behavior = lease.Graph.GetReadyBehavior<TContract>(contractId);
                    for (var i = 0; i < archetype.ChunkCount; i++) {
                        lease.BindChunk(i);
                        ref var chunk = ref archetype.Chunks[i];
                        for (var j = 0; j < chunk.Count; j++) {
                            lease.MoveToIndex(j);
                            action(behavior);
                            processed++;
                        }
                    }
                }
            }
            return new BehaviorIterationReport(processed, skips);
        }
        finally { ArrayPool<Archetype>.Shared.Return(snapshot, clearArray: true); }
    }
}

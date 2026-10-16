#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

public partial class BehaviorRuntime : IDisposable, IAsyncDisposable {
    private readonly BehaviorConfiguration _configuration;
    private readonly Dictionary<Archetype, BehaviorResolutionPlan> _plans = new();
    public delegate void BehaviorPoolExhaustedHandler(ArchetypeBehaviorPool pool);
    public delegate void BehaviorAmbiguityHandler(ArchetypeBehaviorPool pool, Signature signature, int interfaceId);

    public BehaviorRuntime(World world,
        IReadOnlyDictionary<Type, object>? resources = null,
        IEnumerable<BehaviorDescriptor>? descriptors = null,
        int initialPoolSize = 8,
        IServiceProvider? services = null) {
        if (world is null) throw new ArgumentNullException(nameof(world));
        if (initialPoolSize < 0) throw new ArgumentOutOfRangeException(nameof(initialPoolSize));
        World = world;
        Services = services;
        var resourceCopy = resources?.ToDictionary(x => x.Key, x => x.Value) ?? new Dictionary<Type, object>();
        foreach (var entry in resourceCopy)
            if (entry.Value is not null && !entry.Key.IsInstanceOfType(entry.Value))
                throw new ArgumentException($"Resource mapping for '{entry.Key}' contains incompatible value type '{entry.Value.GetType()}'.", nameof(resources));
        Resources = new System.Collections.ObjectModel.ReadOnlyDictionary<Type, object>(resourceCopy);
        _configuration = new BehaviorConfiguration(descriptors ?? BehaviorCatalog.Descriptors, descriptors is null);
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

    internal void RaisePoolExhausted(ArchetypeBehaviorPool pool) {
        PoolExhausted?.Invoke(pool);
    }

    internal void RaiseResolutionAmbiguity(ArchetypeBehaviorPool pool, Signature signature, int interfaceId) {
        ResolutionAmbiguity?.Invoke(pool, signature, interfaceId);
    }

    /// <summary>Compiles a read-only report without constructing behavior or service instances.</summary>
    public BehaviorResolutionReport Explain(Archetype archetype) => GetResolutionPlan(archetype).Report;

    internal BehaviorResolutionPlan GetResolutionPlan(Archetype archetype) {
        EnsureAvailable();
        ValidateArchetype(archetype);
        if (_plans.TryGetValue(archetype, out var existing)) return existing;
        var signature = archetype.Signature.Components;
        var components = new FrozenRegisteredType[signature.Length];
        for (var i = 0; i < signature.Length; i++)
            components[i] = new FrozenRegisteredType(signature[i].Type, signature[i].Id);
        var plan = BehaviorPlanCompiler.Compile(FrozenDescriptors, components);
        _plans.Add(archetype, plan);
        return plan;
    }

    private void ValidateArchetype(Archetype archetype) {
        if (archetype is null) throw new ArgumentNullException(nameof(archetype));
        foreach (var candidate in World.Archetypes.AsSpan())
            if (ReferenceEquals(candidate, archetype)) return;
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

    public void ForEach<TContract>(Action<TContract> action) where TContract : IBehavior {
        EnsureAvailable();
        if (action is null) throw new ArgumentNullException(nameof(action));
        var archetypes = World.Archetypes.AsSpan().ToArray();
        var contractId = BehaviorContract<TContract>.Id;
        foreach (var archetype in archetypes) {
            if (archetype.EntityCount == 0) continue;
            var plan = GetResolutionPlan(archetype);
            if ((uint)contractId >= (uint)plan.Sparse.Length || plan.Sparse[contractId] < 0) continue;
            if (!plan.Report.CanInstantiate)
                throw new InvalidOperationException("Invalid behavior plan: " + string.Join("; ", plan.Report.Problems));
            ValidateResourceRequirements(plan);
            if ((uint)contractId < (uint)plan.Sparse.Length && plan.Sparse[contractId] >= 0 && !plan.SparseUnique[contractId])
                throw new InvalidOperationException($"Behavior contract '{typeof(TContract)}' is ambiguous. Use Explain for candidates.");
        }
        foreach (var archetype in archetypes) {
            if (archetype.EntityCount == 0) continue;
            var plan = GetResolutionPlan(archetype);
            if ((uint)contractId >= (uint)plan.Sparse.Length || plan.Sparse[contractId] < 0) continue;
            var pool = GetPool(archetype);
            if (!pool.HasUniqueBehavior(BehaviorContract<TContract>.Id)) continue;
            using var lease = pool.Rent();
            for (var i = 0; i < archetype.ChunkCount; i++) {
                lease.BindChunk(i);
                ref var chunk = ref archetype.Chunks[i];
                for (var j = 0; j < chunk.Count; j++) {
                    lease.MoveToIndex(j);
                    action(lease.GetBehavior<TContract>());
                }
            }
        }
    }
}

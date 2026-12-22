using Arch.Core;

namespace Arch.Behaviors.DamageBenchmarks;

internal sealed class BehaviorPass : IDisposable {
    private readonly int _poolSize;
    private readonly BehaviorRuntime _runtime;
    private BehaviorIterationReport? _last;

    public BehaviorPass(World world, int poolSize = 8) {
        _poolSize = poolSize;
        _runtime = new BehaviorRuntime(world, initialPoolSize: 0, descriptors: [
            DamageBehavior.Descriptor, StandardCalculator.Descriptor, BossCalculator.Descriptor,
            // Explicit descriptor order fixes modifier and listener order.
            ArmorBehavior.Descriptor, ResistanceBehavior.Descriptor, InvincibleBehavior.Descriptor,
            ShieldBehavior.Descriptor, ReflectBehavior.Descriptor, RageBehavior.Descriptor, StatisticsBehavior.Descriptor
        ]);
        foreach (var archetype in world.Archetypes.AsSpan())
            _runtime.Prepare(archetype, _poolSize).ThrowIfIncomplete().RequireReady<IDamageable>();
    }

    public void Run() => _last = _runtime.ForEach<IDamageable>(static target => target.TakeDamage());

    public void Check(int count) {
        if (_last?.ProcessedEntityCount != count || _last.SkippedArchetypes.Count != 0 || _runtime.ActiveLeaseCount != 0)
            throw new InvalidOperationException("Incomplete traversal or outstanding lease");
        foreach (var archetype in _runtime.World.Archetypes.AsSpan())
            if (_runtime.GetPool(archetype).AvailableCount != _poolSize)
                throw new InvalidOperationException("Graph pool changed during traversal");
    }

    public void Dispose() => _runtime.Dispose();
}

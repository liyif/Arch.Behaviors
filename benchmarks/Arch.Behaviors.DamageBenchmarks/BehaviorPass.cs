using Arch.Core;

namespace Arch.Behaviors.DamageBenchmarks;

public enum Composition {
    Classes, ManyOnly, SinglesOnly, Boxed, RootOnly, SplitRoots, SplitSingles,
    Hybrid, DirectEmbedded, DirectValues, EarlyHealth, Embedded, Values
}

internal sealed class BehaviorPass : IDisposable {
    private readonly int _poolSize;
    private readonly BehaviorRuntime _runtime;
    private BehaviorIterationReport? _last;

    public BehaviorPass(World world, int poolSize = 8, Composition composition = Composition.Classes) {
        _poolSize = poolSize;
        _runtime = CreateRuntime(world, composition);
        foreach (var archetype in world.Archetypes.AsSpan())
            _runtime.Prepare(archetype, _poolSize).ThrowIfIncomplete().RequireReady<IDamageable>();
    }

    internal static BehaviorRuntime CreateRuntime(World world, Composition composition) {
        var valueSingles = composition is not (Composition.Classes or Composition.ManyOnly
            or Composition.RootOnly or Composition.SplitRoots);
        var valueMany = composition is Composition.ManyOnly or Composition.Boxed or Composition.Embedded
            or Composition.Values or Composition.DirectEmbedded or Composition.DirectValues or Composition.EarlyHealth;

        var root = composition switch {
            Composition.SplitRoots or Composition.SplitSingles => DamageBehavior.Descriptor with {
                ExcludedComponents = [RegisteredType.FromComponent<Boss>(), RegisteredType.FromComponent<Shield>()]
            },
            Composition.RootOnly => BoxedRoot.Descriptor,
            Composition.Hybrid or Composition.DirectEmbedded => DirectEmbedded.Descriptor,
            Composition.DirectValues => DirectValues.Descriptor,
            Composition.EarlyHealth => EarlyHealth.Descriptor,
            Composition.Embedded => EmbeddedDamage.Descriptor,
            Composition.Values => ValueDamageRoot.Descriptor,
            _ => DamageBehavior.Descriptor
        };
        BehaviorDescriptor[] extraRoots = composition is Composition.SplitRoots or Composition.SplitSingles
            ? [BossRoot.Descriptor, ShieldRoot.Descriptor, BossShieldRoot.Descriptor] : [];

        // Explicit order fixes both Many sequences, independently of representation.
        return new BehaviorRuntime(world, initialPoolSize: 0, descriptors: [
            root, .. extraRoots,
            valueSingles ? ValueStandardCalculator.Descriptor : StandardCalculator.Descriptor,
            valueSingles ? ValueBossCalculator.Descriptor : BossCalculator.Descriptor,
            valueMany ? ValueArmorBehavior.Descriptor : ArmorBehavior.Descriptor,
            valueMany ? ValueResistanceBehavior.Descriptor : ResistanceBehavior.Descriptor,
            valueMany ? ValueInvincibleBehavior.Descriptor : InvincibleBehavior.Descriptor,
            valueSingles ? ValueShieldBehavior.Descriptor : ShieldBehavior.Descriptor,
            valueMany ? ValueReflectBehavior.Descriptor : ReflectBehavior.Descriptor,
            valueMany ? ValueRageBehavior.Descriptor : RageBehavior.Descriptor,
            valueMany ? ValueStatisticsBehavior.Descriptor : StatisticsBehavior.Descriptor
        ]);
    }

    public void Run() => _last = _runtime.ForEach<IDamageable>(static target => target.TakeDamage());

    // Same pool rotation as Run, without the per-entity callback.
    public void Bind() {
        foreach (var archetype in _runtime.World.Archetypes.AsSpan()) {
            using var lease = _runtime.Borrow<IDamageable>(archetype);
            for (var i = 0; i < archetype.ChunkCount; i++) lease.BindChunk(i);
        }
    }

    public void CheckRoots(int expected) {
        var roots = new HashSet<Type>();
        foreach (var archetype in _runtime.World.Archetypes.AsSpan()) {
            var implementations = _runtime.Explain(archetype).Contracts.Single(c => c.ContractType == typeof(IDamageable));
            if (implementations.Candidates.Count != 1 || implementations.SelectedImplementationType is not { } root)
                throw new InvalidOperationException("Expected exactly one active root per archetype");
            roots.Add(root);
        }
        if (roots.Count != expected) throw new InvalidOperationException($"Expected {expected} distinct roots, saw {roots.Count}");
    }

    public void Check(int count) {
        if (_last?.ProcessedEntityCount != count || _last.SkippedArchetypes.Count != 0 || _runtime.ActiveLeaseCount != 0)
            throw new InvalidOperationException("Incomplete traversal or outstanding lease");
        foreach (var archetype in _runtime.World.Archetypes.AsSpan())
            if (_runtime.GetPool(archetype).AvailableCount != _poolSize)
                throw new InvalidOperationException("Graph pool changed during traversal");
    }

    public void Dispose() => _runtime.Dispose();
}

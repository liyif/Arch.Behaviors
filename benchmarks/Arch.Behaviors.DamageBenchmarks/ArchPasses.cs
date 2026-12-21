using Arch.Core;

namespace Arch.Behaviors.DamageBenchmarks;

internal sealed class BranchPass(World world) {
    private readonly QueryDescription _all = new QueryDescription().WithAll<Hit, Health>();
    private Kernel _kernel = new(world);

    public void Run() => world.InlineEntityQuery<Kernel, Hit, Health>(in _all, ref _kernel);

    private readonly struct Kernel(World world) : IForEachWithEntity<Hit, Health> {
        public void Update(Entity entity, ref Hit hit, ref Health health) {
            var amount = Rules.Calculate(in hit);
            ref var boss = ref world.TryGetRef<Boss>(entity, out var exists);
            if (exists) amount = Rules.Limit(amount, in boss);
            ref var armor = ref world.TryGetRef<Armor>(entity, out exists);
            if (exists) amount = Rules.Reduce(amount, in armor);
            ref var resistance = ref world.TryGetRef<Resistance>(entity, out exists);
            if (exists) amount = Rules.Resist(amount, in resistance);
            ref var invincible = ref world.TryGetRef<Invincible>(entity, out exists);
            if (exists) amount = Rules.Block(amount, in invincible);
            ref var shield = ref world.TryGetRef<Shield>(entity, out exists);
            if (exists) amount = Rules.Absorb(amount, ref shield);
            hit.Last = amount;
            health.Current -= amount;
            ref var reflect = ref world.TryGetRef<Reflect>(entity, out exists);
            if (exists) Rules.Retaliate(amount, ref reflect);
            ref var rage = ref world.TryGetRef<Rage>(entity, out exists);
            if (exists) Rules.Enrage(amount, ref rage);
            ref var stats = ref world.TryGetRef<Statistics>(entity, out exists);
            if (exists) Rules.Record(amount, ref stats);
        }
    }
}

internal sealed class SystemsPass(World world) {
    private readonly QueryDescription _normal = new QueryDescription().WithAll<Hit, Health>().WithNone<Boss>();
    private readonly QueryDescription _boss = new QueryDescription().WithAll<Hit, Health, Boss>();
    private readonly QueryDescription _armor = new QueryDescription().WithAll<Hit, Health, Armor>();
    private readonly QueryDescription _resistance = new QueryDescription().WithAll<Hit, Health, Resistance>();
    private readonly QueryDescription _invincible = new QueryDescription().WithAll<Hit, Health, Invincible>();
    private readonly QueryDescription _unshielded = new QueryDescription().WithAll<Hit, Health>().WithNone<Shield>();
    private readonly QueryDescription _shielded = new QueryDescription().WithAll<Hit, Health, Shield>();
    private readonly QueryDescription _reflect = new QueryDescription().WithAll<Hit, Health, Reflect>();
    private readonly QueryDescription _rage = new QueryDescription().WithAll<Hit, Health, Rage>();
    private readonly QueryDescription _stats = new QueryDescription().WithAll<Hit, Health, Statistics>();

    public void Run() {
        world.InlineQuery<Standard, Hit>(in _normal);
        world.InlineQuery<Capped, Hit, Boss>(in _boss);
        world.InlineQuery<Reduce, Hit, Armor>(in _armor);
        world.InlineQuery<Resist, Hit, Resistance>(in _resistance);
        world.InlineQuery<Block, Hit, Invincible>(in _invincible);
        world.InlineQuery<Apply, Hit, Health>(in _unshielded);
        world.InlineQuery<Absorb, Hit, Health, Shield>(in _shielded);
        world.InlineQuery<Retaliate, Hit, Reflect>(in _reflect);
        world.InlineQuery<Enrage, Hit, Rage>(in _rage);
        world.InlineQuery<Record, Hit, Statistics>(in _stats);
    }

    private struct Standard : IForEach<Hit> {
        public void Update(ref Hit hit) => hit.Last = Rules.Calculate(in hit);
    }
    private struct Capped : IForEach<Hit, Boss> {
        public void Update(ref Hit hit, ref Boss boss) => hit.Last = Rules.Limit(Rules.Calculate(in hit), in boss);
    }
    private struct Reduce : IForEach<Hit, Armor> {
        public void Update(ref Hit hit, ref Armor armor) => hit.Last = Rules.Reduce(hit.Last, in armor);
    }
    private struct Resist : IForEach<Hit, Resistance> {
        public void Update(ref Hit hit, ref Resistance resistance) => hit.Last = Rules.Resist(hit.Last, in resistance);
    }
    private struct Block : IForEach<Hit, Invincible> {
        public void Update(ref Hit hit, ref Invincible immunity) => hit.Last = Rules.Block(hit.Last, in immunity);
    }
    private struct Apply : IForEach<Hit, Health> {
        public void Update(ref Hit hit, ref Health health) => health.Current -= hit.Last;
    }
    private struct Absorb : IForEach<Hit, Health, Shield> {
        public void Update(ref Hit hit, ref Health health, ref Shield shield) {
            hit.Last = Rules.Absorb(hit.Last, ref shield);
            health.Current -= hit.Last;
        }
    }
    private struct Retaliate : IForEach<Hit, Reflect> {
        public void Update(ref Hit hit, ref Reflect reflect) => Rules.Retaliate(hit.Last, ref reflect);
    }
    private struct Enrage : IForEach<Hit, Rage> {
        public void Update(ref Hit hit, ref Rage rage) => Rules.Enrage(hit.Last, ref rage);
    }
    private struct Record : IForEach<Hit, Statistics> {
        public void Update(ref Hit hit, ref Statistics stats) => Rules.Record(hit.Last, ref stats);
    }
}

// The benchmark knows the scene's possible compositions at setup. Extra tags do not
// require another kernel. A new composition would require rebuilding this schedule.
internal sealed class SpecializedPass(World world, int[] masks) {
    private readonly Action[] _queries = masks.Distinct().Select(mask => Specialized.Create(world, mask)).ToArray();

    public void Run() {
        foreach (var query in _queries) query();
    }
}

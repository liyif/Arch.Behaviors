using Arch.Core;

namespace Arch.Behaviors.DamageBenchmarks;

// Step is an independent scalar oracle. Only Check accesses Arch.
internal struct State {
    public Hit Hit;
    public Health Health;
    public Boss Boss;
    public Armor Armor;
    public Resistance Resistance;
    public Invincible Invincible;
    public Shield Shield;
    public Reflect Reflect;
    public Rage Rage;
    public Statistics Statistics;

    public static State Create(int i, int strikes) => new() {
        Hit = new Hit { Power = 9 + i * 37 % 119, Strikes = strikes, Last = -1 },
        Health = new Health { Current = 1_000_000_000_000L + i },
        Boss = new Boss { Limit = 35 + i % 47 },
        Armor = new Armor { Flat = i % 23 },
        Resistance = new Resistance { Percent = i * 13 % 75 },
        Invincible = new Invincible { Active = i % 7 == 0 },
        Shield = new Shield { Capacity = 12 + i % 65, Remaining = i % 11, Phase = i % 4 },
        Reflect = new Reflect { Percent = 15 + i % 46, Pending = i % 3 },
        Rage = new Rage { Points = i % 31 },
        Statistics = new Statistics { Total = i, Hits = i % 10 }
    };

    public void Step(int mask) {
        int damage = 0;
        for (int k = 1; k <= Hit.Strikes; k++) damage += Hit.Power / k;
        if ((mask & 1) != 0 && damage > Boss.Limit) damage = Boss.Limit;
        if ((mask & 2) != 0) damage -= Math.Min(damage, Armor.Flat);
        if ((mask & 4) != 0) damage -= (damage * Resistance.Percent + 99) / 100;
        if ((mask & 8) != 0 && Invincible.Active) damage = 0;
        if ((mask & 16) != 0) {
            var capacity = Shield.Phase == 0 ? Shield.Capacity : Shield.Remaining;
            Shield.Remaining = Math.Max(0, capacity - damage);
            Shield.Phase = (Shield.Phase + 1) % 4;
            damage = Math.Max(0, damage - capacity);
        }
        Hit.Last = damage;
        Health.Current -= damage;
        if ((mask & 32) != 0) Reflect.Pending += damage * Reflect.Percent / 100;
        if ((mask & 64) != 0) Rage.Points += damage / 10 + (damage % 10 == 0 ? 0 : 1);
        if ((mask & 128) != 0) {
            Statistics.Total += damage;
            if (damage != 0) Statistics.Hits++;
        }
    }

    public void Check(World world, Entity entity, int mask, int frame) {
        CheckValue(Hit);
        CheckValue(Health);
        CheckValue(Boss, 1);
        CheckValue(Armor, 2);
        CheckValue(Resistance, 4);
        CheckValue(Invincible, 8);
        CheckValue(Shield, 16);
        CheckValue(Reflect, 32);
        CheckValue(Rage, 64);
        CheckValue(Statistics, 128);

        void CheckValue<T>(T expected, int bit = 0) where T : struct {
            bool present = bit == 0 || (mask & bit) != 0;
            if (world.TryGet<T>(entity, out var actual) != present || (present && !expected.Equals(actual)))
                throw new InvalidOperationException($"{typeof(T).Name} mismatch for {entity}, mask {mask}, frame {frame}");
        }
    }
}

internal static class Verification {
    public static void Check(Scene scene, Action run, BehaviorPass? behaviors = null) {
        var spec = scene.Spec;
        var expected = new State[spec.Entities];
        for (var i = 0; i < spec.Entities; i++) expected[i] = State.Create(i, spec.Strikes);
        // At least one complete pool rotation and two shield recharge cycles.
        for (var frame = 1; frame <= 8; frame++) {
            run();
            behaviors?.Check(spec.Entities);
            for (var i = 0; i < expected.Length; i++) {
                var mask = scene.Masks[i / (spec.Entities / spec.Archetypes)];
                expected[i].Step(mask);
                expected[i].Check(scene.World, scene.Targets[i], mask, frame);
            }
        }
    }

    public static void All() {
        foreach (var spec in Scenario.Matrix.Append(new Scenario(8192, 256, Layout.AllMasks, 4)))
            AllPaths(spec);
    }

    public static void AllPaths(Scenario spec) {
        using (var scene = new Scene(spec)) {
            Console.Write($"{spec}: branch 1/{spec.Entities}, systems 10/{scene.SystemVisits}, " +
                $"specialized {scene.Masks.Distinct().Count()}/{spec.Entities}, behaviors 1/{spec.Entities} ... ");
            Check(scene, new BranchPass(scene.World).Run);
        }
        using (var scene = new Scene(spec)) Check(scene, new SystemsPass(scene.World).Run);
        using (var scene = new Scene(spec)) Check(scene, new SpecializedPass(scene.World, scene.Masks).Run);
        foreach (var composition in Enum.GetValues<Composition>()) {
            using var scene = new Scene(spec);
            using var pass = new BehaviorPass(scene.World, composition: composition);
            Check(scene, pass.Run, pass);
        }
        using (var scene = new Scene(spec))
        using (var pass = new BehaviorPass(scene.World, poolSize: 1)) Check(scene, pass.Run, pass);
        Console.WriteLine("OK");
    }
}

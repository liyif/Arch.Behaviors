namespace Arch.Behaviors.DamageBenchmarks;

// One incoming attack per entity per frame. Last is also the inter-system scratch value.
internal struct Hit { public int Power, Strikes, Last; }
internal struct Health { public long Current; }
internal struct Boss { public int Limit; }
internal struct Armor { public int Flat; }
internal struct Resistance { public int Percent; }
internal struct Invincible { public bool Active; }
internal struct Shield { public int Capacity, Remaining, Phase; }
internal struct Reflect { public int Percent; public long Pending; }
internal struct Rage { public long Points; }
internal struct Statistics { public long Total, Hits; }

internal static class Rules {
    public static int Calculate(in Hit hit) {
        // Additional strikes have diminishing power. The number is scenario data.
        var total = hit.Power;
        for (var i = 1; i < hit.Strikes; i++) total += hit.Power / (i + 1);
        return total;
    }

    public static int Limit(int amount, in Boss boss) => Math.Min(amount, boss.Limit);
    public static int Reduce(int amount, in Armor armor) => Math.Max(0, amount - armor.Flat);
    public static int Resist(int amount, in Resistance resistance) => amount * (100 - resistance.Percent) / 100;
    public static int Block(int amount, in Invincible invincible) => invincible.Active ? 0 : amount;
    public static int Absorb(int amount, ref Shield shield) {
        if (shield.Phase == 0) shield.Remaining = shield.Capacity;
        shield.Phase = (shield.Phase + 1) & 3;
        var absorbed = Math.Min(amount, shield.Remaining);
        shield.Remaining -= absorbed;
        return amount - absorbed;
    }

    // Record retaliation on the defender. No cross-entity writes or ordering between targets.
    public static void Retaliate(int amount, ref Reflect reflect) => reflect.Pending += amount * reflect.Percent / 100;
    public static void Enrage(int amount, ref Rage rage) => rage.Points += (amount + 9) / 10;
    public static void Record(int amount, ref Statistics stats) {
        stats.Total += amount;
        if (amount > 0) stats.Hits++;
    }
}

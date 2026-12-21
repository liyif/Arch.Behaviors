using System.Numerics;
using Arch.Core;

namespace Arch.Behaviors.DamageBenchmarks;

public enum Layout { Bare, Pair, Quartet, Full, Mixed, Sparse, AllMasks }

public sealed record Scenario(int Entities, int Archetypes, Layout Layout, int Strikes = 1) {
    public override string ToString() => $"{Layout}-{Entities}-{Archetypes}x{Strikes}";

    public static readonly Scenario[] Main = [
        new(4096, 32, Layout.Full), new(4096, 32, Layout.Mixed), new(4096, 32, Layout.Sparse)
    ];

    public static readonly Scenario[] Matrix = [
        ..Main,
        new(4096, 32, Layout.Bare), new(4096, 32, Layout.Pair), new(4096, 32, Layout.Quartet),
        new(4096, 1, Layout.Mixed), new(4096, 8, Layout.Mixed), new(4096, 128, Layout.Mixed),
        new(65536, 32, Layout.Mixed), new(262144, 32, Layout.Mixed),
        new(4096, 32, Layout.Mixed, 4), new(4096, 32, Layout.Mixed, 16)
    ];

    // Adjacent Mixed masks are complements. Each bit is present on half the targets.
    public int Mask(int group) => Layout switch {
        Layout.Bare => 0,
        Layout.Pair => 0b0001_0010,
        Layout.Quartet => 0b1101_0010,
        Layout.Full => 255,
        Layout.Mixed => ((group / 2 * 73 + 51) & 127) ^ ((group & 1) * 255),
        Layout.Sparse => group % 4 == 0 ? 1 << (group / 4 % 8) : 0,
        Layout.AllMasks => group,
        _ => throw new ArgumentOutOfRangeException()
    };
}

internal sealed class Scene : IDisposable {
    private struct Tag0;
    private struct Tag1;
    private struct Tag2;
    private struct Tag3;
    private struct Tag4;
    private struct Tag5;
    private struct Tag6;
    private struct Tag7;

    // Bit order agrees with generate-specialized.py. Tags vary fragmentation independently.
    private static readonly ComponentType[] Optional = [
        Component<Boss>.ComponentType, Component<Armor>.ComponentType, Component<Resistance>.ComponentType,
        Component<Invincible>.ComponentType, Component<Shield>.ComponentType, Component<Reflect>.ComponentType,
        Component<Rage>.ComponentType, Component<Statistics>.ComponentType
    ];
    private static readonly ComponentType[] Tags = [
        Component<Tag0>.ComponentType, Component<Tag1>.ComponentType, Component<Tag2>.ComponentType,
        Component<Tag3>.ComponentType, Component<Tag4>.ComponentType, Component<Tag5>.ComponentType,
        Component<Tag6>.ComponentType, Component<Tag7>.ComponentType
    ];

    public readonly World World = World.Create();
    public readonly Entity[] Targets;
    public readonly int[] Masks;
    public readonly Scenario Spec;

    public Scene(Scenario spec) {
        Spec = spec;
        Targets = new Entity[spec.Entities];
        Masks = Enumerable.Range(0, spec.Archetypes).Select(spec.Mask).ToArray();
        if (spec.Entities % spec.Archetypes != 0 || spec.Archetypes > 256)
            throw new ArgumentException("Expected equal populations and at most 256 archetypes");
        var perGroup = spec.Entities / spec.Archetypes;
        for (var g = 0; g < Masks.Length; g++) {
            var mask = Masks[g];
            ComponentType[] types = [
                Component<Hit>.ComponentType, Component<Health>.ComponentType,
                .. Optional.Where((_, bit) => (mask & (1 << bit)) != 0),
                .. Tags.Where((_, bit) => (g & (1 << bit)) != 0)
            ];
            for (var j = 0; j < perGroup; j++) {
                var i = g * perGroup + j;
                var entity = Targets[i] = World.Create(types);
                var initial = State.Create(i, spec.Strikes);
                World.Get<Hit>(entity) = initial.Hit;
                World.Get<Health>(entity) = initial.Health;
                if ((mask & 1) != 0) World.Get<Boss>(entity) = initial.Boss;
                if ((mask & 2) != 0) World.Get<Armor>(entity) = initial.Armor;
                if ((mask & 4) != 0) World.Get<Resistance>(entity) = initial.Resistance;
                if ((mask & 8) != 0) World.Get<Invincible>(entity) = initial.Invincible;
                if ((mask & 16) != 0) World.Get<Shield>(entity) = initial.Shield;
                if ((mask & 32) != 0) World.Get<Reflect>(entity) = initial.Reflect;
                if ((mask & 64) != 0) World.Get<Rage>(entity) = initial.Rage;
                if ((mask & 128) != 0) World.Get<Statistics>(entity) = initial.Statistics;
            }
        }
        if (World.Archetypes.Count != spec.Archetypes) throw new InvalidOperationException("Unexpected topology");
    }

    public int SystemVisits => Masks.Sum(mask => 2 + BitOperations.PopCount((uint)(mask & ~17)))
        * (Spec.Entities / Spec.Archetypes);

    public void Dispose() => World.Dispose();
}

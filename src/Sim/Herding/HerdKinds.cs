using System.Collections.Immutable;
using Terra.Sim.Core;

namespace Terra.Sim.Herding;

public enum HerdType : byte
{
    Sheep,
    Deer,
    Rabbits,

    /// <summary>Wild ones. The pigs that people keep are another kind.</summary>
    WildPigs,
}

/// <summary>One row of the table of animals that live in groups. Lengths are millimetres, and speeds are millimetres in a tick.</summary>
/// <remarks>It is a class and not a record, because each record is a part of the saves.</remarks>
/// <param name="most">The most animals of one group.</param>
/// <param name="pace">The speed of a calm walk.</param>
/// <param name="run">The speed when they are behind, or when they flee.</param>
/// <param name="apart">The room of one animal in the group.</param>
public sealed class HerdKind(int most, int pace, int run, int apart)
{
    public int Most => most;

    public int Pace => pace;

    public int Run => run;

    public int Apart => apart;

    /// <summary>Null for animals that belong to people.</summary>
    public WildLife? Wild { get; init; }
}

/// <summary>How a wild herd lives, and what a hunter gets.</summary>
/// <param name="meat">The meat of one grown animal.</param>
/// <param name="fear">Somebody who is nearer than this makes them run.</param>
/// <param name="flight">How far they run.</param>
/// <param name="range">How far they walk from their home.</param>
/// <param name="cast">A person can throw at them from here.</param>
/// <param name="births">In these seasons each pair gets one young, and the young of the last time are grown.</param>
public sealed class WildLife(int meat, int fear, int flight, int range, int cast, params ImmutableArray<Season> births)
{
    /// <summary>In thousandths of all squares of the land with a side of <see cref="HerdStage.Slot"/>, that have such a herd.</summary>
    public int Share { get; init; } = 1_000;

    /// <summary>So far from the first houses at the start of a game, in millimetres.</summary>
    public int FromVillage { get; init; }

    public int Meat => meat;

    public int Fear => fear;

    public int Flight => flight;

    public int Range => range;

    public int Cast => cast;

    public ImmutableArray<Season> Births => births;

    /// <summary>People can also catch it with a stone from the ground.</summary>
    public bool IsSmall { get; init; }
}

/// <summary>All animals in groups. The sheep are tame. A new wild animal is one more row, and its look in <c>Game/Life/HerdLook</c>.</summary>
public static class HerdKinds
{
    private static readonly HerdKind[] Kinds =
    [
        // Sheep
        new(12, 190, 300, 1_000),

        // Deer
        new(8, 95, 950, 2_900) { Wild = new(10, 9_000, 52_000, 34_000, 16_000, Season.Spring) },

        // Rabbits: they have young again and again.
        new(10, 80, 650, 1_300) { Wild = new(2, 4_500, 20_000, 12_000, 10_000, Season.Spring, Season.Summer, Season.Autumn) { IsSmall = true } },

        // Wild pigs: they give the most, and only some places have them, away from the first houses.
        new(7, 85, 800, 1_800) { Wild = new(12, 8_000, 45_000, 30_000, 14_000, Season.Spring) { Share = 600, FromVillage = 100_000 } },
    ];

    public static HerdKind Of(HerdType type) => Kinds[(int)type];

    /// <summary>The animals that people hunt.</summary>
    public static ImmutableArray<HerdType> Wild { get; } = [.. Enum.GetValues<HerdType>().Where(type => Of(type).Wild is not null)];
}

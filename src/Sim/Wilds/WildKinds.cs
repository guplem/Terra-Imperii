using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Wilds;

/// <summary>How a source comes back after somebody took all of it.</summary>
public enum Regrowth : byte
{
    /// <summary>It goes away with its last unit.</summary>
    Never,

    /// <summary>It is full again when its first season comes.</summary>
    EachYear,

    /// <summary>It is full again after one day of growth. Nothing grows in winter.</summary>
    AfterADay,
}

/// <summary>One row of the table of sources.</summary>
/// <remarks>It is a class and not a record, because each record is a part of the saves.</remarks>
/// <param name="good">What the hands take.</param>
/// <param name="most">The units of a full source.</param>
/// <param name="ticks">The time of an average adult for one unit.</param>
/// <param name="from">The first season with something to take.</param>
/// <param name="to">The last season with something to take.</param>
/// <param name="comes">How it comes back.</param>
public sealed class WildKind(Good good, int most, int ticks, Regrowth comes, Season from = Season.Spring, Season to = Season.Winter)
{
    public Good Good => good;

    public int Most => most;

    public int Ticks => ticks;

    public Regrowth Comes => comes;

    public Season From => from;

    public Season To => to;

    public bool IsRipe(Season season) => season >= from && season <= to;
}

public static class WildKinds
{
    private static readonly WildKind[] Kinds =
    [
        // BerryBush
        new(Good.Berries, 4, 60, Regrowth.EachYear, Season.Summer, Season.Autumn),

        // FruitTree
        new(Good.Berries, 8, 45, Regrowth.EachYear, Season.Autumn, Season.Autumn),

        // Greens
        new(Good.Greens, 3, 70, Regrowth.EachYear, Season.Spring, Season.Spring),

        // HighGrass and Reeds
        new(Good.Straw, 4, 60, Regrowth.AfterADay),
        new(Good.Straw, 4, 60, Regrowth.AfterADay),

        // LooseStones: a person looks for them, so it is slower than it seems. Else nobody needs a quarry.
        new(Good.Stone, 4, 140, Regrowth.Never),
    ];

    public static WildKind Of(WildType type) => Kinds[(int)type];

    /// <summary>The goods that people find with no building.</summary>
    public static IReadOnlyList<Good> Goods { get; } = [.. Kinds.Select(kind => kind.Good).Distinct()];
}

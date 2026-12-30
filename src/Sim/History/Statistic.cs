using Terra.Sim.Actions;
using Terra.Sim.Goods;

namespace Terra.Sim.History;

/// <summary>
/// One number that says what a city did since its first day. The page of the player shows them in this order. A save keeps the
/// names, so a new one can stand anywhere.
/// </summary>
public enum Statistic : byte
{
    /// <summary>A tree counts when it falls. A young one that makes room for a house does not.</summary>
    TreesCut,
    SacksHarvested,

    /// <summary>Only food, so neither straw nor reeds.</summary>
    PlantsGathered,
    SacksMilled,
    LoavesBaked,

    /// <summary>The jugs that somebody draws for the work. What people drink at the well does not count.</summary>
    WaterDrawn,
    ClayDug,

    /// <summary>Small stones and large blocks, from a pit or from the ground.</summary>
    StonesDug,

    /// <summary>The stones and blocks in a building that is ready. Roads and bridges grow cell by cell, so they do not count.</summary>
    StonesLaid,
    BuildingsFinished,
    LessonsGiven,
    ChildrenBorn,
    PeopleArrived,
    LoavesEaten,

    /// <summary>Both sides did all that they promised. A present is a deal too.</summary>
    DealsKept,
}

/// <summary>One row of the table of statistics.</summary>
/// <remarks>It is a class and not a record, because each record is a part of the saves.</remarks>
/// <param name="deeds">The deeds that bring the goods. With none, the rule where the thing happens counts it with <see cref="Statistics.Add"/>.</param>
/// <param name="goods">The goods that count.</param>
public sealed class StatisticKind(IReadOnlyList<Deed> deeds, IReadOnlyList<Good> goods)
{
    /// <summary>These goods, when they come from this deed.</summary>
    public bool Counts(Deed deed, Good good) => deeds.Contains(deed) && goods.Contains(good);
}

public static class StatisticKinds
{
    private static readonly Good[] Stones = [Good.Stone, Good.Block];

    private static readonly StatisticKind Event = new([], []);

    // In the order of the names.
    private static readonly StatisticKind[] Kinds =
    [
        Event, // TreesCut
        new([Deed.Harvest], [.. GoodKinds.All.Where(good => GoodKinds.Of(good).Crop is not null)]),
        new([Deed.Gather], GoodKinds.Foods),
        new([Deed.Grind], [Good.Flour]),
        new([Deed.Bake], [Good.Bread]),
        new([Deed.DrawWater], [Good.Water]),
        new([Deed.Dig], [Good.Clay]),
        new([Deed.Dig, Deed.Gather], Stones),
        Event, // StonesLaid
        Event, // BuildingsFinished
        Event, // LessonsGiven
        Event, // ChildrenBorn
        Event, // PeopleArrived
        new([Deed.Eat], [Good.Bread]),
        Event, // DealsKept
    ];

    public static IReadOnlyList<Statistic> All { get; } = Enum.GetValues<Statistic>();

    public static StatisticKind Of(Statistic statistic) => Kinds[(int)statistic];

    /// <summary>The units of these goods that count as stones in a wall.</summary>
    internal static int StonesIn(Amounts goods) => Stones.Sum(stone => goods[stone]);
}

using Terra.Sim.Actions;
using Terra.Sim.Core;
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

    /// <summary>In bowls. Only food, so neither straw nor reeds.</summary>
    WildFoodGathered,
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

/// <summary>The statistics that count goods by themselves. For all others, the rule where the thing happens calls <see cref="Statistics.Add"/>.</summary>
public static class StatisticKinds
{
    private static readonly Good[] Stones = [Good.Stone, Good.Block];

    // Which goods count, and the deeds that bring them.
    private static readonly (Statistic Statistic, Deed[] Deeds, Good[] Goods)[] Kinds =
    [
        (Statistic.SacksHarvested, [Deed.Harvest], [.. GoodKinds.All.Where(good => GoodKinds.Of(good).Crop is not null)]),
        (Statistic.WildFoodGathered, [Deed.Gather], [.. GoodKinds.Foods]),
        (Statistic.SacksMilled, [Deed.Grind], [Good.Flour]),
        (Statistic.LoavesBaked, [Deed.Bake], [Good.Bread]),
        (Statistic.WaterDrawn, [Deed.DrawWater], [Good.Water]),
        (Statistic.ClayDug, [Deed.Dig], [Good.Clay]),
        (Statistic.StonesDug, [Deed.Dig, Deed.Gather], Stones),
        (Statistic.LoavesEaten, [Deed.Eat, Deed.Cook], [Good.Bread]),
    ];

    public static IReadOnlyList<Statistic> All { get; } = Enum.GetValues<Statistic>();

    /// <summary>Counts this good in each statistic that has it, when it comes from this deed.</summary>
    internal static void Count(World world, int city, Deed deed, Good good, int amount, Entity person)
    {
        // Many deeds end in each tick, so this makes no query and no new memory.
        foreach (var (statistic, deeds, goods) in Kinds)
        {
            if (Array.IndexOf(deeds, deed) >= 0 && Array.IndexOf(goods, good) >= 0)
            {
                Statistics.Add(world, city, statistic, amount, person);
            }
        }
    }

    /// <summary>This good from this deed is a part of the statistic.</summary>
    public static bool Counts(Statistic statistic, Deed deed, Good good) => Kinds.Any(kind => kind.Statistic == statistic && kind.Deeds.Contains(deed) && kind.Goods.Contains(good));

    /// <summary>The units of these goods that count as stones in a wall.</summary>
    public static int StonesIn(Amounts goods) => Stones.Sum(stone => goods[stone]);
}

using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Sight;

namespace Terra.Play.Words;

/// <summary>What the ground gives: how rich a place is, what is left, and for how long.</summary>
public static class DigWords
{
    // In percent of the usual speed.
    private const int Good = 90;
    private const int Rich = 115;

    // In metres, in a straight line. From here on, the walk to a meal takes a large part of the day.
    private const int LongWalk = 120;

    /// <summary>The place in one line, for a plan and for a building, or null for a building that does not dig or finds nothing any more.</summary>
    public static (string Text, string Brief)? Ground(World world, Texts texts, Building building)
    {
        if (building.Kind.Digs == Sim.Goods.Good.None || !Digging.HasLeft(world, building))
        {
            return null;
        }
        var pace = Digging.Pace(world, building);
        var key = pace < Good ? "dig.poor" : pace < Rich ? "dig.good" : "dig.rich";
        return (FoodAway(world, building) is { } metres ? texts["dig.food-far", texts[key, pace], metres] : texts[key, pace], texts[$"{key}.brief"]);
    }

    // A far place costs its people a long walk to each meal, and the player must know it before the click.
    private static long? FoodAway(World world, Building digger)
    {
        var stores = world.Ours<Building>().Where(item => item.Component.Kind.StoresFood && Storage.IsStore(world, item.Entity)).Select(item => Digging.Apart(digger.Middle, item.Component.Middle)).ToArray();
        return stores.Length > 0 && stores.Min() is var metres && metres >= LongWalk ? (metres + 5) / 10 * 10 : null;
    }

    /// <summary>What is left under the place, and for how many years at the speed of the last year. It is null when nothing can end.</summary>
    public static string? Left(World world, Texts texts, Building building)
    {
        if (Digging.Under(world, building) is not (_, { Left: > 0 } deposit) || Digging.IsEndless(world))
        {
            return null;
        }
        var units = Units(texts, building, deposit.Left);
        return Years(world, deposit) is not { } years ? texts["dig.left", units]
            : years < 1 ? texts["dig.left-short", units]
            : texts["dig.left-years", units, texts["dig.years", years]];
    }

    /// <summary>What so many units of the ground give in this building. The last piece is smaller, and it counts.</summary>
    internal static string Units(Texts texts, Building digger, int ground) =>
        texts[$"units.{Out(digger)}", (ground + digger.Kind.GroundForOne - 1) / digger.Kind.GroundForOne];

    private static Good Out(Building digger) => digger.Kind.Recipe!.Out;

    /// <summary>At the speed of the last year, the ground is empty in less than a year.</summary>
    public static bool IsAlmostEmpty(World world, Building building) =>
        !Digging.IsEndless(world) && Digging.Under(world, building) is (_, { Left: > 0 } deposit) && Years(world, deposit) is < 1;

    /// <summary>
    /// Where the next quarry can stand, or what to do when we know no such place. It is null during the first look. The
    /// place is the one of the guide, so a click leads to it.
    /// </summary>
    internal static string? Next(World world, Texts texts, Building old, Building? next)
    {
        if (next is null)
        {
            return !DigGround.Of(world, old.Type).HasLooked ? null
                : Vision.Of(world).IsMapKnown ? texts["dig.no-next", texts[$"good.{Out(old)}"]]
                : texts["dig.unknown"];
        }
        var metres = Math.Max(10, (Digging.Apart(old.Middle, next.Middle) + 5) / 10 * 10);
        return texts["dig.next", metres, texts[$"way.{Way(old.Middle, next.Middle)}"]];
    }

    /// <summary>One of eight directions, such as "NorthEast".</summary>
    public static string Way(Position from, Position to)
    {
        long east = to.X - from.X;
        long south = to.Z - from.Z;
        var down = Math.Abs(south) * 5 < Math.Abs(east) * 2 ? "" : south > 0 ? "South" : "North";
        var across = Math.Abs(east) * 5 < Math.Abs(south) * 2 ? "" : east > 0 ? "East" : "West";
        return down + across;
    }

    // The city takes from all its zones together, so each one gets its part. In the first day, nobody can say it.
    private static int? Years(World world, Deposit deposit)
    {
        if (CityHistory.Of(world)?.Samples.Items is not { Count: > 0 } samples)
        {
            return null;
        }
        var now = Dug(world, GoodsLog.Of(world), deposit.Good);
        var before = samples.Where(sample => sample.At >= world.Now - Calendar.TicksPerYear).MinBy(sample => sample.At);
        if (before is null || world.Now - before.At < Calendar.TicksPerDay || now <= Dug(world, before.Goods, deposit.Good))
        {
            return null;
        }
        var zones = world.Ours<Building>().Where(item => item.Component.Kind.Digs == deposit.Good)
            .Select(item => Digging.Under(world, item.Component)?.Deposit).Where(zone => zone is { Left: > 0 }).Select(zone => zone!.Zone).Distinct().Count();
        var inAYear = (now - Dug(world, before.Goods, deposit.Good)) * (long)Calendar.TicksPerYear / (world.Now - before.At);
        return (int)(deposit.Left * (long)Math.Max(1, zones) / Math.Max(1, inAYear));
    }

    // One zone gives stones and blocks, and a block takes more of it.
    private static int Dug(World world, GoodsLog log, Good material) =>
        OpenDesigns.Kinds(world).Where(kind => kind.Digs == material).DistinctBy(kind => kind.Recipe!.Out).Sum(kind => log.Made[kind.Recipe!.Out] * kind.GroundForOne);
}

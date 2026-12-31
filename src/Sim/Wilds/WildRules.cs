using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Cities;
using Terra.Sim.Terrain;

namespace Terra.Sim.Wilds;

/// <summary>What a source gives now, and what happens when hands take it.</summary>
public static class WildRules
{
    /// <summary>The units that somebody can take now.</summary>
    public static int Left(Wild wild, long now)
    {
        var kind = wild.Kind;
        return !kind.IsRipe(Clock.SeasonOf(now)) ? 0
            : IsBack(wild, now) ? kind.Most
            : wild.Left;
    }

    /// <summary>
    /// How full the source looks, from 0 to 1000. The fruits of the next harvest grow in the season before it, and straw grows
    /// from the ground again.
    /// </summary>
    public static int Fullness(Wild wild, long now)
    {
        var kind = wild.Kind;
        if (Left(wild, now) is var left and > 0)
        {
            return left * 1000 / kind.Most;
        }
        if (kind.Comes == Regrowth.AfterADay)
        {
            return (int)Math.Clamp((Clock.WarmTicks(now) - Clock.WarmTicks(wild.Picked)) * 1000 / Calendar.TicksPerDay, 0, 1000);
        }
        var before = ((int)kind.From + Calendar.DaysPerYear - 1) % Calendar.DaysPerYear;
        return kind.Comes == Regrowth.EachYear && !kind.IsRipe(Clock.SeasonOf(now)) && (int)Clock.SeasonOf(now) == before
            ? Clock.TimeOfDay(now) * 1000 / Calendar.TicksPerDay
            : 0;
    }

    /// <summary>The first tick when the source is full again, or null when it never comes back or when something is still there.</summary>
    public static long? NextHarvest(Wild wild, long now)
    {
        if (Left(wild, now) > 0 || wild.Kind.Comes == Regrowth.Never)
        {
            return null;
        }
        if (wild.Kind.Comes == Regrowth.EachYear)
        {
            var start = StartOfYear(now) + ((int)wild.Kind.From * Calendar.TicksPerDay);
            return start > now ? start : start + Calendar.TicksPerYear;
        }
        var missing = Calendar.TicksPerDay - (Clock.WarmTicks(now) - Clock.WarmTicks(wild.Picked));
        var toWinter = Clock.IsWinter(now) ? 0 : Clock.WarmTicks(StartOfYear(now) + Calendar.TicksPerYear) - Clock.WarmTicks(now);
        return missing <= toWinter ? now + missing : StartOfYear(now) + Calendar.TicksPerYear + missing - toWinter;
    }

    internal static Refusal Check(World world, Entity person, Entity target) =>
        !world.TryGet<Wild>(target, out var wild) ? Refusal.WrongPlace
        : Left(wild, world.Now) == 0 ? Refusal.NotReady
        : world.Get<Hands>(person).Room(wild.Kind.Good, Body.MostWeight(world.Get<Citizen>(person), world.Now)) > 0 ? Refusal.None
        : Refusal.HandsFull;

    internal static int Ticks(World world, Entity target) => world.TryGet<Wild>(target, out var wild) ? wild.Kind.Ticks : 1;

    /// <summary>One unit goes from the source into the hands.</summary>
    internal static void Take(World world, Entity person, Entity target)
    {
        var wild = world.Get<Wild>(target);
        var left = Left(wild, world.Now) - 1;
        if (left == 0 && wild.Kind.Comes == Regrowth.Never)
        {
            world.Destroy(target);
        }
        else
        {
            world.Set(target, wild with { Left = left, Picked = world.Now });
        }
        world.Set(person, world.Get<Hands>(person).With(wild.Kind.Good, 1));
        GoodsLog.Make(world, Ownership.Of(world, person), wild.Kind.Good, 1);
        Statistics.Add(world, Ownership.Of(world, person), Deed.Gather, wild.Kind.Good, 1, person);
    }

    /// <summary>A building, a road or a field takes this ground, so nothing wild grows there any more.</summary>
    internal static void Clear(World world, Func<Cell, bool> covers)
    {
        foreach (var (entity, _) in world.All<Wild>())
        {
            if (covers(Cell.Of(world.Get<Position>(entity))))
            {
                world.Destroy(entity);
            }
        }
    }

    private static bool IsBack(Wild wild, long now) => wild.Picked < 0 || wild.Kind.Comes switch
    {
        Regrowth.EachYear => wild.Picked < StartOfYear(now) + ((int)wild.Kind.From * Calendar.TicksPerDay),
        Regrowth.AfterADay => Clock.WarmTicks(now) - Clock.WarmTicks(wild.Picked) >= Calendar.TicksPerDay,
        _ => false,
    };

    private static long StartOfYear(long now) => now / Calendar.TicksPerYear * Calendar.TicksPerYear;
}

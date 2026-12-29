using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Sight;

namespace Terra.Sim.Deals;

/// <summary>Does what the two cities promised, and sees when somebody does not.</summary>
public static class Promises
{
    /// <summary>A person who starts later comes home at night.</summary>
    private const int LastStart = DiplomacySystem.LastStart;

    public static void Begin(World world, Entity deal, int giver, int taker, DealPart part)
    {
        var left = part.Kind switch
        {
            DealKind.Goods => part.Loads,
            DealKind.People => 1,
            _ => 0,
        };
        // The host gives the place of a guest for ever. An owner takes the building away.
        var land = part.Kind == DealKind.Land && Ownership.Of(world, new(part.Place)) == taker
            ? GiveLand(world, giver, taker, world.Get<Building>(new(part.Place)).Middle)
            : 0;
        var promise = new Promise(deal.Id, giver, taker, part, left, Deadline(world.Now, DaysFor(part)), land);
        world.Set(world.Create(), promise.IsLasting ? promise with { Due = part.Kind == DealKind.Peace ? Peaces.Ends(world, part) : world.Now + Calendar.TicksPerYear } : promise);
        if (part.Kind == DealKind.Land && land == 0)
        {
            Demolishing.Clear(world, new(part.Place));
            // The deal is the answer to the complaints about it.
            Settle(world, promise, Talks.Settled);
        }
        if (part.Kind == DealKind.View)
        {
            Sights.Tell(world, giver, taker, Teller.Friend);
        }
    }

    public static void Look(World world, Entity entity, Promise promise)
    {
        switch (promise.Part.Kind)
        {
            case DealKind.Goods:
                Wait(world, entity, promise);
                break;
            case DealKind.Land:
                Land(world, entity, promise);
                break;
            case DealKind.Knowledge or DealKind.People:
                Movers.Send(world, entity, promise);
                break;
            case DealKind.View when world.Now % Calendar.TicksPerDay < DealSystem.Interval:
                Sights.Tell(world, promise.Giver, promise.Taker, Teller.Friend);
                break;
        }
        // One of the family is there already, so the others come too.
        var isArriving = promise is { Part.Kind: DealKind.People, Left: 0 };
        if (!world.TryGet<Promise>(entity, out var now) || world.Now < now.Due || isArriving)
        {
            return;
        }
        if (promise.IsLasting)
        {
            DealRules.Keep(world, entity);
        }
        else if (promise.Part.Kind == DealKind.Goods && world.All<Journey>().Any(item => item.Component.Subject == entity.Id && item.Component.Stage != Stage.Return))
        {
            return; // Somebody is on the way with it.
        }
        else if (IsNobodysFault(world, promise))
        {
            DealRules.Forget(world, entity);
        }
        else
        {
            DealRules.Break(world, new(promise.Deal), promise.Giver);
        }
    }

    // The goods were there and nobody came for them, or the other city has no home for the family that would go. And nobody owes a present.
    private static bool IsNobodysFault(World world, Promise promise) => promise.Part.Kind switch
    {
        DealKind.Goods => IsBrought(world, promise) || DealRules.Stock(world, promise.Giver, promise.Part.Load.Good).Stored >= Math.Min(promise.Missing, promise.Part.Load.Amount),
        DealKind.People => Movers.HasNoRoom(world, promise.Giver, promise.Taker),
        _ => false,
    };

    /// <summary>The deal is over. A house that still stands there is an open matter again.</summary>
    public static void End(World world, Entity entity, Promise promise)
    {
        // Who is on the way for it sees that the promise is gone, and goes home.
        if (promise.Part.Kind == DealKind.Land && promise.Land == 0 && world.Has<Building>(new(promise.Part.Place)))
        {
            Settle(world, promise, Talks.Refused);
        }
        world.Destroy(entity);
    }

    /// <summary>So many goods of the promise are in the store of the other city.</summary>
    public static void Carried(World world, Entity entity, int units)
    {
        if (!world.TryGet<Promise>(entity, out var promise))
        {
            return;
        }
        var whole = Math.Max(1, promise.Part.Load.Amount);
        var (left, extra) = (promise.Left - ((promise.Extra + units) / whole), (promise.Extra + units) % whole);
        if (left <= 0)
        {
            DealRules.Keep(world, entity);
            return;
        }
        // While the goods come, nobody counts the days.
        world.Set(entity, promise with { Left = left, Extra = extra });
        foreach (var (other, known) in DealRules.PromisesOf(world, new(promise.Deal)))
        {
            // The same people carry the other goods of this side, one after the other.
            if (known.Giver == promise.Giver && known.Part.Kind == DealKind.Goods)
            {
                world.Set(other, known with { Due = Math.Max(known.Due, Deadline(world.Now)) });
            }
        }
    }

    /// <summary>After enough days in which people travel. In winter nobody does.</summary>
    public static long Deadline(long now, int least = DealKinds.DaysToKeep)
    {
        var end = now;
        for (var days = least; days > 0;)
        {
            end += Calendar.TicksPerDay;
            days -= Clock.IsWinter(end) ? 0 : 1;
        }
        return end;
    }

    /// <summary>Somebody can begin a walk to the other city now, and is home before the night.</summary>
    public static bool IsTimeToGo(World world) => !Clock.IsWinter(world.Now) && Clock.TimeOfDay(world.Now) <= LastStart;

    /// <summary>Who gives something for nothing brings it. In each other deal, who gets the goods fetches them.</summary>
    public static bool IsBrought(World world, Promise promise) => world.TryGet<Deal>(new(promise.Deal), out var deal) && deal.IsPresentOf(promise.Giver);

    // Many loads need more than one walk, and one person alone has a day for each.
    private static int DaysFor(DealPart part) => DealKinds.DaysToKeep + Math.Max(0, part.Loads - 1);

    // Only the people of a square walk for a deal. Without one, the days do not count.
    private static void Wait(World world, Entity entity, Promise promise)
    {
        if (promise.Missing <= 0)
        {
            DealRules.Keep(world, entity); // The last load came before the square, in an old save.
            return;
        }
        if (!Squares.Has(world, IsBrought(world, promise) ? promise.Giver : promise.Taker))
        {
            world.Set(entity, promise with { Due = promise.Due + DealSystem.Interval });
        }
    }

    private static void Land(World world, Entity entity, Promise promise)
    {
        if (promise.Land == 0)
        {
            if (!world.Has<Building>(new(promise.Part.Place)))
            {
                DealRules.Keep(world, entity);
            }
            return;
        }
        // Whoever builds again on the land that is a present takes it back.
        var land = world.Get<Grant>(new(promise.Land));
        if (Ownership.All<Building>(world, promise.Giver).Any(item => Territory.Age(world, item.Entity) > promise.Land
            && !item.Component.Kind.Open && land.Covers(item.Component.Middle)))
        {
            DealRules.Break(world, new(promise.Deal), promise.Giver);
        }
    }

    private static void Settle(World world, Promise promise, Talks talks)
    {
        foreach (var (entity, wrong) in Grievances.Of(world, promise.Taker, promise.Giver))
        {
            if (wrong.Place == promise.Part.Place)
            {
                world.Set(entity, wrong with { Talks = talks, Since = world.Now });
            }
        }
    }

    private static int GiveLand(World world, int from, int to, Position middle)
    {
        var grant = world.Create();
        var land = new Grant(from, to, middle);
        world.Set(grant, land);
        foreach (var (entity, wrong) in Grievances.Of(world, from, to))
        {
            if (wrong.Cause == GrievanceCause.Building && land.Covers(wrong.At))
            {
                world.Destroy(entity);
            }
        }
        return grant.Id;
    }
}

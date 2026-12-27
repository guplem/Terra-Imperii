using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Living;
using Terra.Sim.Sight;

namespace Terra.Sim.Deals;

/// <summary>Does what the two cities promised, and sees when somebody does not.</summary>
internal static class Promises
{
    /// <summary>A person who starts later comes home at night.</summary>
    private const int LastStart = DiplomacySystem.LastStart;

    public static void Begin(World world, Entity deal, int giver, int taker, DealPart part)
    {
        var left = part.Kind switch
        {
            DealKind.Goods => part.Loads,
            DealKind.Tribute => part.Loads * DealKinds.Payments,
            DealKind.People => 1,
            _ => 0,
        };
        // The host gives the place of a guest for ever. An owner takes the building away.
        var land = part.Kind == DealKind.Land && Ownership.Of(world, new(part.Place)) == taker
            ? GiveLand(world, giver, taker, world.Get<Building>(new(part.Place)).Middle)
            : 0;
        var promise = new Promise(deal.Id, giver, taker, part, left, world.Now, Deadline(world.Now, DaysFor(world, giver, taker, part)), land);
        world.Set(world.Create(), promise.IsLasting ? promise with { Due = world.Now + Calendar.TicksPerYear } : promise);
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
            case DealKind.Goods or DealKind.Tribute:
                Carry(world, entity, promise);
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
        if (!world.Has<Promise>(entity) || world.Now < promise.Due || isArriving)
        {
            return;
        }
        if (promise.IsLasting)
        {
            DealRules.Keep(world, entity);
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

    // Their carriers did not come for our goods, or the other city has no home for the family that would go.
    private static bool IsNobodysFault(World world, Promise promise) => promise.Part.Kind switch
    {
        DealKind.Goods or DealKind.Tribute => promise.Giver == Ownership.FirstCity,
        DealKind.People => Movers.HasNoRoom(world, promise.Giver, promise.Taker),
        _ => false,
    };

    /// <summary>The deal is over. A house that still stands there is an open matter again.</summary>
    public static void End(World world, Entity entity, Promise promise)
    {
        // The carriers and the teachers on the way see that the promise is gone, and go home.
        foreach (var (debt, agreement) in world.All<Agreement>())
        {
            if (agreement.Owed > 0 && agreement.Reason == entity.Id)
            {
                world.Destroy(debt);
            }
        }
        if (promise.Part.Kind == DealKind.Land && promise.Land == 0 && world.Has<Building>(new(promise.Part.Place)))
        {
            Settle(world, promise, Talks.Refused);
        }
        world.Destroy(entity);
    }

    /// <summary>One load of the promise is in the store of the other city.</summary>
    public static void Carried(World world, Entity entity)
    {
        if (!world.TryGet<Promise>(entity, out var promise))
        {
            return;
        }
        var left = promise.Left - 1;
        if (left <= 0)
        {
            DealRules.Keep(world, entity);
            return;
        }
        // The next payment of a tribute is on another day.
        var isPaid = promise.Part.Kind == DealKind.Tribute && left % promise.Part.Loads == 0;
        var next = isPaid ? Tomorrow(world.Now) : promise.Next;
        // While the goods come, nobody counts the days.
        var due = isPaid ? Deadline(next, DaysFor(world, promise.Giver, promise.Taker, promise.Part)) : Math.Max(promise.Due, Deadline(world.Now));
        world.Set(entity, promise with { Left = left, Next = next, Due = due });
    }

    /// <summary>The carriers came many times, and the goods were never there.</summary>
    public static void Missed(World world, Entity entity)
    {
        if (world.TryGet<Promise>(entity, out var promise))
        {
            DealRules.Break(world, new(promise.Deal), promise.Giver);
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

    // Many loads need more than one walk of the carriers.
    private static int DaysFor(World world, int giver, int taker, DealPart part)
    {
        var carriers = Market.CarriersOfPromises(Ownership.All<Needs>(world, giver == Ownership.FirstCity ? taker : giver).Count);
        return DealKinds.DaysToKeep + Math.Max(0, (part.Loads - 1) / carriers);
    }

    private static long Tomorrow(long now)
    {
        var next = ((now / Calendar.TicksPerDay) + 1) * Calendar.TicksPerDay;
        return Clock.IsWinter(next) ? next + Calendar.TicksPerDay : next;
    }

    private static void Carry(World world, Entity entity, Promise promise)
    {
        if (promise.Next > world.Now || world.All<Agreement>().Any(item => item.Component.Reason == entity.Id && item.Component.Owed > 0))
        {
            return;
        }
        // The people of a neighbor carry on both ways, as in a trade.
        var loads = promise.Part.Kind == DealKind.Tribute ? ((promise.Left - 1) % promise.Part.Loads) + 1 : promise.Left;
        var isFetched = promise.Giver == Ownership.FirstCity;
        world.Set(world.Create(), new Agreement(
            isFetched ? promise.Taker : promise.Giver, isFetched ? promise.Giver : promise.Taker,
            isFetched ? Load.None : promise.Part.Load, isFetched ? promise.Part.Load : Load.None, 1, true, world.Now, 0, 0, loads, entity.Id));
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

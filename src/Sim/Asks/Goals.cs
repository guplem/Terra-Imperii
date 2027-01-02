using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Sim.Asks;

/// <summary>
/// One number for each good of a place: how many the people there want to have. A store calls the good below it and still has room for
/// more, a workshop fetches so much of a material, and it makes a good until so many are ready. The two numbers of a shelf follow from it.
/// </summary>
public static class Goals
{
    /// <summary>The goal of the player or of the city, or 0 when nobody works for this good here.</summary>
    public static int Of(World world, Entity place, Good good, Shelf shelf)
    {
        var kind = world.Get<Building>(place).Kind;
        var city = Ownership.Of(world, place);
        if (Storage.IsMade(world, place, good))
        {
            return shelf.IsOwn ? shelf.Most
                : GoodKinds.IsArm(good) && kind.Drill is { } drill ? drill.Made[good]
                : GoodKinds.IsTool(good) ? ToolNeeds.Of(world, city, place).Where(need => need.Good == good && need.Held < need.Least).Sum(need => need.Least)
                : shelf.Most;
        }
        if (kind.Drill is not null && GoodKinds.IsArm(good))
        {
            // The arms of soldiers who came back. They have room here, and nobody wants more of them.
            return 0;
        }
        return Racks.Keeps(world, place, good) && shelf is { IsOwn: true, Least: 0 } ? shelf.Most
            : Racks.Keeps(world, place, good) && !shelf.IsOwn ? Math.Min(shelf.Most, Racks.IsMade(world, city, good) ? Racks.InAnArmory : 0)
            : Storage.IsOnTable(kind, good) ? shelf.Most
            : shelf.Least;
    }

    /// <summary>
    /// The units that count for the goal. Carriers bring the tools of a bench away, so all that are ready in the city count. The arms in
    /// the hands of soldiers count too, because they come back.
    /// </summary>
    public static int Ready(World world, Entity place, Shelf shelf)
    {
        var (good, held) = (shelf.Good, Storage.Held(world, place, shelf.Good));
        var city = Ownership.Of(world, place);
        if (Racks.Keeps(world, place, good))
        {
            // What the soldiers took from the armory. With several armories, nobody knows from which one.
            var isOnly = Ownership.All<Building>(world, city).Count(item => Racks.Keeps(world, item.Entity, good)) == 1;
            var all = Storage.Owned(world, city, good) - Storage.ArmsWanted(world, city, good) + Racks.Wanted(world, city, good);
            return isOnly ? Math.Max(held, Math.Min(all, Of(world, place, good, shelf))) : held;
        }
        return !Storage.IsMade(world, place, good) ? held
            : GoodKinds.IsTool(good) ? ToolNeeds.Free(world, city, good)
            : GoodKinds.IsArm(good) ? Math.Max(held, Storage.Owned(world, city, good) - AskRules.Racked(world, city, good) + ShelfRules.Of(world, place, good).Most)
            : held;
    }

    /// <summary>The order that gives this good another goal.</summary>
    public static FixShelf Order(World world, Entity place, Good good, int goal, bool isForAll = false)
    {
        // At the end of the bar, it means "as much as fits", also when the place gets more room later.
        var most = goal >= Storage.Capacity(world, place, good) ? ShelfRules.AsMuchAsFits : goal;
        return Storage.IsMade(world, place, good) ? new(place.Id, good, 0, most, isForAll)
            : Storage.IsStore(world, place) ? new(place.Id, good, goal, goal == 0 ? 0 : ShelfRules.AsMuchAsFits, isForAll)
            : new(place.Id, good, Storage.IsOnTable(world.Get<Building>(place).Kind, good) ? (goal + 1) / 2 : goal, most, isForAll);
    }
}

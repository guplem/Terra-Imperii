using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>Why a store with little food gets none from another store now.</summary>
public enum StoreHelp : byte
{
    /// <summary>No other store has enough food for a walk.</summary>
    Nothing,
    NoWay,
    Nobody,

    /// <summary>It is too late today for the way there and back, so people leave in the morning.</summary>
    Morning,

    /// <summary>The way is too long for a day of the winter. People go only when the store is empty.</summary>
    Spring,

    /// <summary>People can go now, and they are too few.</summary>
    Slow,
}

/// <summary>The walks from store to store over a long way: when they begin, and for how much.</summary>
public static class LongHaul
{
    private const int Morning = Calendar.TicksPerDay / 4;

    // The way of a normal adult in a tick, in millimetres.
    private const int EmptyPace = 230;
    private const int FullPace = 140;

    /// <summary>The reason for the player. It looks at the same rules as the people of the store.</summary>
    public static StoreHelp Help(World world, Entity store)
    {
        Entity[] sources = [.. Ownership.All<StoreNeed>(world, Ownership.Of(world, store)).Where(item => item.Entity != store
            && GoodKinds.Foods.Any(food => world.Get<Stock>(item.Entity).Held[food] - item.Component.Least[food] is > 0 and var spare && (spare >= StoreNeeds.Load(food) || StoreNeeds.IsHungry(world, store))))
            .Select(item => item.Entity)];
        if (sources.Length == 0)
        {
            return StoreHelp.Nothing;
        }
        if (StoreWork.StateOf(world, store) == StoreState.NoWay)
        {
            return StoreHelp.NoWay;
        }
        if (HireSystem.Workers(world, store).Count == 0)
        {
            return StoreHelp.Nobody;
        }
        var goal = Reach.Goal(world, store);
        return Array.Exists(sources, source => IsTime(world, Reach.Goal(world, source), goal, store)) ? StoreHelp.Slow
            : CanLeaveInTheMorning(world, store) || Array.Exists(sources, source => Trip(Reach.Goal(world, source), goal) <= Clock.NightStart) ? StoreHelp.Morning : StoreHelp.Spring;
    }

    /// <summary>
    /// A haul from store to store begins when both ways fit into the day. Such a long one never fits, so it begins in the morning, because
    /// the way back takes the rest of the day. In winter it does so only for an empty store: the cold hurts more than a late meal.
    /// </summary>
    internal static bool IsTime(World world, Cell from, Cell to, Entity store)
    {
        var today = Clock.TimeOfDay(world.Now);
        return today + Trip(from, to) <= Clock.NightStart || (today <= Morning && CanLeaveInTheMorning(world, store));
    }

    /// <summary>Nobody walks a long way for less than a load, except for an order of the player and for a store without food.</summary>
    internal static bool IsWorth(World world, Cell from, Cell to, Entity store, Good good, int amount) =>
        amount >= StoreNeeds.Load(good) || !StoreNeeds.IsLong(from, to) || ShelfRules.IsOwn(world, store, good) || Asks.AskRules.LeftToBring(world, store, good) > 0
        || (Needs.FoodIn(good) > 0 && StoreNeeds.IsHungry(world, store));

    private static bool CanLeaveInTheMorning(World world, Entity store) => !Clock.IsWinter(world.Now) || StoreNeeds.IsEmpty(world, store);

    // In ticks, with empty hands there and a load back.
    private static long Trip(Cell from, Cell to)
    {
        var millimetres = (long)CostMap.Straight(from, to) * Land.CellSize / CostMap.Flat;
        return (millimetres / EmptyPace) + (millimetres / FullPace);
    }
}

using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>The store with the shortest walk from this home. The family eats there, and the store cares that it has enough for them.</summary>
/// <param name="Store">The store, or 0 without a way to one.</param>
/// <param name="Metres">The walk in metres on flat grass.</param>
public sealed record NearStore(int Store, int Metres)
{
    /// <summary>
    /// A person walks so far in an eighth of a day. Nobody chooses alone to walk farther to the work each day while others live
    /// near that work. It is also a long way to the store.
    /// </summary>
    public const int LongWalk = 240;

    /// <summary>The walk of one cell costs 10 on flat grass.</summary>
    internal static int InMetres(int cost) => cost == int.MaxValue ? int.MaxValue : (int)((long)cost * Land.CellSize / 1000 / CostMap.Flat);

    /// <summary>The home needs a new look: it has none, or its store is gone.</summary>
    internal static bool IsOld(World world, Entity home, IReadOnlyList<Entity> stores) =>
        !world.TryGet<NearStore>(home, out var near) || (near.Store == 0 ? stores.Count > 0 : !stores.Contains(new(near.Store)));

    internal static void Look(World world, Ways ways, Entity home, IReadOnlyList<Entity> stores)
    {
        var closest = new Closest(world, ways, world.Get<Building>(home).Entrance);
        foreach (var store in stores)
        {
            closest.See(store, Actions.Reach.Goal(world, store));
        }
        var next = closest.Best() is { } best ? new NearStore(best.Place.Id, InMetres(best.Cost)) : new NearStore(0, int.MaxValue);
        if (!world.TryGet<NearStore>(home, out var known) || known != next)
        {
            world.Set(home, next);
        }
    }

    /// <summary>
    /// For how long the food lasts of the people who live near this store, in hundredths of a day. It counts as
    /// <see cref="Pantry.FoodDays"/> does, but a full store at the other end of the land helps nobody here.
    /// </summary>
    public static int FoodDays(World world, Entity store, int guests = 0)
    {
        var city = Ownership.Of(world, store);
        var stores = StoreWork.Ready(world, city);
        var (food, need) = (0L, (long)guests * Needs.FoodPerDay);
        foreach (var (place, stock) in Ownership.All<Stock>(world, city))
        {
            if (stock.Held.Total > 0 && !world.Has<Site>(place) && StoreOf(world, place, stores) == store.Id)
            {
                food += Needs.FoodIn(stock.Held);
            }
        }
        foreach (var (person, needs) in Ownership.All<Needs>(world, city))
        {
            if (world.TryGet<Resident>(person, out var home) && world.TryGet<NearStore>(new(home.Home), out var near) && near.Store == store.Id)
            {
                food += needs.Food;
                need += Body.IsAdult(world.Get<Citizen>(person), world.Now) ? Needs.FoodPerDay : Needs.FoodPerDay * 3 / 5;
            }
        }
        return need == 0 ? 0 : (int)Math.Min(100_000, food * 100 / need);
    }

    /// <summary>The food for a family in this home. With one store, or with no look at the home yet, it is the food of all.</summary>
    internal static int FoodDaysAt(World world, Entity home, int city, int guests = 0)
    {
        var all = Pantry.FoodDays(world, guests, city);
        return StoreWork.Ready(world, city).Count > 1 && world.TryGet<NearStore>(home, out var near) && near.Store != 0 && world.Has<Building>(new(near.Store))
            ? Math.Min(all, FoodDays(world, new(near.Store), guests)) : all;
    }

    // A home knows its store. For a mill or a bakery, the straight line is enough.
    private static int StoreOf(World world, Entity place, List<Entity> stores)
    {
        if (world.TryGet<NearStore>(place, out var near))
        {
            return near.Store;
        }
        var from = world.Get<Building>(place).Middle;
        return stores.Count == 0 ? 0 : stores.Contains(place) ? place.Id : stores.MinBy(store => (Apart(from, world.Get<Building>(store).Middle), store.Id)).Id;
    }

    private static long Apart(Position a, Position b) => (((long)a.X - b.X) * (a.X - b.X)) + (((long)a.Z - b.Z) * (a.Z - b.Z));
}

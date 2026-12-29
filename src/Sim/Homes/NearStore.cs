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
    /// For how long the food lasts of the people who live near this store, in hundredths of a day.
    /// A full store at the other end of the land helps nobody here.
    /// </summary>
    public static int FoodDays(World world, Entity store) => new FoodNear(world, Ownership.Of(world, store)).Days(store);
}

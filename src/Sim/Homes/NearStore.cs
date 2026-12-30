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
/// <param name="Others">The other stores that are no long walk away. Without a way, a store on the other bank feeds nobody here.</param>
public sealed record NearStore(int Store, int Metres, StoreIds Others)
{
    /// <summary>
    /// A person walks so far in an eighth of a day. A longer way to a store has a notice, because it costs a part of each day.
    /// </summary>
    public const int LongWalk = 240;

    /// <summary>The walk of one cell costs 10 on flat grass.</summary>
    internal static int InMetres(int cost) => cost == int.MaxValue ? int.MaxValue : (int)((long)cost * Land.CellSize / 1000 / CostMap.Flat);

    /// <summary>The home needs a new look: it has none, or its store is gone.</summary>
    internal static bool IsOld(World world, Entity home, IReadOnlyList<Entity> stores) =>
        !world.TryGet<NearStore>(home, out var near) || (near.Store == 0 ? stores.Count > 0 : !stores.Contains(new(near.Store)));

    internal static void Look(World world, Ways ways, Entity home, IReadOnlyList<Entity> stores)
    {
        var place = world.Get<Building>(home);
        var closest = new Closest(world, ways, place.Entrance);
        foreach (var store in stores)
        {
            closest.See(store, Actions.Reach.Goal(world, store));
        }
        var next = closest.Best() is { } best
            ? new NearStore(best.Place.Id, InMetres(best.Cost), new(stores.Where(store => store != best.Place && IsNear(store)).Select(store => store.Id)))
            : new NearStore(0, int.MaxValue, new([]));
        if (!world.TryGet<NearStore>(home, out var known) || known != next)
        {
            world.Set(home, next);
        }

        // The straight line is never longer than the walk, and it costs nothing.
        bool IsNear(Entity store) => HomeSystem.Metres(place, world.Get<Building>(store)) <= LongWalk
            && InMetres(ways.Distance(world, place.Entrance, Actions.Reach.Goal(world, store))) <= LongWalk;
    }

    /// <summary>
    /// For how long the food lasts of the people who live near this store, in hundredths of a day.
    /// A full store at the other end of the land helps nobody here.
    /// </summary>
    public static int FoodDays(World world, Entity store) => new FoodNear(world, Ownership.Of(world, store)).Days(store);
}

/// <summary>The numbers of some stores, with a text of its own for the state hash.</summary>
public sealed class StoreIds(IEnumerable<int> stores) : IEquatable<StoreIds>
{
    private readonly int[] _stores = [.. stores];

    public IReadOnlyList<int> Items => _stores;

    public bool Equals(StoreIds? other) => other is not null && _stores.AsSpan().SequenceEqual(other._stores);

    public override bool Equals(object? obj) => Equals(obj as StoreIds);

    public override int GetHashCode() => _stores.Length;

    public override string ToString() => string.Join(',', _stores);
}

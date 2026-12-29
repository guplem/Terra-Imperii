using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>
/// The food that a family in a home can reach, at one moment. People eat from each store that is no long walk away. So in one town
/// it is the food of all, and beside a far quarry it is what lies there. The nearest store comes from the real walk, and the others from
/// the straight line.
/// </summary>
internal sealed class FoodNear(World world, int city, int guests = 0)
{
    private readonly List<Entity> _stores = StoreWork.Ready(world, city);
    private (long Food, long Need)[]? _near;
    private int? _all;

    /// <summary>For all people, in hundredths of a day.</summary>
    public int All => _all ??= Pantry.FoodDays(world, guests, city);

    public int Of(Entity home)
    {
        if (_stores.Count < 2 || !world.TryGet<NearStore>(home, out var near) || !_stores.Contains(new(near.Store)))
        {
            return All;
        }
        var place = world.Get<Building>(home);
        var most = Days(new(near.Store));
        foreach (var store in _stores)
        {
            if (most < All && store.Id != near.Store && HomeSystem.Metres(place, world.Get<Building>(store)) <= NearStore.LongWalk)
            {
                most = Math.Max(most, Days(store));
            }
        }
        return Math.Min(All, most);
    }

    public int OfPerson(Entity person) => world.TryGet<Resident>(person, out var home) ? Of(new(home.Home)) : All;

    /// <summary>For the people whose nearest store is this one. It counts as <see cref="Pantry.FoodDays"/> does.</summary>
    public int Days(Entity store)
    {
        var place = _stores.IndexOf(store);
        if (place < 0)
        {
            return 0;
        }
        var (food, need) = (_near ??= Count())[place];
        return need == 0 ? 0 : (int)Math.Min(100_000, food * 100 / need);
    }

    // One look at all goods and people for all stores: a look for each store cost more than the rest of the births.
    private (long Food, long Need)[] Count()
    {
        var near = new (long Food, long Need)[_stores.Count];
        Array.Fill(near, (0, (long)guests * Needs.FoodPerDay));
        foreach (var (place, stock) in Ownership.All<Stock>(world, city))
        {
            if (stock.Held.Total > 0 && !world.Has<Site>(place) && Needs.FoodIn(stock.Held) is > 0 and var food && StoreOf(place) is >= 0 and var store)
            {
                near[store].Food += food;
            }
        }
        foreach (var (person, needs) in Ownership.All<Needs>(world, city))
        {
            if (world.TryGet<Resident>(person, out var home) && world.TryGet<NearStore>(new(home.Home), out var its) && _stores.IndexOf(new(its.Store)) is >= 0 and var store)
            {
                near[store].Food += needs.Food;
                near[store].Need += Body.IsAdult(world.Get<Citizen>(person), world.Now) ? Needs.FoodPerDay : Needs.FoodPerDay * 3 / 5;
            }
        }
        return near;
    }

    // A home knows its store. For a mill or a bakery, the straight line is enough.
    private int StoreOf(Entity place)
    {
        if (world.TryGet<NearStore>(place, out var near))
        {
            return _stores.IndexOf(new(near.Store));
        }
        if (_stores.IndexOf(place) is >= 0 and var own)
        {
            return own;
        }
        var from = world.Get<Building>(place).Middle;
        var (best, least) = (-1, long.MaxValue);
        for (var i = 0; i < _stores.Count; i++)
        {
            var at = world.Get<Building>(_stores[i]).Middle;
            var apart = (((long)at.X - from.X) * (at.X - from.X)) + (((long)at.Z - from.Z) * (at.Z - from.Z));
            if (apart < least)
            {
                (best, least) = (i, apart);
            }
        }
        return best;
    }
}

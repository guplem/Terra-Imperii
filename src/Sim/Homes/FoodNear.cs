using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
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
    private readonly Dictionary<int, int> _days = [];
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

    private int Days(Entity store) => _days.TryGetValue(store.Id, out var known) ? known : _days[store.Id] = NearStore.FoodDays(world, store, guests);
}

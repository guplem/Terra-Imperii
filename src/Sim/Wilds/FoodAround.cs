using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Hunting;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Wilds;

/// <summary>The food that the land around the stores of a city gives now, for the words of the player. It changes nothing.</summary>
public sealed class FoodAround(Ways ways)
{
    private readonly Foraging _foraging = new(ways);
    private readonly HuntPlan _hunting = new(ways);

    /// <summary>
    /// The ripe plants with the shortest walk to a store that has room for them, or null. The city knows them, and nobody is on
    /// the way to them.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city.</param>
    /// <param name="without">Plants that the caller knows already.</param>
    public Entity? Plants(World world, int city, IReadOnlyCollection<Entity> without)
    {
        var taken = Ownership.All<Errand>(world, city).Where(item => item.Component.Kind == ErrandKind.Gather).Select(item => item.Component.To).Concat(without.Select(plants => plants.Id)).ToHashSet();
        var (best, found) = (int.MaxValue, default(Entity?));
        foreach (var (store, door) in Stores(world, city))
        {
            if (_foraging.Food(world, city, door, good => Storage.Room(world, store, good) > 0, id => taken.Contains(id) || Sights.IsHidden(world, city, id)) is { } food
                && food.Way < best)
            {
                (best, found) = (food.Way, food.Source);
            }
        }
        return found;
    }

    /// <summary>Hunters can find animals from this camp, or from the stores when the city has no camp.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city.</param>
    /// <param name="camp">A hunters' camp, or null.</param>
    public bool HasGame(World world, int city, Entity? camp = null) => HuntPlan.Level(world, city) != SupplyLevel.Plenty
        && (camp is { } place ? _hunting.HasGame(world, place) : Stores(world, city).Any(store => _hunting.HasGame(world, city, store.Door)));

    private static IEnumerable<(Entity Entity, Cell Door)> Stores(World world, int city) => Ownership.All<Building>(world, city)
        .Where(item => Storage.IsStore(world, item.Entity)).Select(item => (item.Entity, item.Component.Entrance));
}

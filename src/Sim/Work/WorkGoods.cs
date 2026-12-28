using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Sim.Work;

/// <summary>Finds out if a workplace has something to work with. People come only then, and they bring the goods themselves.</summary>
public static class WorkGoods
{
    /// <summary>With less than this part of the shelf free, nobody new comes. Else each log or jar that leaves calls somebody.</summary>
    private const int RoomShare = 4;

    /// <summary>
    /// The place has room for what it makes, and the city has the goods for the next piece of work or somebody makes them. What
    /// lies in the place alone is not the question: else nobody would ever come and bring it.
    /// </summary>
    public static bool AreThere(World world, Entity place) => AreThere(world, place, good => IsInCity(world, Ownership.Of(world, place), good));

    internal static bool AreThere(World world, Entity place, Func<Good, bool> isInCity)
    {
        var kind = world.Get<Building>(place).Kind;
        // A flock needs its shepherd also when nobody can shear, and a place with several recipes looks at each of them.
        return !IsNearlyFull(world, place) && (kind.Recipe is not { } recipe || kind.Role == Role.Herd || kind.Recipes.Count > 1
            || GoodKinds.All.All(good => recipe.In[good] == 0 || Storage.Held(world, place, good) >= recipe.In[good] || isInCity(good)));
    }

    /// <summary>The finished goods wait on the shelf until somebody comes for them.</summary>
    public static bool IsNearlyFull(World world, Entity place) =>
        Made(world, place) is not Good.None and var made && Storage.Room(world, place, made) < Storage.Limit(world, place, made) / RoomShare;

    /// <summary>The one good of the place, or none.</summary>
    public static Good Made(World world, Entity place)
    {
        var kind = world.Get<Building>(place).Kind;
        return kind.Gathers != Good.None ? kind.Gathers : kind.Recipes.Count == 1 && kind.Role != Role.Herd ? kind.Recipe!.Out : Good.None;
    }

    /// <summary>The good lies somewhere outside the homes and the sites, or a workplace with people makes it now.</summary>
    internal static bool IsInCity(World world, int city, Good good) =>
        Ownership.All<Stock>(world, city).Any(item => item.Component.Held[good] > 0 && !world.Has<Site>(item.Entity) && !world.Has<Household>(item.Entity))
        || Ownership.All<Pile>(world, city).Any(item => item.Component.Good == good)
        || Ownership.All<Job>(world, city).Any(item => world.TryGet<Building>(new(item.Component.Workplace), out var place) && place.Kind.Makes(good) && (place.Kind.Gathers == good || Storage.CanCraft(world, new(item.Component.Workplace))));
}

using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Sim.Work;

/// <summary>Somebody came alone and found nothing to do for a long time. Until this tick, nobody else comes alone.</summary>
public sealed record Idled(long Until);

/// <summary>Finds out if a workplace has something to work with. People come only then, and they bring the goods themselves.</summary>
public static class WorkGoods
{
    /// <summary>With less than this part of the shelf free, nobody new comes. Else each log or jar that leaves calls somebody.</summary>
    private const int RoomShare = 4;

    /// <summary>
    /// The place has room for what it makes, and the city has the goods for the next piece of work or somebody makes them. What
    /// lies in the place alone is not the question: else nobody would ever come and bring it.
    /// </summary>
    public static bool AreThere(World world, Entity place) => AreThere(world, place, new(world, Ownership.Of(world, place)));

    internal static bool AreThere(World world, Entity place, FreeGoods goods)
    {
        var kind = world.Get<Building>(place).Kind;
        // A flock needs its shepherd also when nobody can shear, and a place with several recipes looks at each of them.
        return !IsNearlyFull(world, place) && (kind.Recipe is not { } recipe || kind.Role == Role.Herd || kind.Recipes.Count > 1
            || GoodKinds.All.All(good => recipe.In[good] == 0 || Storage.Held(world, place, good) >= recipe.In[good] || goods.Has(good, place)));
    }

    /// <summary>The finished goods wait on the shelf until somebody comes for them.</summary>
    public static bool IsNearlyFull(World world, Entity place) =>
        Made(world, place) is not Good.None and var made && Storage.Room(world, place, made) is var room && (room <= 0 || room < Storage.Limit(world, place, made) / RoomShare);

    /// <summary>The one good of the place, or none.</summary>
    public static Good Made(World world, Entity place)
    {
        var kind = world.Get<Building>(place).Kind;
        return kind.Gathers != Good.None ? kind.Gathers : kind.Recipes.Count == 1 && kind.Role != Role.Herd ? kind.Recipe!.Out : Good.None;
    }
}

using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>What a kind of work lacks most.</summary>
public enum PlaceLack
{
    /// <summary>A place has nobody.</summary>
    Empty,

    /// <summary>A place has people, and room for more.</summary>
    Few,

    /// <summary>People still build the place.</summary>
    Site,

    /// <summary>There is no place.</summary>
    None,

    /// <summary>All places are full.</summary>
    More,
}

/// <summary>What helps a kind of work first. The growth of the city and the notices about wood and food read the same answer.</summary>
/// <param name="Lack">What it lacks.</param>
/// <param name="Type">The place that stands there, or the one to build.</param>
/// <param name="Place">The place or its site, or 0 when the player must build one.</param>
internal sealed record WeakPlace(PlaceLack Lack, BuildingType Type, int Place)
{
    /// <summary>The advice in some words, such as "Finish the mill".</summary>
    public string Say(Texts texts) => texts[$"growth.advice.{Type}.{$"{Lack}".ToLowerInvariant()}"];

    /// <summary>
    /// The free places come before a new building, because the free people already have work there and more of them are not free.
    /// </summary>
    public static WeakPlace Of(World world, BuildingType type)
    {
        var ready = world.Ours<Building>().Where(item => item.Component.Role == BuildingKinds.RoleOf(type) && Storage.IsReady(world, item.Entity)).ToArray();
        var empty = ready.FirstOrDefault(item => ImportanceWords.LacksPeople(world, item.Entity));
        var few = ready.FirstOrDefault(item => HireSystem.Workers(world, item.Entity).Count < item.Component.Kind.Jobs && ImportanceWords.IsNeeded(world, item.Entity));

        // The words name the place that stands there. It can be a better one than the simplest.
        return empty.Component is not null ? new(PlaceLack.Empty, empty.Component.Type, empty.Entity.Id)
            : few.Component is not null ? new(PlaceLack.Few, few.Component.Type, few.Entity.Id)
            : SiteOf(world, BuildingKinds.RoleOf(type)) is { } site ? new(PlaceLack.Site, world.Get<Building>(site).Type, site.Id)
            : new(ready.Length == 0 ? PlaceLack.None : PlaceLack.More, type, 0);
    }

    /// <summary>The places of the food whose goods wait for them, the last one before the meal first: they are too slow, or nobody has them.</summary>
    public static IEnumerable<BuildingType> Slow(World world)
    {
        // Flour for a day of everybody waits.
        var (people, eaters, held) = (Culture.PeopleOf(world), world.Ours<Needs>().Count, CityGoods.Count(world));
        return people.FoodChain.Select(role => BuildMenu.First(world, role)).Reverse().Where(type => GoodKinds.All.Any(good =>
            good != Good.Water && Needs.FoodIn(good) == 0 && people.Of(type).In[good] > 0 && held[(int)good].Total >= eaters));
    }

    /// <summary>The places of the food that nobody built or where nobody works. One whose field sleeps in winter is not weak.</summary>
    public static IEnumerable<BuildingType> Idle(World world) => Culture.PeopleOf(world).FoodChain.Select(role => BuildMenu.First(world, role))
        .Where(type => !world.Ours<Building>().Any(item => item.Component.Role == BuildingKinds.RoleOf(type)
            && Storage.IsReady(world, item.Entity) && !ImportanceWords.LacksPeople(world, item.Entity)));

    /// <summary>The first site of a kind of work, or null.</summary>
    public static Entity? SiteOf(World world, Role role) => world.Ours<Building>()
        .Where(item => item.Component.Role == role && world.Has<Site>(item.Entity)).Select(item => (Entity?)item.Entity).FirstOrDefault();
}

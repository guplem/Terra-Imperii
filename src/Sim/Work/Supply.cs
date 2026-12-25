using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>What a city has of a thing, against what it needs.</summary>
public enum SupplyLevel : byte
{
    Low,
    Fine,

    /// <summary>More would only lie around.</summary>
    Plenty,
}

/// <summary>
/// What the city has enough of, and what it lacks. The work follows it: people go first to what is short, and nobody
/// cuts a tree for a log that nobody needs.
/// </summary>
public static class Supply
{
    /// <summary>The logs that stay for the next buildings.</summary>
    private const int SpareLogs = 40;

    /// <summary>The stones for the next buildings. Each home adds one more, because a larger city builds more.</summary>
    private const int SpareStones = 40;

    /// <summary>Below one part of so many of its goal, a city has too little wood in any season.</summary>
    private const int LowShare = 3;

    /// <summary>In hundredths of a day. A little more than the notice, so that the farmers come before the hunger.</summary>
    private const int LittleFood = 300;
    private const int MuchFood = 800;

    /// <summary>How the city stands with what these workplaces make. All others, such as a school or a weaver, are always fine: they get their first person early.</summary>
    public static SupplyLevel Of(World world, int city, BuildingType type) => BuildingKinds.RoleOf(type) switch
    {
        Role.Wood => OfWood(world, city),
        Role.Stone => OfStone(world, city),
        var role when role == Role.Water || MakesFood(world, city, type) => OfFood(world, city, type),
        _ => SupplyLevel.Fine,
    };

    /// <summary>It is a step between the field and the meal of these people.</summary>
    public static bool MakesFood(World world, int city, BuildingType type) => Culture.PeopleOf(world, city).MakesFood(type);

    /// <summary>The city can use more work in this workplace. A field sleeps in winter, but ripe grain still waits there.</summary>
    public static bool IsNeeded(World world, Entity workplace)
    {
        var type = world.Get<Building>(workplace).Type;
        return Of(world, Ownership.Of(world, workplace), type) != SupplyLevel.Plenty && (BuildingKinds.RoleOf(type) != Role.Farm || HasFieldWork(world, workplace))
            && Digging.HasLeft(world, world.Get<Building>(workplace));
    }

    /// <summary>In winter nothing grows, but ripe grain still waits.</summary>
    public static bool HasFieldWork(World world, Entity farm) => !Clock.IsWinter(world.Now) || (world.TryGet<Field>(farm, out var field)
        && Enumerable.Range(0, field.Cells.Count).Any(i => world.Get<Plot>(field.Plot(i)).Stage(world) == PlotStage.Ripe));

    /// <summary>
    /// The choice that counts now. Less wood begins when the homes have their logs for the winter: the player wants fewer
    /// logs and not cold homes.
    /// </summary>
    public static Effort EffortNow(World world, int city, BuildingType type) =>
        Efforts.Of(world, city, type) is var effort && effort == Effort.Less && BuildingKinds.RoleOf(type) == Role.Wood && Pantry.MissingFuel(world, city) > 0
            ? Effort.Normal
            : effort;

    /// <summary>What a city wants to have of wood or stone when each site has its goods, without a choice of the player.</summary>
    public static int Usual(World world, int city, Good good) => ForHomes(world, city, good) + (good == Good.Wood ? SpareLogs : SpareStones);

    // The wood of one winter. It is not a wish of the player, because people die without it.
    private static int ForHomes(World world, int city, Good good) =>
        Ownership.All<Household>(world, city).Count * (good == Good.Wood ? Pantry.LogsPerWinterDay : 1);

    /// <summary>The same, with the choice of the player. Less work keeps fewer goods to build with, and the same for the homes.</summary>
    public static int Goal(World world, int city, Good good) =>
        Efforts.Of(world, city, Culture.PeopleOf(world, city).First(good == Good.Wood ? Role.Wood : Role.Stone)) switch
        {
            Effort.More => Usual(world, city, good) * 2,
            Effort.Less => Usual(world, city, good) - ((good == Good.Wood ? SpareLogs : SpareStones) / 2),
            _ => Usual(world, city, good),
        };

    /// <summary>The units that stay when each site has what it needs. It is below zero when a site has to wait.</summary>
    public static int Spare(World world, int city, Good good) =>
        Pantry.Count(world, city, good) - Ownership.All<Site>(world, city).Sum(item => Storage.Room(world, item.Entity, good));

    private static SupplyLevel OfWood(World world, int city)
    {
        var (spare, goal, coming) = (Spare(world, city, Good.Wood), Goal(world, city, Good.Wood), Coming(world, city));
        var (season, missing) = (Clock.SeasonOf(world.Now), Pantry.MissingFuel(world, city));
        // The homes come before all: a full shelf or a wish for less work must not leave them cold.
        return season >= Season.Autumn && missing > coming ? SupplyLevel.Low
            : spare + coming >= goal || (spare > 0 && HasWinterLogs(world, city, spare, coming) && HasNoRoom(world, city, Good.Wood, coming)) ? SupplyLevel.Plenty
            : spare < goal / LowShare ? SupplyLevel.Low
            : SupplyLevel.Fine;
    }

    /// <summary>The homes and the sites have their logs, so no more of them must lie outside. In spring there is still much time.</summary>
    internal static bool HasWinterLogs(World world, int city) => HasWinterLogs(world, city, Spare(world, city, Good.Wood), Coming(world, city));

    private static bool HasWinterLogs(World world, int city, int spare, int coming) =>
        Clock.SeasonOf(world.Now) == Season.Spring || Pantry.MissingFuel(world, city) + Pantry.Wood(world, city) <= spare + coming;

    // The trees that somebody already goes to cut, and the ones that fall now. Without them, each of ten cutters brings
    // four logs too many.
    private static int Coming(World world, int city) => Ownership.All<Errand>(world, city)
        .Sum(item => item.Component.Kind == ErrandKind.Chop && world.TryGet<Tree>(new(item.Component.To), out var tree) ? Timber.Logs(tree) : 0)
        + world.All<Falling>().Sum(item => item.Component.City == city ? Fells.Logs(world.Get<Stump>(item.Entity)) : 0);

    private static SupplyLevel OfStone(World world, int city)
    {
        var spare = Spare(world, city, Good.Stone);
        return spare < 0 ? SupplyLevel.Low : spare >= Goal(world, city, Good.Stone) ? SupplyLevel.Plenty : SupplyLevel.Fine;
    }

    private static SupplyLevel OfFood(World world, int city, BuildingType type)
    {
        var days = Pantry.FoodDays(world, 0, city);
        return days < LittleFood ? SupplyLevel.Low : days < MuchFood || Efforts.Of(world, city, type) == Effort.More ? SupplyLevel.Fine : SupplyLevel.Plenty;
    }

    // Whatever comes now stays in the open field. A city without a store has no shelf that could be full.
    private static bool HasNoRoom(World world, int city, Good good, int coming)
    {
        var (hasStore, room) = (false, 0);
        foreach (var (store, _) in Ownership.All<Building>(world, city))
        {
            if (Storage.IsStore(world, store))
            {
                (hasStore, room) = (true, room + Storage.Room(world, store, good));
            }
        }
        return hasStore && coming + Ownership.All<Pile>(world, city).Sum(item => item.Component.Good == good ? item.Component.Amount : 0) >= room;
    }
}

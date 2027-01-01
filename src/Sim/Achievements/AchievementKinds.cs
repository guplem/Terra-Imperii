using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Work;

namespace Terra.Sim.Achievements;

/// <summary>How far the city is, such as 38 of 50.</summary>
/// <param name="Has">What is there.</param>
/// <param name="Needs">The goal.</param>
/// <param name="IsTime">It counts now. The wood for the winter counts only in autumn.</param>
public readonly record struct Progress(int Has, int Needs, bool IsTime = true)
{
    public bool IsDone => IsTime && Has >= Needs;
}

/// <summary>One row of the table of achievements.</summary>
/// <param name="achievement">The name.</param>
/// <param name="branch">The branch where it belongs.</param>
/// <param name="look">
/// It counts something in the public components. A count must be able to grow again after a bad time: an accident of the
/// first year must not close a branch for ever.
/// </param>
public sealed class AchievementKind(Achievement achievement, Branch branch, Func<World, Progress> look)
{
    public Achievement Achievement => achievement;

    public Branch Branch => branch;

    /// <summary>The roles that its goal and its text name. It does not exist for a people that lacks one of them.</summary>
    public IReadOnlyList<Role> Names { get; init; } = [];

    /// <summary>The one building that it is about, or null. It does not exist for a people that lacks it.</summary>
    public BuildingType? Building { get; init; }

    /// <summary>The food that it is about, or none. It does not exist for a people whose way from the field ends with another food.</summary>
    public Good Makes { get; init; }

    public Progress Look(World world) => look(world);

    public bool IsFor(PeopleKind people) => Names.All(role => people.All(role).Count > 0) && (Building is not { } type || people.Builds(type))
        && (Makes == Good.None || (people.Maker(Makes) is { } maker && people.FoodChain is [.., var last] && last == BuildingKinds.RoleOf(maker)));
}

/// <summary>All achievements. In each branch, the first ones need some minutes, and the last ones some hours.</summary>
public static class AchievementKinds
{
    private const int HappyMood = 30;
    private const int MasterLevel = 800;
    // In metres, as in the mood.
    private const int NearWater = 60;
    private const int FullDays = 6;
    private const int SmallestCityOfBrick = 10;

    public static IReadOnlyList<AchievementKind> All { get; } =
    [
        new(Achievement.FreshWater, Branch.Welfare, world => new(Ours<Household>(world).Count(item => item.Component.WaterMetres <= NearWater), 4)),
        new(Achievement.WinterWood, Branch.Welfare, WinterWood) { Names = [Role.Home, Role.Wood] },
        new(Achievement.SafeYear, Branch.Welfare, world => new((int)((world.Now - SafeSince(world)) / Calendar.TicksPerSeason), Calendar.SeasonsPerYear)),
        new(Achievement.RoofForAll, Branch.Welfare, world => new(Ours<Resident>(world).Count, 20)),
        new(Achievement.GoodLife, Branch.Welfare, world => new(Ours<Household>(world).Count(item => item.Component is { HasTemple: true, HasMarket: true }), 5)) { Names = [Role.Temple, Role.Market] },
        new(Achievement.FullStores, Branch.Welfare, world => new(Pantry.FoodDays(world) / 100, FullDays)),
        new(Achievement.HappyPeople, Branch.Welfare, world => new(Happy(world), 30)),
        new(Achievement.HappyCity, Branch.Welfare, world => new(Happy(world), 75)),

        new(Achievement.FirstChild, Branch.Families, world => new(CityLog.Of(world).Born, 1)),
        new(Achievement.Newcomers, Branch.Families, world => new(CityLog.Of(world).Arrived, 5)),
        new(Achievement.Village, Branch.Families, world => new(People(world), 30)),
        new(Achievement.Grandparent, Branch.Families, world => new(HasGrandparent(world) ? 1 : 0, 1)),
        new(Achievement.Town, Branch.Families, world => new(People(world), 50)),
        new(Achievement.TenChildren, Branch.Families, world => new(CityLog.Of(world).Born, 10)),
        new(Achievement.City, Branch.Families, world => new(People(world), 100)),

        new(Achievement.FirstCamp, Branch.Crafts, world => new(IsWorking(world, Role.Wood) ? 1 : 0, 1)) { Names = [Role.Wood] },
        new(Achievement.OwnBread, Branch.Crafts, world => Working(world, Culture.PeopleOf(world).FoodChain)) { Makes = Good.Bread },
        new(Achievement.FirstSchool, Branch.Crafts, world => new(IsWorking(world, Role.School) ? 1 : 0, 1)) { Names = [Role.School] },
        new(Achievement.AllCrafts, Branch.Crafts, world => Working(world, Crafts(Culture.PeopleOf(world)))),
        new(Achievement.PavedRoads, Branch.Crafts, world => new(Count(world, building => building.Role == Role.Road), 50)) { Names = [Role.Road] },
        new(Achievement.Master, Branch.Crafts, world => new(BestLevel(world) / 10, MasterLevel / 10)),
        new(Achievement.BrickHomes, Branch.Crafts, world => new(BrickHomes(world), 5)) { Building = BuildingType.BrickHouse },
        new(Achievement.CityOfBrick, Branch.Crafts, world =>
            new(BrickHomes(world), Math.Max(SmallestCityOfBrick, SimplerHomes(world) + BrickHomes(world)))) { Names = [Role.Home], Building = BuildingType.BrickHouse },
    ];

    /// <summary>The achievements of a branch that this city can get, the easy ones first.</summary>
    public static IEnumerable<AchievementKind> Of(World world, Branch branch) =>
        Of(branch).Where(kind => kind.IsFor(Culture.PeopleOf(world)));

    /// <summary>The achievements of a branch for all peoples, the easy ones first.</summary>
    public static IEnumerable<AchievementKind> Of(Branch branch) => All.Where(kind => kind.Branch == branch);

    public static AchievementKind Of(Achievement achievement) => All[(int)achievement];

    /// <summary>The place for each craft that has no worker yet, the first ones of the people first.</summary>
    public static IReadOnlyList<BuildingType> IdleCrafts(World world) =>
        [.. Crafts(Culture.PeopleOf(world)).Where(role => !IsWorking(world, role)).Select(role => PlaceFor(world, role))];

    /// <summary>The building of the city for this work, also a site. A city with none gets the simplest one of its people.</summary>
    public static BuildingType PlaceFor(World world, Role role) =>
        Ours<Building>(world).FirstOrDefault(item => item.Component.Role == role).Component?.Type ?? Culture.PeopleOf(world).First(role);

    /// <summary>The people who died because the city did not care for them.</summary>
    internal static int Losses(World world) => CityLog.Of(world) is var log ? log.DiedOfHunger + log.DiedOfThirst + log.DiedOfCold : 0;

    // The same logs as in the notice about the wood. In winter the notice needs less each hour, so it would bring this to each city
    // on the last evening. So the goal is always a whole winter, and it counts only in the season that prepares it.
    private static Progress WinterWood(World world)
    {
        var homes = Ours<Household>(world).Count;

        // With no home there is nothing to count, in no season.
        return homes == 0 ? new(0, 1, false) : new(Pantry.SafeLogs(world), Pantry.WholeWinter(homes), Clock.SeasonOf(world.Now) == Season.Autumn);
    }

    // The neighbor has the same rules, but only the city of the player gets achievements.
    private static IReadOnlyList<(Entity Entity, T Component)> Ours<T>(World world)
        where T : class => Ownership.All<T>(world, Ownership.FirstCity);

    // With no component yet, only a city with no loss knows its time.
    private static long SafeSince(World world) =>
        world.All<SafeTime>() is [var item, ..] ? item.Component.Since : Losses(world) == 0 ? 0 : world.Now;

    // A person who goes away does not belong to the city any more.
    private static int People(World world) => Ours<Citizen>(world).Count(item => !world.Has<Leaving>(item.Entity));

    private static int Happy(World world) => Ours<Mood>(world).Count(item => item.Component.Value >= HappyMood && !world.Has<Leaving>(item.Entity));

    private static int BrickHomes(World world) => Count(world, building => building.Type == BuildingType.BrickHouse);

    private static int Count(World world, Func<Building, bool> isWanted) =>
        Ours<Building>(world).Count(item => isWanted(item.Component) && Storage.IsReady(world, item.Entity));

    // Each simpler home counts until it is gone. An order to demolish it is not enough, because the player can take that back.
    private static int SimplerHomes(World world) =>
        Ours<Building>(world).Count(item => item.Component is { Role: Role.Home, Kind.Stage: var stage } && stage < BuildingKinds.Shared(BuildingType.BrickHouse).Stage && !world.Has<Site>(item.Entity));

    // A lesson, a drill, a word with a neighbor and a walk with goods are no crafts. A tool bench is empty most of the time.
    // And not each land has ore, so the work with metal does not count.
    private static Role[] Crafts(PeopleKind people) =>
        [.. people.Buildings.Where(type => people.Of(type) is { Jobs: > 0, LandNeeds: Good.None }).Select(BuildingKinds.RoleOf).Distinct().Where(role => role is not (Role.School or Role.Training or Role.Store or Role.Tools or Role.Square))];

    private static Progress Working(World world, IReadOnlyList<Role> roles) => new(roles.Count(role => IsWorking(world, role)), roles.Count);

    private static bool IsWorking(World world, Role role) => Ours<Building>(world).Any(item =>
        item.Component.Role == role && Storage.IsReady(world, item.Entity) && HireSystem.Workers(world, item.Entity).Count > 0);

    // War is no craft.
    private static int BestLevel(World world) => Ours<Skills>(world)
        .Select(item => Enum.GetValues<Skill>().Where(skill => skill != Skill.Fighting).Max(item.Component.Level)).DefaultIfEmpty().Max();

    // Both live here: a family of three generations.
    private static bool HasGrandparent(World world)
    {
        return Ours<Family>(world).Any(item => IsGrandchild(item.Component.Mother) || IsGrandchild(item.Component.Father));

        bool IsGrandchild(int parent) => Family.Of(world, new(parent)) is var its && (Lives(its.Mother) || Lives(its.Father));
        bool Lives(int id) => world.Has<Needs>(new(id)) && !world.Has<Leaving>(new(id));
    }
}

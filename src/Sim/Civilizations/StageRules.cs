using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Families;
using Terra.Sim.Goods;

namespace Terra.Sim.Civilizations;

/// <summary>Says with which stage of a city a building comes, and which stages are open. <see cref="PeopleKind.Stages"/> is the table.</summary>
public static class StageRules
{
    /// <summary>
    /// The number of the stage. The simplest building of a role comes with the first stage of this role, also when the people or
    /// the land lack a simpler one: with no clay there is no oven, so the bakery belongs to the village.
    /// </summary>
    public static int Of(World world, Design design, int city = Ownership.FirstCity)
    {
        var people = Culture.PeopleOf(world, city);
        if (design.People is { } inventors && inventors != Culture.Of(world, city))
        {
            return Math.Min(PeopleKinds.Of(inventors).StageOf(design.Type), people.Stages.Count - 1);
        }
        var role = BuildingKinds.RoleOf(design.Type);
        return people.All(role).FirstOrDefault(type => LandGives(world, type, city), design.Type) == design.Type ? people.StageOf(role) : people.StageOf(design.Type);
    }

    /// <summary>What the city reached, or null in a world with no rule of the stages, such as the small land of a test.</summary>
    public static StageReached? Reached(World world, int city = Ownership.FirstCity) =>
        Culture.Home(world, city) is { } home && world.TryGet<StageReached>(home, out var reached) ? reached : null;

    /// <summary>The number of the last open stage.</summary>
    public static int Last(World world, int city = Ownership.FirstCity) => Reached(world, city)?.Stage ?? Culture.PeopleOf(world, city).Stages.Count - 1;

    /// <summary>The city can build what belongs to this stage. A stage opens with the number of the people, and it never closes again.</summary>
    public static bool IsOpen(World world, int stage, int city = Ownership.FirstCity) => stage >= 0 && stage <= Last(world, city) && stage < Culture.PeopleOf(world, city).Stages.Count;

    /// <summary>The city can build this now, if it also knows how.</summary>
    public static bool IsOpen(World world, Design design, int city = Ownership.FirstCity)
    {
        // Thousands of questions come in one search for a place, and most cities have a short answer.
        var last = Last(world, city);
        var people = Culture.PeopleOf(world, city);
        return last >= people.Stages.Count - 1 || (design.People is null && people.StageOf(design.Type) <= last) || Of(world, design, city) <= last;
    }

    /// <summary>Everybody who lives there, with the children. The screen counts the same people.</summary>
    public static int People(World world, int city = Ownership.FirstCity)
    {
        var all = 0;
        foreach (var (person, _) in Ownership.All<Citizen>(world, city))
        {
            all += world.Has<Leaving>(person) ? 0 : 1;
        }
        return all;
    }

    /// <summary>
    /// Opens the stages up to this one with no feast. Only a prepared scene and a test do this, never the rules. It never closes one.
    /// </summary>
    public static void Open(World world, int stage, int city = Ownership.FirstCity)
    {
        if ((Reached(world, city)?.Stage ?? -1) < stage)
        {
            world.Set(Culture.Home(world, city)!.Value, new StageReached(stage, world.Now));
        }
    }

    /// <summary>
    /// What this city earned before anybody looked: the stage of its people, or the one of its best building. So a city from an old
    /// save loses nothing.
    /// </summary>
    internal static int Earned(World world, int city)
    {
        var stages = Culture.PeopleOf(world, city).Stages;
        var people = People(world, city);
        var built = Ownership.All<Building>(world, city).Select(item => Of(world, Culture.DesignOf(world, item.Component, city), city)).DefaultIfEmpty().Max();
        return Math.Max(built, stages.Index().Last(stage => stage.Item.People <= people || stage.Index == 0).Index);
    }

    /// <summary>
    /// This land can give each material of the building. On a land from an old save, nobody can dig clay, so nothing there may
    /// ask for it: the bakery is the first kitchen.
    /// </summary>
    public static bool LandGives(World world, BuildingType type, int city = Ownership.FirstCity)
    {
        var people = Culture.PeopleOf(world, city);
        var kind = people.Of(type);
        if (kind.Digs != Good.None)
        {
            return Digging.Exists(world, kind.Digs);
        }
        if (kind.LandNeeds != Good.None && !Digging.Exists(world, kind.LandNeeds))
        {
            return false;
        }
        // Bricks need clay too, so each step to the material counts.
        return !GoodKinds.All.Any(good => kind.Cost[good] > 0 && people.Makers(good).Any(maker => people.Of(maker).Digs is not Good.None and var dug && !Digging.Exists(world, dug)));
    }
}

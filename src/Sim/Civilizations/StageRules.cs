using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;

namespace Terra.Sim.Civilizations;

/// <summary>Says with which stage of a city a building comes. <see cref="PeopleKind.Stages"/> is the table.</summary>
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

    /// <summary>The city can build what belongs to this stage. Each stage is open today. A rule that closes one belongs here, and the menu already asks.</summary>
    public static bool IsOpen(World world, int stage, int city = Ownership.FirstCity) => stage >= 0 && stage < Culture.PeopleOf(world, city).Stages.Count;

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
        return !GoodKinds.All.Any(good => kind.Cost[good] > 0 && people.Buildings.Any(place => people.Of(place).Digs == good) && !Digging.Exists(world, good));
    }
}

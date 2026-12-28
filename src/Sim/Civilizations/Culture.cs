using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Civilizations;

/// <summary>Says to which civilization a city belongs.</summary>
/// <remarks>
/// A neighbor has it on its own entity. The first city has no entity, so its culture is on the land. An entity of its own
/// would give each person another number, and then the names and the choices of all people would change.
/// </remarks>
public sealed record Culture(Civilization Civilization)
{
    /// <summary>The civilization of a city. A city from an old save has no culture, and it is Roman.</summary>
    public static Civilization Of(World world, int city = Ownership.FirstCity) =>
        Home(world, city) is { } home && world.TryGet<Culture>(home, out var culture) ? culture.Civilization : Civilization.Rome;

    /// <summary>The civilization of a person or of a building, by the city that owns it.</summary>
    public static Civilization OfThing(World world, Entity thing) => Of(world, Ownership.Of(world, thing));

    /// <summary>What the people of a city build, and how.</summary>
    public static PeopleKind PeopleOf(World world, int city = Ownership.FirstCity) => PeopleKinds.Of(Of(world, city));

    /// <summary>A building as the city makes it: in its own way, or in the way of the people who invented it. It keeps this look also when the city changes.</summary>
    public static Building Plan(World world, Design design, int column, int row, int turn, int city = Ownership.FirstCity) =>
        new(design.Type, column, row, turn) { Builders = design.People ?? Of(world, city) };

    /// <summary>The simplest building of the city for this role.</summary>
    public static Building First(World world, Role role, int column, int row, int turn, int city = Ownership.FirstCity) =>
        Plan(world, PeopleOf(world, city).First(role), column, row, turn, city);

    /// <summary>What a city chooses to get such a building.</summary>
    public static Design DesignOf(World world, Building building, int city = Ownership.FirstCity) =>
        new(building.Type, building.Builders == Of(world, city) ? null : building.Builders);

    internal static void Settle(World world, Civilization civilization, int city = Ownership.FirstCity) =>
        world.Set(Home(world, city)!.Value, new Culture(civilization));

    /// <summary>The entity that keeps what is true for the whole city.</summary>
    internal static Entity? Home(World world, int city) =>
        city != Ownership.FirstCity ? new Entity(city) : world.All<Land>() is [var (land, _), ..] ? land : null;
}

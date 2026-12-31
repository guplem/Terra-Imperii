using Terra.Sim.Core;

namespace Terra.Sim.Achievements;

/// <summary>A way to win. The player wins when all achievements of one branch are done.</summary>
public enum Branch : byte
{
    Welfare,
    Families,
    Crafts,
}

/// <summary>The name goes into the saves and into the profile of the player, so it never changes.</summary>
public enum Achievement : byte
{
    // Welfare
    FreshWater,
    WinterWood,
    SafeYear,
    RoofForAll,
    GoodLife,
    FullStores,
    HappyPeople,
    HappyCity,

    // Families
    FirstChild,
    Newcomers,
    Village,
    Grandparent,
    Town,
    TenChildren,
    City,

    // Crafts
    FirstCamp,
    OwnBread,
    FirstSchool,
    AllCrafts,
    PavedRoads,
    Master,
    BrickHomes,
    CityOfBrick,
}

/// <summary>
/// The city got this achievement. It is a component of its own entity, and nothing takes it away, also when the city
/// becomes smaller.
/// </summary>
/// <param name="Achievement">What the city got.</param>
/// <param name="At">The tick. Achievements with the same tick came at one look, so the player gets one message.</param>
public sealed record Earned(Achievement Achievement, long At)
{
    public static bool Has(World world, Achievement achievement) => world.All<Earned>().Any(item => item.Component.Achievement == achievement);
}

/// <summary>
/// The player won with this branch. It is a component of its own entity. A later version can add an achievement to the
/// branch, and the city keeps its win.
/// </summary>
public sealed record Won(Branch Branch, long At);

/// <summary>The time with no death of hunger, thirst or cold. It is a component of one entity.</summary>
/// <param name="Since">The tick when the time began.</param>
/// <param name="Losses">The deaths that the city had before it.</param>
public sealed record SafeTime(long Since, int Losses);

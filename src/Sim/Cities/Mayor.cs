using Terra.Sim.Cities.Planning;
using Terra.Sim.Core;

namespace Terra.Sim.Cities;

/// <summary>
/// One version of the intelligence that leads a city: a row of numbers for <see cref="MayorSystem"/>. A row that played in
/// the league never changes. So a new number gets a value here that keeps the old rows as they were.
/// </summary>
/// <param name="name">The name in the league, such as <c>mayor-3</c>.</param>
public sealed class Mayor(string name)
{
    public string Name { get; private set; } = name;

    /// <summary>
    /// How it plans. Without it, the city builds the first thing that is missing, as the first version did. Most numbers
    /// for people below are only for that.
    /// </summary>
    public Plans? Plans { get; init; }

    /// <summary>The ticks between two decisions.</summary>
    public int Interval { get; init; } = 400;

    /// <summary>With so many beds, the city stops to grow.</summary>
    public int MostBeds { get; init; } = 66;

    /// <summary>The free beds that it wants for new families.</summary>
    public int SpareBeds { get; init; } = 5;

    // For so many people there is one more of each.
    public int PeoplePerFarm { get; init; } = 18;

    /// <summary>The last step from the grain to the meal, such as a bakery.</summary>
    public int PeoplePerKitchen { get; init; } = 45;

    public int PeoplePerStore { get; init; } = 45;

    public int PeoplePerWell { get; init; } = 30;

    /// <summary>Only while the wood is short.</summary>
    public int PeoplePerCamp { get; init; } = 20;

    // The city builds these only with more people than this.
    public int MarketAbove { get; init; } = 40;

    public int TempleAbove { get; init; } = 45;

    public int BrickHouseAbove { get; init; } = 40;

    /// <summary>The wood that stays for the next camp.</summary>
    public int WoodReserve { get; init; } = 6;

    /// <summary>With a smaller part of the usual wood, the wood is short. In percent.</summary>
    public int LittleWood { get; init; } = 75;

    /// <summary>It digs a canal to a field that is too dry.</summary>
    public bool DigsCanals { get; init; }

    /// <summary>
    /// The soil that feeds one person: the sum of the fertility of the cells, each with its usual water. A field that feeds
    /// fewer people than <see cref="PeoplePerFarm"/> counts only for those. Good soil never counts for more, because the
    /// farmers have no time for more. With 0, the mayor counts the farms and does not look at their soil.
    /// </summary>
    public int SoilPerPerson { get; init; }

    /// <summary>
    /// A new building is only a little farther from the stores on foot than it looks: this much, at most. 10 is one cell of
    /// flat grass. A camp may be so much farther than its trees, and a building near the middle so much farther than the
    /// edge of the town. When no place is so near, the mayor takes a farther one. The camp and the quarry also look for the
    /// shortest walk. With 0, the mayor counts only the straight line, and that can lead over a river.
    /// </summary>
    public int MostDetour { get; init; }

    /// <summary>It turns its houses a little off the grid, where that closes no more ground.</summary>
    public bool Leans { get; private set; }

    /// <summary>The same numbers with this name, and its houses lean.</summary>
    internal Mayor Leaning(string next)
    {
        var mayor = (Mayor)MemberwiseClone();
        (mayor.Name, mayor.Leans) = (next, true);
        return mayor;
    }
}

/// <summary>All versions of the intelligence. The old ones stay, so that a new one can play against them.</summary>
public static class Mayors
{
    private static readonly Mayor[] Straight =
    [
        new("mayor-3") { DigsCanals = true, SoilPerPerson = 130 },
        new("mayor-4") { DigsCanals = true, SoilPerPerson = 130, MostDetour = 200 },
        new("mayor-5-easy")
        {
            Interval = 1_800,
            MostBeds = 70,
            DigsCanals = true,
            SoilPerPerson = 130,
            MostDetour = 200,
            SpareBeds = 4,
            Plans = new() { Wishes = PlanTable.Simple, Forgets = 50, BetterHomesFrom = 4 },
        },
        new("mayor-5-normal")
        {
            Interval = 1_200,
            MostBeds = 70,
            DigsCanals = true,
            SoilPerPerson = 130,
            MostDetour = 200,
            SpareBeds = 5,
            Plans = new() { Wishes = PlanTable.Simple, DaysAhead = 1, Forgets = 38, RoadFrom = 500, BetterHomesFrom = 3 },
        },
        new("mayor-5-hard")
        {
            Interval = 550,
            MostBeds = 70,
            DigsCanals = true,
            SoilPerPerson = 130,
            MostDetour = 200,
            SpareBeds = 6,
            Plans = new() { Wishes = PlanTable.Usual, DaysAhead = 2, Forgets = 12, RoadFrom = 350, BetterHomesFrom = 2 },
        },
        new("mayor-5-very-hard")
        {
            Interval = 100,
            MostBeds = 70,
            DigsCanals = true,
            SoilPerPerson = 130,
            MostDetour = 200,
            SpareBeds = 15,
            Plans = new() { Wishes = PlanTable.Early, DaysAhead = 4, Sites = 3, MoreFoodBelow = 500, RoadFrom = 250, BetterHomesFrom = 1 },
        },
    ];

    private static readonly Mayor[] Leaning = [.. Straight.TakeLast(4).Select(mayor => mayor.Leaning(mayor.Name.Replace("mayor-5", "mayor-6", StringComparison.Ordinal)))];

    // They climb with the stages of the city: see Plans.Climbs.
    private static readonly Mayor[] Climbing =
    [
        new("mayor-7-easy")
        {
            Interval = 1_800,
            MostBeds = 70,
            DigsCanals = true,
            SoilPerPerson = 130,
            MostDetour = 200,
            SpareBeds = 4,
            Plans = new() { Wishes = PlanTable.SimpleClimb, Forgets = 60, BetterHomesFrom = 4, Climbs = true, MoneyDays = 6, MoreBeds = 16, MostHomes = 12 },
        },
        new("mayor-7-normal")
        {
            Interval = 1_200,
            MostBeds = 70,
            DigsCanals = true,
            SoilPerPerson = 130,
            MostDetour = 200,
            SpareBeds = 5,
            Plans = new() { Wishes = PlanTable.SimpleClimb, DaysAhead = 1, Forgets = 38, RoadFrom = 500, BetterHomesFrom = 3, Climbs = true, MoneyDays = 4, MoreBeds = 16, MostHomes = 12 },
        },
        new("mayor-7-hard")
        {
            Interval = 550,
            MostBeds = 70,
            DigsCanals = true,
            SoilPerPerson = 130,
            MostDetour = 200,
            SpareBeds = 6,
            Plans = new() { Wishes = PlanTable.UsualClimb, DaysAhead = 2, Forgets = 12, RoadFrom = 350, BetterHomesFrom = 2, Climbs = true, MoneyDays = 2, MoreBeds = 16, MostHomes = 12 },
        },
        new("mayor-7-very-hard")
        {
            Interval = 100,
            MostBeds = 70,
            DigsCanals = true,
            SoilPerPerson = 130,
            MostDetour = 200,
            SpareBeds = 15,
            Plans = new() { Wishes = PlanTable.EarlyClimb, DaysAhead = 4, Sites = 3, MoreFoodBelow = 500, RoadFrom = 250, BetterHomesFrom = 1, Climbs = true, MoneyDays = 1, MoreBeds = 16, MostHomes = 12 },
        },
    ];

    /// <summary>One version for each skill, the easiest first.</summary>
    public static IReadOnlyList<Mayor> Skills { get; } = [.. Climbing.Select(mayor => mayor.Leaning(mayor.Name))];

    /// <summary>The oldest version comes first.</summary>
    public static IReadOnlyList<Mayor> All { get; } = [.. Straight, .. Leaning, .. Skills];

    /// <summary>The version of the usual skill.</summary>
    public static Mayor Now { get; } = Skills[(int)RivalSkill.Normal];

    /// <summary>Who leads the city in the game, or null for the city of a player.</summary>
    public static Mayor? Of(World world, int city) => city == Ownership.FirstCity ? null
        : Skills[(int)(world.TryGet<Leadership>(new(city), out var leader) ? leader.Skill : RivalSkill.Normal)];
}

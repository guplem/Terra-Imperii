using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;

namespace Terra.Sim.Families;

/// <summary>What a city needs before somebody new lives there.</summary>
public enum GrowthPart : byte
{
    /// <summary>Only for a birth: a man and a woman of the right age.</summary>
    Couple,
    Beds,
    Food,
    Wood,
    Mood,
}

/// <summary>One condition with its two numbers.</summary>
/// <param name="Part">The condition.</param>
/// <param name="Now">What the city has. Food is in hundredths of a day.</param>
/// <param name="Wanted">The least that is enough.</param>
/// <param name="Person">For a birth: a mother who shows the problem, or 0. For the couple, it means that all of them have a small child.</param>
public readonly record struct GrowthNeed(GrowthPart Part, int Now, int Wanted, int Person = 0)
{
    public bool IsMet => Now >= Wanted;
}

/// <summary>
/// The conditions of a new family and of a birth. The rules and the screen both read these, so the screen never says
/// something else than what the rules do. It changes nothing.
/// </summary>
public static class Growth
{
    /// <summary>Newcomers want food for the whole city for this time, in hundredths of a day.</summary>
    internal const int ArrivalFood = 350;

    /// <summary>
    /// Newcomers want this many logs for each home, which is most of what a home burns on a winter day. With less, they fill a
    /// city whose woods are empty, and freeze there.
    /// </summary>
    private const int ArrivalLogs = 4;

    /// <summary>The smallest family is a couple.</summary>
    private const int ArrivalBeds = 2;

    /// <summary>The city needs food for this time before a child comes, in hundredths of a day.</summary>
    internal const int BirthFood = 280;

    private const int LastBirthAge = 42;
    private const int BirthPause = Calendar.TicksPerAge;

    /// <summary>The conditions of a new family, in the order beds, food, wood, mood. Food counts the new couple too.</summary>
    public static IReadOnlyList<GrowthNeed> Families(World world, int city = Ownership.FirstCity) =>
    [
        new(GrowthPart.Beds, LargestRoom(world, city), ArrivalBeds),
        new(GrowthPart.Food, FoodForFamily(world, city), ArrivalFood),
        new(GrowthPart.Wood, Pantry.Wood(world, city), (Ownership.All<Household>(world, city).Count + 1) * ArrivalLogs),
        new(GrowthPart.Mood, Mood.Average(world, city), 0),
    ];

    /// <summary>
    /// The conditions of a birth, in the order couple, bed, food, mood. All of them are true only when one couple has
    /// everything. Without a couple, nobody has a bed or a mood to look at.
    /// </summary>
    public static IReadOnlyList<GrowthNeed> Births(World world, int city = Ownership.FirstCity)
    {
        List<Entity> mothers = [];
        foreach (var (person, _) in Ownership.All<Needs>(world, city))
        {
            if (IsYoungWife(world, person))
            {
                mothers.Add(person);
            }
        }
        if (mothers.Count == 0)
        {
            return [new(GrowthPart.Couple, 0, 1), new(GrowthPart.Food, Pantry.FoodDays(world, 0, city), BirthFood)];
        }
        var ready = mothers.FindAll(mother => HasRested(world, mother));
        var isRest = ready.Count == 0;
        var withBed = (isRest ? mothers : ready).FindAll(mother => HasBedForChild(world, mother));
        var asked = withBed.Count > 0 ? withBed : isRest ? mothers : ready;
        var food = new GrowthNeed(GrowthPart.Food, asked.Max(mother => FoodFor(world, mother, city)), BirthFood);
        var happy = asked.Count(mother => AreHappy(world, mother));
        return
        [
            new(GrowthPart.Couple, isRest ? 0 : mothers.Count, 1, isRest ? mothers[0].Id : 0),
            new(GrowthPart.Beds, withBed.Count, 1, withBed.Count > 0 ? 0 : asked[0].Id),
            food,
            new(GrowthPart.Mood, happy, 1, happy > 0 ? 0 : asked[0].Id),
        ];
    }

    /// <summary>A woman who can have a child, and her husband lives.</summary>
    internal static bool IsYoungWife(World world, Entity person)
    {
        var citizen = world.Get<Citizen>(person);
        return citizen.Sex == Sex.Female
            && Family.Of(world, person).Partner is not 0 and var partner && world.Has<Citizen>(new(partner))
            && !world.Has<Leaving>(person)
            && Body.Age(citizen, world.Now) is >= LifeSystem.WeddingAge and <= LastBirthAge;
    }

    /// <summary>The last child of the woman was born a year of her life ago, or she has none.</summary>
    internal static bool HasRested(World world, Entity mother) =>
        Family.Of(world, mother).LastBirth is var last && (last == long.MinValue || world.Now - last >= BirthPause);

    /// <summary>The couple lives together, and the home has a free bed.</summary>
    internal static bool HasBedForChild(World world, Entity mother) =>
        world.TryGet<Resident>(mother, out var home)
        && world.TryGet<Resident>(new(Family.Of(world, mother).Partner), out var other) && other == home
        && world.TryGet<Household>(new(home.Home), out var household)
        && household.People < world.Get<Building>(new(home.Home)).Kind.Home!.Beds;

    internal static bool AreHappy(World world, Entity mother) =>
        Mood.Of(world, mother).Value >= 0 && Mood.Of(world, new(Family.Of(world, mother).Partner)).Value >= 0;

    /// <summary>The food near the home of this person.</summary>
    internal static int FoodFor(World world, Entity person, int city) => world.TryGet<Resident>(person, out var home)
        ? NearStore.FoodDaysAt(world, new(home.Home), city) : Pantry.FoodDays(world, 0, city);

    // Of all homes with room for a couple, the one with the most food near it.
    private static int FoodForFamily(World world, int city)
    {
        if (Work.StoreWork.Ready(world, city).Count < 2)
        {
            return Pantry.FoodDays(world, ArrivalBeds, city);
        }
        var people = Ownership.All<Resident>(world, city).GroupBy(item => item.Component.Home).ToDictionary(group => group.Key, group => group.Count());
        var free = Ownership.All<Building>(world, city).Where(item => item.Component.Kind.Home is { } kind && Storage.IsReady(world, item.Entity)
            && kind.Beds - people.GetValueOrDefault(item.Entity.Id) >= ArrivalBeds).Select(item => NearStore.FoodDaysAt(world, item.Entity, city, ArrivalBeds)).ToArray();
        return free.Length > 0 ? free.Max() : Pantry.FoodDays(world, ArrivalBeds, city);
    }

    // The most free beds in one home. HomeList also repairs the homes, and a look from the screen must change nothing.
    private static int LargestRoom(World world, int city)
    {
        var people = new Dictionary<int, int>();
        foreach (var (_, resident) in Ownership.All<Resident>(world, city))
        {
            people[resident.Home] = people.GetValueOrDefault(resident.Home) + 1;
        }
        var room = 0;
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
        {
            if (building.Kind.Home is { } kind && Storage.IsReady(world, entity))
            {
                room = Math.Max(room, kind.Beds - people.GetValueOrDefault(entity.Id));
            }
        }
        return room;
    }
}

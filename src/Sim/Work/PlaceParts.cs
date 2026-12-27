using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Knowledge;
using Terra.Sim.Money;
using Terra.Sim.Pastimes;

namespace Terra.Sim.Work;

/// <summary>The two words for everything that a person does at a building.</summary>
public enum PlacePart : byte
{
    /// <summary>The person does something for the city. A city with coins pays for it.</summary>
    Work,

    /// <summary>The person does something for itself or for the family: a visit, a lesson, a meal, a bed.</summary>
    Use,
}

/// <summary>
/// Who works at a building and who uses it. <see cref="WageSystem"/> knows what is work, so the pay and the words can never
/// say different things.
/// </summary>
public static class PlaceParts
{
    /// <summary>What this person does at a building now, or on the way to it. Null for a person who does nothing at a building.</summary>
    public static (PlacePart Part, int Place, bool IsCarrying)? At(World world, Entity person)
    {
        if (world.TryGet<Errand>(person, out var errand))
        {
            return PlaceOf(world, errand) is not (> 0 and var place) ? null
                : WageSystem.Of(world, person) is null ? (PlacePart.Use, place, false)
                : (PlacePart.Work, place, WageSystem.PartOf(errand.Kind, false) == WorkPart.Carry);
        }
        if (world.TryGet<Visit>(person, out var visit))
        {
            return BuildingOf(world, visit.At) is > 0 and var at ? (PlacePart.Use, at, false) : null;
        }
        // The player leads this body.
        return world.TryGet<Doing>(person, out var doing) && BuildingOf(world, doing.Act.Target) is > 0 and var target && WageSystem.IsWork(doing.Act.Deed) is { } isWork
            ? (isWork ? PlacePart.Work : PlacePart.Use, target, doing.Act.Deed is Deed.Take or Deed.Put)
            : null;
    }

    /// <summary>
    /// The place where the person works for some hours and has no job: a site, a building that goes away, or a bench for all.
    /// It is 0 for all others. The own job stays.
    /// </summary>
    public static int ForNow(World world, Entity person) =>
        At(world, person) is (PlacePart.Work, var place, false) && IsForAll(world, new(place)) ? place : 0;

    /// <summary>How many people can work here at one time, or 0 when nobody does or when there is no limit.</summary>
    public static int WorkPlaces(World world, Entity place) =>
        !world.TryGet<Building>(place, out var building) ? 0
        : world.Has<Demolition>(place) ? Construction.MostBuilders

        // Each tree has its own cutter, so the number of the trees is the limit.
        : world.Has<Site>(place) ? Construction.IsClear(world, place) ? Construction.MostBuilders : 0
        : IsBench(building.Kind) ? 1
        : Shops.Jobs(world, place);

    /// <summary>Somebody works here at some time, also when <see cref="WorkPlaces"/> has no limit.</summary>
    public static bool HasWork(World world, Entity place) => world.Has<Site>(place) || WorkPlaces(world, place) > 0;

    /// <summary>Who works here. A person with a job here counts also in a moment of rest.</summary>
    public static IReadOnlyList<Entity> Workers(World world, Entity place) =>
        IsForAll(world, place) ? Who(world, place, PlacePart.Work, false) : HireSystem.Workers(world, place);

    /// <summary>Who brings goods or takes them away. Any number of people can do it, so they take no place of the builders.</summary>
    public static IReadOnlyList<Entity> Carriers(World world, Entity place) => Who(world, place, PlacePart.Work, true);

    /// <summary>How many people can use this building at one time, or 0 when it has no such places. To drink has no limit.</summary>
    public static int UsePlaces(World world, Entity place) =>
        world.TryGet<Building>(place, out var building) && Storage.IsReady(world, place) ? UsePlaces(world, building.Kind, Ownership.Of(world, place)) : 0;

    /// <summary>The same for a building of this city, before a place exists.</summary>
    public static int UsePlaces(World world, BuildingKind kind, int city) =>
        kind.Role == Role.School ? Schools.Seats

        // A seller stands behind one of the tables.
        : PastimeKinds.In(Culture.Of(world, city), kind.Role) is { } pastime ? pastime.Places - Shops.Jobs(world, kind, city) : 0;

    /// <summary>Who has one of these places now, or is on the way to it. Who only fetches something takes no place, and a worker is never a visitor too.</summary>
    public static IReadOnlyList<Entity> Users(World world, Entity place) =>
        UsePlaces(world, place) == 0 ? []
        : [.. Who(world, place, PlacePart.Use, false).Where(person => (!world.TryGet<Job>(person, out var job) || job.Workplace != place.Id) && (world.TryGet<Errand>(person, out var errand) ? errand.Kind == ErrandKind.Learn : world.Has<Visit>(person) || world.Has<Controlled>(person)))];

    private static List<Entity> Who(World world, Entity place, PlacePart part, bool isCarrying)
    {
        List<Entity> people = [];
        foreach (var (person, _) in world.All<Citizen>())
        {
            if (At(world, person) == (part, place.Id, isCarrying))
            {
                people.Add(person);
            }
        }
        return people;
    }

    private static bool IsForAll(World world, Entity place) =>
        world.TryGet<Building>(place, out var building) && (world.Has<Site>(place) || world.Has<Demolition>(place) || IsBench(building.Kind));

    /// <summary>Nobody has a job at such a bench, so the next free person makes the tool.</summary>
    public static bool IsBench(BuildingKind kind) => kind.Jobs == 0 && kind.Recipes.Count > 0;

    private static int PlaceOf(World world, Errand errand) => BuildingOf(world, errand.Kind switch
    {
        // The own firewood is no part of a site.
        ErrandKind.Chop => errand.ForHome == 0 && world.TryGet<Felling>(new(errand.To), out var felling) ? felling.Site : 0,
        ErrandKind.Eat or ErrandKind.Dress => errand.From,
        ErrandKind.Fetch when errand.From != 0 => errand.From,
        _ => errand.To,
    });

    // A field belongs to its farm.
    private static int BuildingOf(World world, int thing) =>
        thing == 0 ? 0 : world.Has<Building>(new(thing)) ? thing : world.TryGet<Plot>(new(thing), out var plot) ? plot.Farm : 0;
}

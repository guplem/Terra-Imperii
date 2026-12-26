using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;

namespace Terra.Play.Hearing;

/// <summary>A place of the town that sounds for as long as something happens there.</summary>
public enum TownSound : byte
{
    /// <summary>The stone of a mill that somebody turns.</summary>
    Mill,

    /// <summary>The oven of a baker at work.</summary>
    Oven,

    /// <summary>The fire of a home.</summary>
    Hearth,

    /// <summary>A family that is awake at home.</summary>
    Murmur,

    /// <summary>A home with a very small child.</summary>
    Baby,

    /// <summary>People around the stalls.</summary>
    Market,

    /// <summary>A lesson: the teacher says a line, and the class says it again.</summary>
    School,

    /// <summary>The people of the town who are awake, for an ear that is far.</summary>
    Town,

    /// <summary>Ripe grain that the wind moves.</summary>
    Grain,
}

/// <summary>A place that sounds.</summary>
/// <param name="Sound">What it is.</param>
/// <param name="Place">The middle of it.</param>
/// <param name="Strength">From 0 to 1.</param>
public readonly record struct TownPlace(TownSound Sound, Position Place, float Strength);

/// <summary>Finds the places of a town that sound now. The screen plays the nearest one of each kind.</summary>
public static class TownEar
{
    private const int MarketReach = 14_000;
    private const int BabyAge = 2;

    // With this number of people, a market has half of its full sound.
    private const float HalfCrowd = 8;
    private const float FullFamily = 4;
    private const float HalfTown = 40;

    /// <summary>The place that sounds while somebody does this work in it, or null.</summary>
    public static TownSound? Of(Deed deed) => deed switch
    {
        Deed.Grind => TownSound.Mill,
        Deed.Bake => TownSound.Oven,
        Deed.Teach => TownSound.School,
        _ => null,
    };

    public static IReadOnlyList<TownPlace> Listen(World world)
    {
        List<TownPlace> places = [];
        AddWork(world, places);
        AddHomes(world, places);
        AddMarkets(world, places);
        foreach (var city in Ownership.Cities(world))
        {
            AddTown(world, city, places);
        }
        foreach (var (entity, plot) in world.All<Plot>())
        {
            if (plot.Stage(world) == PlotStage.Ripe)
            {
                places.Add(new(TownSound.Grain, world.Get<Position>(entity), 1));
            }
        }
        return places;
    }

    private static bool IsAwake(World world, Entity person) =>
        !world.TryGet<Doing>(person, out var doing) || doing.Act.Deed != Deed.Sleep;

    private static void AddWork(World world, List<TownPlace> places)
    {
        foreach (var (_, doing) in world.All<Doing>())
        {
            if (Of(doing.Act.Deed) is { } found && world.TryGet<Position>(new(doing.Act.Target), out var place))
            {
                places.Add(new(found, place, 1));
            }
        }
    }

    private static void AddHomes(World world, List<TownPlace> places)
    {
        foreach (var home in HomeFires.Lit(world).Concat(WorkFires.OfLogs(world)).Order())
        {
            if (world.TryGet<Position>(new(home), out var place))
            {
                places.Add(new(TownSound.Hearth, place, 1));
            }
        }
        var awake = new Dictionary<int, int>();
        var babies = new HashSet<int>();
        foreach (var (person, resident) in world.All<Resident>())
        {
            if (!Reach.Inside(world, world.Get<Position>(person), new(resident.Home)))
            {
                continue;
            }
            if (Body.Age(world.Get<Citizen>(person), world.Now) < BabyAge)
            {
                babies.Add(resident.Home);
            }
            else if (IsAwake(world, person))
            {
                awake[resident.Home] = awake.GetValueOrDefault(resident.Home) + 1;
            }
        }
        foreach (var (home, people) in awake)
        {
            // One person alone does not talk, except to a baby.
            if (people > 1 || babies.Contains(home))
            {
                places.Add(new(TownSound.Murmur, world.Get<Position>(new(home)), Math.Min(1, people / FullFamily)));
            }
        }
        places.AddRange(babies.Select(home => new TownPlace(TownSound.Baby, world.Get<Position>(new(home)), 1)));
    }

    // At the building in the middle of the people of one city. A house stands still, so the sound does too.
    private static void AddTown(World world, int city, List<TownPlace> places)
    {
        var people = Ownership.All<Citizen>(world, city).Where(item => IsAwake(world, item.Entity))
            .Select(item => world.Get<Position>(item.Entity)).ToList();
        if (people.Count == 0)
        {
            return;
        }
        var (x, z) = (people.Average(place => place.X), people.Average(place => place.Z));
        var middle = Ownership.All<Building>(world, city).Where(item => !item.Component.Kind.Open).Select(item => item.Component.Middle)
            .MinBy(place => Math.Pow(place.X - x, 2) + Math.Pow(place.Z - z, 2));
        if (middle is not null)
        {
            places.Add(new(TownSound.Town, middle, people.Count / (people.Count + HalfTown)));
        }
    }

    // Who is in another house is not a part of the crowd.
    private static void AddMarkets(World world, List<TownPlace> places)
    {
        var houses = world.All<Building>().Select(item => item.Component).Where(building => !building.Kind.Open).ToList();
        foreach (var (entity, building) in world.All<Building>())
        {
            if (building.Role != Role.Market || world.Has<Site>(entity) || world.Has<Demolition>(entity))
            {
                continue;
            }
            var people = 0;
            foreach (var (person, _) in world.All<Citizen>())
            {
                var at = world.Get<Position>(person);
                var isGuest = Reach.Near(at, building.Middle, MarketReach) && IsAwake(world, person)
                    && !houses.Any(house => house != building && house.Holds(at));
                people += isGuest ? 1 : 0;
            }
            if (people > 1)
            {
                places.Add(new(TownSound.Market, building.Middle, people / (people + HalfCrowd)));
            }
        }
    }
}

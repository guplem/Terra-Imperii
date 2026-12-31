using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cheats;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Terrain;

namespace Terra.Sim.Sight;

/// <summary>
/// Each city looks around once in a second, and each one in another tick. A person on the way to another city keeps the
/// news, and the own city hears them when the person is home again.
/// </summary>
public sealed class SightSystem : ISystem
{
    /// <summary>The ticks between two looks of one viewer.</summary>
    public const int Round = World.TicksPerSecond;

    /// <summary>So near to a building of the own city, a traveller is home.</summary>
    private const int HomeGround = 32_000;

    private readonly Eyes _eyes = new();

    public void Tick(World world)
    {
        if (Vision.Of(world).IsAbsolute)
        {
            return;
        }
        var cities = Ownership.Cities(world);
        for (var i = 0; i < cities.Count; i++)
        {
            if ((world.Now + i) % Round == 0)
            {
                Look(world, cities[i]);
            }
        }
        foreach (var (person, _) in world.All<Journey>())
        {
            if ((world.Now + person.Id) % Round == 0)
            {
                Travel(world, person);
            }
        }
        foreach (var (person, story) in world.All<SightMap>())
        {
            if (!world.Has<Citizen>(person) || (world.Now + person.Id) % Round != 0)
            {
                continue;
            }
            // Also in the middle of a journey: a person who leaves again at once would take the old story away.
            if (IsHome(world, person))
            {
                var city = Ownership.Of(world, person);
                world.Remove<SightMap>(person);
                Change(world, city, map => map.Hear(story, world.Now, city));
                StoreNews.Tell(world, person);
                Incidents.Tell(world, person);
            }
            else if (!world.Has<Journey>(person))
            {
                // Other work stopped the traveller far away. From now on the person looks for the city, as all others do,
                // but the story of the way waits.
                Change(world, person.Id, map => map.See(new bool[map.Columns * map.Rows], world.Now, []));
            }
        }
    }

    internal void LookAll(World world)
    {
        foreach (var city in Ownership.Cities(world))
        {
            Look(world, city);
        }
    }

    /// <summary>What a messenger tells about the own city: the land around its first building, with the other buildings there.</summary>
    internal SightMap Story(World world, int teller, int listener)
    {
        _eyes.Open(world);
        if (JourneySteps.Center(world, teller) is { } center)
        {
            _eyes.Add(world.Get<Position>(center), Eyes.Story);
        }
        return See(world, SightMap.Of(Placement.TheLand(world)), listener, _ => Teller.Guest);
    }

    private void Look(World world, int city)
    {
        _eyes.Open(world);
        Add(world, city);
        if (CheatRules.Of(world, city) is { SeesAll: true })
        {
            var land = world.All<Land>()[0].Component;
            _eyes.Add(new(0, 0), (land.Columns + land.Rows) / SightMap.SquareCells + 2);
        }
        bool[]? own = null;
        foreach (var friend in SharedViews.Friends(world, city))
        {
            own ??= [.. _eyes.View];
            Add(world, friend);
        }
        Change(world, city, map => See(world, map, city, square => own?[square] != false ? Teller.Eyes : Teller.Friend));
        foreach (var (person, journey) in world.All<Journey>())
        {
            var home = Ownership.Of(world, person);
            if (journey.Host == city && home != city && journey.Stage is Stage.Wait or Stage.Deliver or Stage.Collect && !Sights.Knows(world, city, home))
            {
                var story = Story(world, home, city);
                Change(world, city, map => map.Hear(story, world.Now, city));
            }
        }
    }

    // The eyes of one city.
    private void Add(World world, int city)
    {
        // Not the lists of Ownership: a large city would make a new one in each look.
        foreach (var (person, _) in world.All<Citizen>())
        {
            if (Ownership.Of(world, person) == city && !world.Has<Journey>(person))
            {
                _eyes.AddPerson(world.Get<Position>(person), world.Now);
            }
        }
        foreach (var (entity, building) in world.All<Building>())
        {
            if (Ownership.Of(world, entity) == city && !building.Kind.Open && !world.Has<Site>(entity))
            {
                _eyes.AddHouse(building.Middle, world.Now);
            }
        }
    }

    // Near a ready building of the own city. People with no building have no other home than the place where they are.
    private static bool IsHome(World world, Entity person)
    {
        var (city, at) = (Ownership.Of(world, person), world.Get<Position>(person));
        var hasHouse = false;
        foreach (var (entity, building) in world.All<Building>())
        {
            if (!building.Kind.Open && !world.Has<Site>(entity) && Ownership.Of(world, entity) == city)
            {
                if (Reach.Near(at, building.Middle, HomeGround))
                {
                    return true;
                }
                hasHouse = true;
            }
        }
        return !hasHouse;
    }

    private void Travel(World world, Entity person)
    {
        _eyes.Open(world);
        _eyes.AddPerson(world.Get<Position>(person), world.Now);
        var teller = world.Get<Journey>(person).Purpose switch
        {
            Purpose.Trade => Teller.Trader,
            Purpose.Look => Teller.Scout,
            _ => Teller.Messenger,
        };
        Change(world, person.Id, map => See(world, map, Ownership.Of(world, person), _ => teller));
        Scouts.LookUp(world, person);
    }

    // The city needs no memory of its own buildings.
    private SightMap See(World world, SightMap map, int city, Func<int, Teller> teller)
    {
        var view = _eyes.View;
        List<KnownBuilding> others = [];
        foreach (var (entity, building) in world.All<Building>())
        {
            var square = map.Square(building.Middle);
            // Between two looks, the screen shows how the world changes. So the memory of a place that goes out of sight is
            // from this moment, and not from the look before.
            if ((view[square] || map.Sees(building.Middle)) && Ownership.Of(world, entity) is var owner && owner != city)
            {
                others.Add(Sights.Look(world, entity, owner, building, teller(square)));
            }
        }
        return map.See(view, world.Now, others);
    }

    // The screen reads the map again after each change, so an equal one is not a change.
    private static void Change(World world, int viewer, Func<SightMap, SightMap> change)
    {
        var holder = Sights.Holder(world, viewer);
        var isNew = !world.TryGet<SightMap>(holder, out var before);
        var map = isNew ? SightMap.Of(Placement.TheLand(world)) : before;
        var next = change(map);
        if (isNew || !ReferenceEquals(next, map))
        {
            world.Set(holder, next);
        }
    }
}

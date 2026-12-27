using Terra.Sim;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Measure;

/// <summary>
/// How the goods and the people of the first city move. A change of the work compares these numbers before and after:
/// how long a place waits for its goods, how far a load travels, how long a site takes, and how often people change their work.
/// A workshop with several recipes, such as a tool bench, does not count: with no goods, it has no recipe of this moment.
/// </summary>
internal sealed class TownFlow
{
    /// <summary>Half a second. A walk with a load takes much longer.</summary>
    private const int Pause = 5;

    private const int PlacePause = 50;

    private readonly Dictionary<int, (BuildingType Type, long Since)> _open = [];
    private readonly Dictionary<int, Position> _loaded = [];
    private readonly Dictionary<int, int> _lastPlace = [];

    /// <summary>Each building that became ready, and the ticks since its order.</summary>
    public List<(BuildingType Type, long Ticks)> Sites { get; } = [];

    /// <summary>How often the program looked at a workshop by day, when its product still had room.</summary>
    public int Looks { get; private set; }

    /// <summary>How many of these looks found too few goods for the work.</summary>
    public int Waiting { get; private set; }

    /// <summary>And how many of those while the missing goods lay free at another place, so only somebody to bring them was missing.</summary>
    public int WaitingForCarry { get; private set; }

    /// <summary>The walks of an adult with a load in the hands or in a basket. A meal and a cart do not count.</summary>
    public int Loads { get; private set; }

    /// <summary>The sites that wait or grow now.</summary>
    public int OpenSites => _open.Count;

    public double Metres { get; private set; }

    /// <summary>How often an adult began to work for another place than before.</summary>
    public int Changes { get; private set; }

    /// <summary>One for each adult and tick.</summary>
    public long AdultTicks { get; private set; }

    public void See(World world)
    {
        if (world.Now % Pause == 0)
        {
            SeeSites(world);
            SeePeople(world);
        }
        if (world.Now % PlacePause == 0 && !Clock.IsNight(world.Now))
        {
            SeePlaces(world);
        }
    }

    private void SeeSites(World world)
    {
        foreach (var (entity, site) in Ownership.All<Site>(world, Ownership.FirstCity))
        {
            _open[entity.Id] = (world.Get<Building>(entity).Type, site.Since);
        }
        foreach (var (id, (type, since)) in _open.Where(item => !world.Has<Site>(new(item.Key))).ToArray())
        {
            _open.Remove(id);
            // Somebody can also give up a site, and then its building is gone.
            if (world.Has<Building>(new(id)) && Storage.IsReady(world, new(id)))
            {
                Sites.Add((type, world.Now - since));
            }
        }
    }

    private void SeePeople(World world)
    {
        foreach (var (person, citizen) in Ownership.All<Citizen>(world, Ownership.FirstCity))
        {
            if (!Body.IsAdult(citizen, world.Now))
            {
                continue;
            }
            SeeLoad(world, person);
            AdultTicks += Pause;
            if (world.TryGet<Errand>(person, out var errand) && PlaceOf(world, person, errand) is { } place)
            {
                Changes += _lastPlace.TryGetValue(person.Id, out var last) && last != place ? 1 : 0;
                _lastPlace[person.Id] = place;
            }
        }
    }

    private void SeeLoad(World world, Entity person)
    {
        var isFull = world.Get<Hands>(person).Amount > 0 || (world.TryGet<Basket>(person, out var basket) && basket.Held.Total > 0);
        if (!isFull || (world.TryGet<Errand>(person, out var errand) && errand.Kind >= ErrandKind.Eat))
        {
            _loaded.Remove(person.Id);
            return;
        }
        var now = world.Get<Position>(person);
        if (_loaded.TryGetValue(person.Id, out var before))
        {
            Metres += Math.Sqrt(Math.Pow(now.X - before.X, 2) + Math.Pow(now.Z - before.Z, 2)) / 1_000;
        }
        else
        {
            Loads++;
        }
        _loaded[person.Id] = now;
    }

    // The building for which somebody works: the target of the walk, or the own workplace when the target is a tree or a plot.
    // With neither, the kind of the work is the place. What the body and the own home need is no work for another place.
    private static int? PlaceOf(World world, Entity person, Errand errand) =>
        errand.Kind is >= ErrandKind.Eat or ErrandKind.Learn or ErrandKind.Mourn or ErrandKind.Fetch || errand.ForHome != 0
            || (world.TryGet<Resident>(person, out var resident) && resident.Home == errand.To) ? null
        : world.Has<Building>(new(errand.To)) ? errand.To
        : world.TryGet<Job>(person, out var job) ? job.Workplace
        : -1 - (int)errand.Kind;

    private void SeePlaces(World world)
    {
        foreach (var (place, building) in Ownership.All<Building>(world, Ownership.FirstCity))
        {
            if (!Storage.IsReady(world, place) || AskRules.Now(world, place) is not { In.Total: > 0 } recipe || !Storage.HasRoom(world, place, recipe))
            {
                continue;
            }
            Looks++;
            var held = world.Get<Stock>(place).Held;
            Good[] missing = [.. GoodKinds.All.Where(good => held[good] < recipe.In[good])];
            Waiting += missing.Length > 0 ? 1 : 0;
            WaitingForCarry += missing.Length > 0 && missing.All(good => Free(world, place, good) >= recipe.In[good] - held[good]) ? 1 : 0;
        }
    }

    // What somebody could bring: it lies on the ground, or a building gives it away.
    private static int Free(World world, Entity place, Good good) =>
        Ownership.All<Pile>(world, Ownership.FirstCity).Sum(item => item.Component.Good == good ? item.Component.Amount : 0)
        + Ownership.All<Building>(world, Ownership.FirstCity).Where(item => item.Entity != place && world.Has<Stock>(item.Entity) && Storage.Offers(world, item.Entity, good))
            .Sum(item => world.Get<Stock>(item.Entity).Held[good]);
}

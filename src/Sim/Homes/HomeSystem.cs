using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>Gives each family a home, and looks at what is near each home.</summary>
public sealed class HomeSystem(Ways ways) : ISystem
{
    private const int Interval = 100;
    private const int LookAround = 600;

    private readonly Springs _springs = new(ways);
    private readonly HomeChanges _changes = new(ways);

    public void Tick(World world)
    {
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var city in Ownership.Cities(world))
        {
            Tick(world, city);
        }
    }

    private void Tick(World world, int city)
    {
        _changes.Start(world, city);
        var homes = new HomeList(world, city);

        // Who has a home from the player comes first, so nobody else takes the beds of a house that is ready again.
        Entity[][] units = [.. FamilyUnits.All(world, city).Select(unit => unit.ToArray()).OrderBy(unit => unit.Any(world.Has<ChosenHome>) ? 0 : 1)];
        var hasMoved = false;
        foreach (var unit in units)
        {
            hasMoved |= Settle(world, homes, unit, hasMoved);
        }
        Elders.Join(world, homes, units);
        Describe(world, city, homes);
        Keepers.Choose(world, city);
    }

    /// <summary>After an order, the homes know their people at once.</summary>
    internal void Renew(World world, int city)
    {
        Describe(world, city, new HomeList(world, city));
        Keepers.Choose(world, city);
    }

    /// <summary>The straight way between two buildings, in metres.</summary>
    public static int Metres(Building a, Building b)
    {
        long dx = a.Middle.X - b.Middle.X;
        long dz = a.Middle.Z - b.Middle.Z;
        return (int)(WholeMath.Root((dx * dx) + (dz * dz)) / 1000);
    }

    // It is true when a family that had a home moved to a better one. Only one family does this at a time.
    private static bool Settle(World world, HomeList homes, Entity[] unit, bool hasMoved)
    {
        if (homes.Chosen(unit) is { } chosen && unit.Any(person => homes.HomeOf(person) != chosen.Id))
        {
            // One of a couple that marries has a home from the player, so both live there.
            homes.Move(unit, chosen);
            return false;
        }
        var home = homes.HomeOf(unit[0]);
        var isTogether = home != 0 && unit.All(person => homes.HomeOf(person) == home);
        if (isTogether)
        {
            if (hasMoved || homes.IsChosen(unit, home) || homes.Better(unit, home) is not { } better)
            {
                return false;
            }
            Comforts.PayHome(world, unit[0], homes.ComfortOf(better) - homes.ComfortOf(new(home)));
            homes.Move(unit, better);
            return true;
        }
        if (homes.Room(unit) is { } room)
        {
            homes.Move(unit, room);
            return false;
        }
        if (Elders.Part(world, unit) is { } rest && rest.Length < unit.Length)
        {
            Settle(world, homes, rest, hasMoved);
            foreach (var old in unit.Except(rest))
            {
                Settle(world, homes, [old], hasMoved);
            }
            return false;
        }
        // No home is large enough: better a bed for some than for nobody.
        foreach (var person in unit)
        {
            if (homes.HomeOf(person) == 0 && homes.Room([person]) is { } bed)
            {
                homes.Move([person], bed);
            }
        }
        return false;
    }

    private void Describe(World world, int city, HomeList homes)
    {
        var hasBread = Ownership.All<Stock>(world, city).Any(item => !world.Has<Site>(item.Entity) && GoodKinds.Foods.Any(food =>
            GoodKinds.Of(food).Home == HomeUse.EachDay && item.Component.Held[food] > 0 && Storage.Offers(world, item.Entity, food)));
        // A home that somebody takes down has no family any more, so carriers can empty its pantry.
        foreach (var (home, _) in Ownership.All<Household>(world, city))
        {
            if (!Storage.IsReady(world, home))
            {
                world.Remove<Household>(home);
                world.Remove<Table>(home);
                world.Remove<Keeper>(home);
                world.Remove<NearStore>(home);
                Suppers.Leave(world, home);
            }
        }
        var terms = new Terms(world);
        var stores = StoreWork.WithFood(world, city);
        // One look at the buildings of the city for all homes: a look for each home made megabytes of lists.
        var (temples, markets) = (Services(world, city, Role.Temple), Services(world, city, Role.Market));
        foreach (var (home, building, people) in homes.All())
        {
            // An empty home too, because a new family asks if there is food near it.
            if (world.Now % LookAround == 0 || NearStore.IsOld(world, home, stores))
            {
                NearStore.Look(world, ways, home, stores);
            }
            if (people == 0)
            {
                world.Remove<Household>(home);
                world.Remove<Table>(home);
                world.Remove<Keeper>(home);
                Suppers.Leave(world, home);
                continue;
            }
            var eatsGrain = !hasBread || terms.IsGiven(home, Good.Grain);
            var isKnown = world.TryGet<Household>(home, out var known);
            var next = isKnown && world.Now % LookAround != 0
                ? known with { People = people, EatsGrain = eatsGrain }
                : new Household(
                    people,
                    eatsGrain,
                    _springs.Metres(world, building.Entrance, city),
                    IsNear(building, temples),
                    IsNear(building, markets));
            if (next != known)
            {
                world.Set(home, next);
            }
            Crockery.Use(world, home);
        }
    }

    private static List<Building> Services(World world, int city, Role role)
    {
        List<Building> open = [];
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
        {
            if (building.Role == role && Storage.IsReady(world, entity))
            {
                open.Add(building);
            }
        }
        return open;
    }

    private static bool IsNear(Building home, List<Building> services)
    {
        foreach (var service in services)
        {
            if (Metres(home, service) <= service.Kind.Reach)
            {
                return true;
            }
        }
        return false;
    }
}

/// <summary>The homes and their people at one moment.</summary>
internal sealed class HomeList
{
    /// <summary>A longer walk to work is a reason to move, in metres.</summary>
    private const int FarWork = 100;

    private readonly World _world;
    private readonly int _city;
    private readonly List<(Entity Home, Building Building, HomeKind Kind)> _homes = [];
    private readonly Dictionary<int, int> _people = [];

    // The homes that somebody had until now, and that builders take down.
    private readonly Dictionary<int, Building> _left = [];

    // One for all families: each new one looks at all people.
    private Terms? _terms;

    public HomeList(World world, int city)
    {
        (_world, _city) = (world, city);
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
        {
            if (building.Kind.Home is { } kind && Storage.IsReady(world, entity))
            {
                _homes.Add((entity, building, kind));
                _people[entity.Id] = 0;
            }
        }
        foreach (var (person, resident) in Ownership.All<Resident>(world, city))
        {
            if (!_people.TryGetValue(resident.Home, out var people))
            {
                world.Remove<Resident>(person);
                if (world.TryGet<Building>(new(resident.Home), out var before))
                {
                    _left[person.Id] = before;
                    Belongings.Leave(world, person, resident.Home);
                }
                continue;
            }
            _people[resident.Home] = people + 1;
        }
    }

    public int FreeBeds => _homes.Sum(home => Math.Max(0, home.Kind.Beds - _people[home.Home.Id]));

    public IEnumerable<(Entity Home, Building Building, int People)> All() =>
        _homes.Select(home => (home.Home, home.Building, _people[home.Home.Id]));

    public int FreeIn(Entity home) => _homes.Find(item => item.Home == home) is { Kind: { } kind } ? kind.Beds - _people[home.Id] : 0;

    public int ComfortOf(Entity home) => _homes.First(item => item.Home == home).Kind.Comfort;

    public int HomeOf(Entity person) => _world.TryGet<Resident>(person, out var resident) ? resident.Home : 0;

    /// <summary>The best home with a bed for each of them, or null. Of two equal ones, the home that they know.</summary>
    /// <remarks>In a city with coins, more comfort has a price. So who comes with nothing begins in a simple home.</remarks>
    public Entity? Room(IReadOnlyList<Entity> unit)
    {
        var isPlain = CoinRules.Sells(_world, _city);

        // Who marries or grows up stays near the people and the work that they know, when a bed is free there.
        return (Known(unit) is { } known ? Best(unit, (home, free) => free >= unit.Count && HomeSystem.Metres(home.Building, known) <= NearStore.LongWalk, isPlain) : null)
            ?? Best(unit, (home, free) => free >= unit.Count, isPlain);
    }

    // The home of the family, or the place where it had one until builders came.
    private Building? Known(IReadOnlyList<Entity> unit)
    {
        foreach (var person in unit)
        {
            if (_world.TryGet<ChosenHome>(person, out var chosen) && Moves.ComesBack(_world, chosen.Home))
            {
                return _world.Get<Building>(new(chosen.Home));
            }
        }
        return HomeOf(unit[0]) is not 0 and var now ? _world.Get<Building>(new(now)) : _left.GetValueOrDefault(unit[0].Id);
    }

    /// <summary>The player gave this home to the family, or it only waits here until a better house stands in the place of that home.</summary>
    public bool IsChosen(IReadOnlyList<Entity> unit, int home) => unit.Any(person => _world.TryGet<ChosenHome>(person, out var chosen) && (chosen.Home == home || Moves.ComesBack(_world, chosen.Home)));

    /// <summary>The home that the player gave to one of them, with a bed for each of them, or null. Of two such homes, it is the one of the older person.</summary>
    public Entity? Chosen(IReadOnlyList<Entity> unit)
    {
        if (!unit.Any(_world.Has<ChosenHome>))
        {
            return null;
        }
        foreach (var person in unit.OrderBy(person => _world.Get<Citizens.Citizen>(person).Born).ThenBy(person => person.Id))
        {
            if (_world.TryGet<ChosenHome>(person, out var chosen) && _homes.Find(home => home.Home.Id == chosen.Home) is { Kind: { } kind }
                && kind.Beds - _people[chosen.Home] + unit.Count(one => HomeOf(one) == chosen.Home) >= unit.Count)
            {
                return new(chosen.Home);
            }
        }
        return null;
    }

    /// <summary>The most people of one new family for whom a home has beds.</summary>
    public int LargestRoom => _homes.Count == 0 ? 0 : _homes.Max(home => home.Kind.Beds - _people[home.Home.Id]);

    /// <summary>The same for the homes with enough food near them for a new couple.</summary>
    public int RoomWithFood(int city)
    {
        var food = new FoodNear(_world, city, 2);
        return _homes.Where(home => home.Kind.Beds - _people[home.Home.Id] >= 2 && food.Of(home.Home) >= Growth.ArrivalFood)
            .Select(home => home.Kind.Beds - _people[home.Home.Id]).DefaultIfEmpty().Max();
    }

    /// <summary>The first home with beds and with food near it for so many new people. Where families pay for more comfort, it is the simplest one.</summary>
    public Entity? HomeWithFood(int city, int people)
    {
        var food = new FoodNear(_world, city, people);
        var hasPrice = CoinRules.Sells(_world, city);
        return _homes.Where(home => home.Kind.Beds - _people[home.Home.Id] >= people && food.Of(home.Home) >= Growth.ArrivalFood)
            .OrderBy(home => hasPrice ? home.Kind.Comfort : 0).Select(home => (Entity?)home.Home).FirstOrDefault();
    }

    /// <summary>
    /// A home with more comfort, an empty home for a family that shares its home with another one, or a home much
    /// nearer to a far workplace. In a city with coins, more comfort costs a part of the savings.
    /// </summary>
    public Entity? Better(IReadOnlyList<Entity> unit, int now)
    {
        var comfort = _homes.First(home => home.Home.Id == now).Kind.Comfort;
        var shares = unit.Count > 1 && _people[now] > unit.Count;
        List<Building> work = [];
        foreach (var person in unit)
        {
            // Nobody moves for a site, because its work ends soon.
            if (_world.TryGet<Job>(person, out var job) && !Crews.IsSite(_world, new(job.Workplace)) && _world.TryGet<Building>(new(job.Workplace), out var workplace))
            {
                work.Add(workplace);
            }
        }
        var walk = Walk(_world.Get<Building>(new(now)), work);
        var isFar = walk > FarWork * work.Count;
        int? most = null;
        return Best(unit, (home, free) => home.Home.Id != now && free >= unit.Count
            && ((home.Kind.Comfort > comfort && Walk(home.Building, work) <= Math.Max(walk, NearStore.LongWalk * work.Count)
                    && home.Kind.Comfort <= (most ??= comfort + Comforts.HomeFor(_world, unit, _terms ??= new(_world)))) || (home.Kind.Comfort == comfort
                && ((shares && _people[home.Home.Id] == 0)
                    // Half of the way at most: else two workplaces pull the family back and forth.
                    || (isFar && Walk(home.Building, work) * 2 <= walk)))));
    }

    private static int Walk(Building home, List<Building> work)
    {
        var metres = 0;
        foreach (var place in work)
        {
            metres += HomeSystem.Metres(home, place);
        }
        return metres;
    }

    public void Move(IReadOnlyList<Entity> unit, Entity home)
    {
        foreach (var person in unit)
        {
            var before = HomeOf(person);
            if (before != 0)
            {
                _people[before]--;
                if (before != home.Id)
                {
                    Belongings.Leave(_world, person, before);
                }
            }
            _people[home.Id]++;
            _world.Set(person, new Resident(home.Id));
            if (_world.TryGet<ChosenHome>(person, out var chosen) && chosen.Home != home.Id && !Moves.ComesBack(_world, chosen.Home))
            {
                // That home has no bed for the family any more, or it is gone.
                _world.Remove<ChosenHome>(person);
            }
        }
    }

    private Entity? Best(IReadOnlyList<Entity> unit, Func<(Entity Home, Building Building, HomeKind Kind), int, bool> fits, bool isPlain = false)
    {
        Entity? best = null;
        var bestScore = int.MinValue;
        // Each family looks at each home, so it asks once where its people live.
        int[] now = [.. unit.Select(HomeOf)];
        foreach (var home in _homes)
        {
            var own = now.AsSpan().Count(home.Home.Id);
            var free = home.Kind.Beds - _people[home.Home.Id] + own;

            // The home that somebody of them has alone is paid already, so a wedding never takes it away.
            var isTheirs = own > 0 && own == _people[home.Home.Id];
            var score = (home.Kind.Comfort * (isPlain && !isTheirs ? -10 : 10)) + own;
            if (score > bestScore && fits(home, free))
            {
                (best, bestScore) = (home.Home, score);
            }
        }
        return best;
    }
}

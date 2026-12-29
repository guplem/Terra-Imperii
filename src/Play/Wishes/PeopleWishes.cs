using Terra.Play.Cities;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Moods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Play.Wishes;

/// <summary>
/// Finds what families lack, from the real reasons of their mood, and a real place for it. So a wish is always true and
/// possible. A person who is hungry, cold or ill has no such wish: the warnings speak then.
/// </summary>
public static class PeopleWishes
{
    // The reason that the building gives, and how many homes must ask for it. A temple for one family is too much.
    private static readonly (Role Role, MoodCause Gives, int Homes)[] Kinds =
    [
        (Role.Water, MoodCause.WaterNear, 2),
        (Role.Market, MoodCause.Market, 3),
        (Role.Temple, MoodCause.Temple, 3),
        (Role.Home, MoodCause.GoodHome, 1),
    ];

    private static readonly MoodCause[] Troubles = [MoodCause.Hungry, MoodCause.Thirsty, MoodCause.Cold, MoodCause.Ill];

    // In cells. The search is wide enough for a full quarter, and still a short walk.
    private const int Farthest = 26;
    private const int Nearest = 3;
    private const int MostAnchors = 3;

    // The straight way for a well, in metres. The walk decides later.
    private const int NearWell = MoodSystem.NearWater;

    // The walk goes from door to door, and the straight way from middle to middle. So the walk can be shorter.
    private const int Doors = 8;

    /// <summary>At most one wish for each kind of building. It can take longer than one picture, so give it a copy of the world.</summary>
    public static IReadOnlyList<PeopleWish> Find(World world)
    {
        var search = new Search(world);
        return [.. Kinds.Select(kind => search.Find(BuildingFor(world, kind.Role), kind.Gives, kind.Homes)).OfType<PeopleWish>()];
    }

    // The simplest one is enough. Only a home must be better than the ones without comfort.
    private static BuildingType BuildingFor(World world, Role role)
    {
        var people = Culture.PeopleOf(world);
        if (role != Role.Home)
        {
            return people.First(role);
        }
        // A city can know bricks and no beams, so the first one that it can build comes first.
        BuildingType[] comfortable = [.. people.All(role).Where(type => people.Of(type).Home is { Comfort: > 0 })];
        return comfortable.FirstOrDefault(type => KnowledgeRules.Check(world, type, Ownership.FirstCity) == Refusal.None, comfortable.FirstOrDefault(people.First(role)));
    }

    /// <summary>The people can wish for this building.</summary>
    internal static bool Knows(BuildingType build) => Kinds.Any(kind => kind.Role == BuildingKinds.RoleOf(build));

    internal static bool IsHome(BuildingType build) => BuildingKinds.RoleOf(build) == Role.Home;

    internal static bool Has(Household home, BuildingType build) => BuildingKinds.RoleOf(build) switch
    {
        Role.Water => home.WaterMetres <= MoodSystem.NearWater,
        Role.Temple => home.HasTemple,
        Role.Market => home.HasMarket,
        _ => false,
    };

    /// <summary>None of the adults in these homes is free of the worse troubles. It is false when nobody lives there.</summary>
    internal static bool AreAllInTrouble(World world, IReadOnlyList<int> homes)
    {
        var adults = world.Ours<Resident>().Where(item => homes.Contains(item.Component.Home) && IsAdult(world, item.Entity)).ToArray();
        return adults.Length > 0 && adults.All(item => Mood.Of(world, item.Entity).Reasons.Items.Any(reason => Troubles.Contains(reason.Cause)));
    }

    private static bool IsAdult(World world, Entity person) => world.TryGet<Citizen>(person, out var citizen) && Body.IsAdult(citizen, world.Now);

    /// <summary>An adult has no comfortable home.</summary>
    internal static bool HasSimpleLife(World world) => world.Ours<Citizen>().Any(item => Body.IsAdult(item.Component, world.Now)
        && !(world.TryGet<Resident>(item.Entity, out var resident) && world.Has<Building>(new(resident.Home)) && IsComfortable(world, new(resident.Home))));

    /// <summary>The families that live in a simple home now.</summary>
    internal static int CountSimple(World world) => world.Ours<Household>().Count(item => !IsComfortable(world, item.Entity));

    /// <summary>The buildings of this kind that people can use now.</summary>
    internal static IEnumerable<(Entity Entity, Building Building)> Ready(World world, BuildingType build) => world.Ours<Building>()
        .Where(item => IsLike(item.Component, build) && Storage.IsReady(world, item.Entity)).Select(item => (item.Entity, item.Component));

    /// <summary>It gives what this building gives: the same role, and for a home also some comfort.</summary>
    internal static bool IsLike(Building building, BuildingType build) =>
        building.Role == BuildingKinds.RoleOf(build) && (building.Role != Role.Home || building.Kind.Home is { Comfort: > 0 });

    /// <summary>How many of the homes a building here serves. A better home can stand anywhere.</summary>
    internal static int CountHelped(World world, Building place, IReadOnlyList<int> homes)
    {
        if (place.Role == Role.Home)
        {
            return homes.Count;
        }
        var ways = new Ways();
        return homes.Count(home => world.TryGet<Building>(new(home), out var building) && IsNear(place, building)
            && (place.Role != Role.Water || (ways.CanReach(world, building.Entrance, place.Entrance) && Walk(world, ways, building.Entrance, place.Entrance) <= NearWell)));
    }

    private static long Walk(World world, Ways ways, Cell from, Cell to) => ways.Distance(world, from, to) * (long)Land.CellSize / 10_000;

    private static bool IsComfortable(World world, Entity home) => world.Get<Building>(home).Kind.Home is { Comfort: > 0 };

    private static bool IsNear(Building place, Building home) =>
        Metres(place.Middle, home.Middle) <= (place.Role == Role.Water ? NearWell + Doors : place.Kind.Reach);

    private static int Metres(Position a, Position b) =>
        (int)(Math.Sqrt(Math.Pow(a.X - (double)b.X, 2) + Math.Pow(a.Z - (double)b.Z, 2)) / 1000);

    private sealed class Search(World world)
    {
        private readonly Ways _ways = new();
        private readonly Territory _territory = new();

        // A door at the road is good, so only the other buildings need a lane.
        private readonly Building[] _buildings = [.. world.All<Building>().Select(item => item.Component).Where(building => !building.Kind.Open)];
        private readonly HashSet<Cell> _trees = [.. world.All<Tree>().Select(item => Cell.Of(world.Get<Position>(item.Entity)))];
        private readonly ILookup<int, Entity> _people = world.Ours<Resident>().ToLookup(item => item.Component.Home, item => item.Entity);

        public PeopleWish? Find(BuildingType build, MoodCause gives, int least)
        {
            // Every place would be refused, and that takes the longest search of all.
            if ((IsHome(build) && Culture.PeopleOf(world).Of(build).Home is not { Comfort: > 0 }) || KnowledgeRules.Check(world, build, Ownership.FirstCity) is Refusal.NotKnown or Refusal.LaterStage)
            {
                return null;
            }
            (int Home, Building Building, int Asker)[] lack = [.. world.Ours<Household>()
                .Where(item => IsHome(build) ? !IsComfortable(world, item.Entity) : !Has(item.Component, build))
                .Select(item => (item.Entity.Id, world.Get<Building>(item.Entity), Asker(item.Entity.Id, gives)))
                .Where(item => item.Item3 != 0)];

            // The homes notice a new building up to a minute later. Nobody asks for a second one in that time.
            var ready = Ready(world, build).Select(item => item.Building).ToArray();
            lack = IsHome(build) ? lack : [.. lack.Where(home => !ready.Any(place => Helps(place, home.Building)))];
            if (lack.Length < least || (IsHome(build) && HasEmptyComfort()))
            {
                return null;
            }

            // Around the homes with the most neighbors who lack the same, one building helps the most people.
            var anchors = lack.OrderByDescending(home => lack.Count(other => Metres(home.Building.Middle, other.Building.Middle) <= NearWell))
                .ThenBy(home => home.Home).Take(MostAnchors);
            PeopleWish? inForest = null;
            foreach (var anchor in anchors)
            {
                foreach (var place in Places(build, Cell.Of(anchor.Building.Middle), place =>
                    (IsHome(build) || lack.Count(home => IsNear(place, home.Building)) >= least) && (inForest is null || !HasTree(place))))
                {
                    var helped = lack.Where(home => Helps(place, home.Building)).ToArray();
                    if (helped.Length >= least)
                    {
                        var speaker = helped.Any(home => home.Home == anchor.Home) ? anchor : helped[0];
                        var wish = Make(build, speaker.Asker, helped, place);
                        if (!HasTree(place))
                        {
                            return wish;
                        }

                        // People can cut the trees, but open ground is better.
                        inForest ??= wish;
                    }
                }
            }
            return inForest;
        }

        private PeopleWish Make(BuildingType build, int asker, (int Home, Building Building, int Asker)[] helped, Building place) =>
            new PeopleWish(build, asker, [.. helped.Select(home => home.Home)], place)
            {
                Old = [.. world.Ours<Building>().Where(item => IsLike(item.Component, build) && !world.Has<Site>(item.Entity)).Select(item => item.Entity.Id)],
            }.Judge(world);

        // A family moves there soon, so nobody needs to build another one.
        private bool HasEmptyComfort() => world.Ours<Building>().Any(item =>
            item.Component.Kind.Home is { Comfort: > 0 } && Storage.IsReady(world, item.Entity) && !world.Has<Household>(item.Entity));

        // An adult who lacks this reason and has no worse trouble, or 0.
        private int Asker(int home, MoodCause gives) => _people[home].Where(person =>
            IsAdult(world, person) && !world.Has<Leaving>(person)
            && Mood.Of(world, person).Reasons.Items is { Count: > 0 } reasons
            && !reasons.Any(reason => reason.Cause == gives || Troubles.Contains(reason.Cause))).Select(person => person.Id).FirstOrDefault();

        // The walk to a well counts, and for the others the straight way. These are the rules of the homes.
        private bool Helps(Building place, Building home) => place.Role switch
        {
            Role.Home => true,
            Role.Water => IsNear(place, home)
                && _ways.CanReach(world, home.Entrance, place.Entrance)

                // One map of the ways to a home serves all places. Only a good place needs its own map.
                && IsShortWalk(place.Entrance, home.Entrance) && IsShortWalk(home.Entrance, place.Entrance),
            _ => IsNear(place, home),
        };

        private bool IsShortWalk(Cell from, Cell to) => Walk(world, _ways, from, to) <= NearWell;

        // What the player already builds here comes first. Then the free places, the nearest ones first.
        private IEnumerable<Building> Places(BuildingType build, Cell around, Func<Building, bool> isWanted)
        {
            foreach (var (site, building) in world.Ours<Building>())
            {
                if (IsLike(building, build) && world.Has<Site>(site))
                {
                    yield return building;
                }
            }
            var plan = Culture.Plan(world, build, 0, 0, 0);
            for (var ring = Nearest; ring <= Farthest; ring++)
            {
                for (var i = 0; i < 8 * ring; i += 2)
                {
                    // The front looks at the homes.
                    var (side, along) = (i / (2 * ring), (i % (2 * ring)) - ring);
                    var (c, r) = side switch { 0 => (along, -ring), 1 => (ring, along), 2 => (-along, ring), _ => (-ring, -along) };
                    var place = plan with { Column = around.C + c, Row = around.R + r, Turn = side };
                    if (isWanted(place) && _buildings.All(other => HasLane(place, other)) && Placement.Check(world, place, Ownership.FirstCity) == Refusal.None
                        && IsOurs(Cell.Of(place.Middle))
                        && _ways.CanReach(world, around, place.Entrance))
                    {
                        yield return place;
                    }
                }
            }
        }

        private bool HasTree(Building place) => place.Cells().Any(_trees.Contains);

        private bool IsOurs(Cell cell) => _territory.At(world, cell) is null or Ownership.FirstCity;

        // One free cell between two buildings, so nobody loses the way.
        private static bool HasLane(Building place, Building other) => place.Bounds.HasLane(other.Bounds);
    }
}

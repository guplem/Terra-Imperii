using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Sim.Pastimes;

/// <summary>
/// The evening when a hamlet became a town, or a town a city. In the golden light, everybody puts down the tool a little earlier,
/// and somebody lights a fire in the open. Its wood lies there since the afternoon. The people stand around it, the inner ring moves around it slowly, and all cheer. It costs
/// two logs and the last minute of this one work day.
/// </summary>
public sealed class StageFeast(World world, Ways ways)
{
    /// <summary>It begins so long before the night, while the sun is still over the hills.</summary>
    private const int Early = 950;

    /// <summary>It goes on so long after the sunset, when the fire is the light.</summary>
    internal const int Late = 250;
    internal const int Evening = Early + Late;

    /// <summary>The wood of the fire: as much as one adult carries.</summary>
    public const int Logs = 2;

    /// <summary>The ticks of one round: the inner ring goes some steps, and then all cheer. One beat for all is calm to look at.</summary>
    public const int Beat = 120;

    /// <summary>So many ticks the fire goes on when the people go home.</summary>
    private const int Embers = 300;

    /// <summary>
    /// So long before the feast, somebody begins to bring the wood. The cutters pile it up beside the forest, and that is a long walk.
    /// The place must be right from then on.
    /// </summary>
    internal const int Ahead = Calendar.TicksPerDay / 2;

    /// <summary>Who has less food or water in the body turns back on the way, and the wood goes to a store.</summary>
    private const int Fed = Needs.Low + 150;

    /// <summary>The time to bring a tool or a load away first.</summary>
    internal const int EmptyingHands = 200;

    // In millimetres.
    private const int AtTheMiddle = 300;

    // The first adult who comes looks after the fire.
    private const int Lighter = 0;

    // The places of the inner ring, and how many of them it moves in one round.
    private const int Inner = 12;
    private const int Along = 2;

    // In cells. The ground around the fire is empty so far, so nobody celebrates beside a cart or a tree.
    private const int Clear = 4;

    // A stage that opens shortly before is for the next evening, so that the player can read of it.
    private const int Soonest = Calendar.TicksPerDay / 30;

    /// <summary>The ticks of one turn. Between two turns, a person can go away.</summary>
    private const int Turn = 60;

    /// <summary>Not everybody turns around at the same moment.</summary>
    private const int Goodbye = 45;

    // In cells, from the middle of the city.
    private const int Farthest = 24;

    // In thousandths, 24 points of a circle.
    private static readonly (int X, int Z)[] Circle =
    [
        (1000, 0), (966, 259), (866, 500), (707, 707), (500, 866), (259, 966), (0, 1000), (-259, 966), (-500, 866), (-707, 707), (-866, 500), (-966, 259),
        (-1000, 0), (-966, -259), (-866, -500), (-707, -707), (-500, -866), (-259, -966), (0, -1000), (259, -966), (500, -866), (707, -707), (866, -500), (966, -259),
    ];

    // Each ring has its distance in millimetres, the step on the circle, and its first point.
    private static readonly (int Far, int Step, int First)[] Rings = [(2_300, 2, 0), (3_400, 2, 1), (4_600, 1, 0), (5_700, 1, 0)];

    private static readonly Position[] Places = [.. Rings.SelectMany(ring => Enumerable.Range(0, Circle.Length / ring.Step).Select(i =>
    {
        var (x, z) = Circle[(ring.First + (i * ring.Step)) % Circle.Length];

        // People do not stand as columns do.
        var far = ring.Far + (((i * 137 % 5) - 2) * 60);
        return new Position(x * far / 1_000, z * far / 1_000);
    }))];

    private static readonly (int C, int R)[] Ground = [.. Enumerable.Range(-Clear, (2 * Clear) + 1)
        .SelectMany(r => Enumerable.Range(-Clear, (2 * Clear) + 1).Select(c => (C: c, R: r))).Where(way => (way.C * way.C) + (way.R * way.R) <= Clear * Clear)];

    /// <summary>The first evening that is not in winter: then nobody goes out.</summary>
    public static long Date(long now) => Clock.NextEvening(now + Soonest + Early) - Early;

    public static bool IsNow(World world, int city) =>
        StageRules.Reached(world, city) is { FeastAt: >= 0 and var at } && world.Now >= at && world.Now < at + Evening;

    /// <summary>The fire burns now, and a while after the feast.</summary>
    public static bool Burns(World world, int city) => StageRules.Reached(world, city) is { LitAt: >= 0 };

    /// <summary>The places of all fires that burn now.</summary>
    public static IEnumerable<Position> Fires(World world) =>
        world.All<StageReached>().Where(item => item.Component.LitAt >= 0).Select(item => item.Component.Feast).OfType<Position>();

    /// <summary>The ground of each feast that is now, and of each fire. Nobody builds there.</summary>
    internal static IEnumerable<Cell> Grounds(World world) => world.All<StageReached>()
        .Where(item => item.Component is { FeastAt: >= 0 } reached && (reached.LitAt >= 0 || (world.Now >= reached.FeastAt && world.Now < reached.FeastAt + Evening)))
        .Select(item => item.Component.Feast).OfType<Position>().Select(Cell.Of);

    /// <summary>These logs wait for the fire of this evening, so no carrier takes them. They burn in the middle of a tick, and then nobody may look for them.</summary>
    internal static bool IsKept(World world, Entity pile) => world.TryGet<Pile>(pile, out var logs) && logs.Good == Good.Wood
        && StageRules.Reached(world, Ownership.Of(world, pile)) is { Feast: { } middle } reached && world.Now < reached.FeastAt + Evening
        && Reach.Near(world.Get<Position>(pile), middle, AtTheMiddle);

    /// <summary>The place where this person goes to take the wood, or 0. Nobody else gets these two logs.</summary>
    internal static int Source(World world, Entity person, Visit visit) =>
        visit.Deed == Deed.Celebrate && visit.Number == Lighter && world.TryGet<Doing>(person, out var doing) && world.Get<Hands>(person).Load == Good.None ? doing.Act.Target : 0;

    /// <summary>This person fetches or carries the wood for the fire.</summary>
    public static bool BringsWood(World world, Entity person) => world.TryGet<Visit>(person, out var visit) && visit.Deed == Deed.Celebrate && visit.Number == Lighter
        && (world.Get<Hands>(person).Holds(Good.Wood) > 0 || !IsNow(world, Ownership.Of(world, person)));

    /// <summary>All wood is burnt, so the place is free again.</summary>
    internal static bool IsBurnt(World world, StageReached reached) => reached.LitAt >= 0 && world.Now >= reached.FeastAt + Evening + Embers;

    /// <summary>How much of the wood is burnt, from 0 to 1000.</summary>
    public static int Burnt(World world, int city) => StageRules.Reached(world, city) is { LitAt: >= 0 and var lit, FeastAt: var at }
        ? (int)Math.Clamp((world.Now - lit) * 1_000 / (at + Evening + Embers - lit), 0, 1_000) : 0;

    /// <summary>Most of those who come are there. The ill and the far ones do not come, so they do not count.</summary>
    public static bool IsFull(World world, int city)
    {
        if (!IsNow(world, city) || world.Now < StageRules.Reached(world, city)!.FeastAt + Soonest)
        {
            return false;
        }
        var those = Ownership.All<Visit>(world, city).Where(item => item.Component.Deed == Deed.Celebrate).ToArray();
        return those.Count(item => world.TryGet<Doing>(item.Entity, out var doing) && doing.Act.Deed == Deed.Celebrate) * 2 > those.Length;
    }

    /// <summary>The place of the person with this number now. The inner ring moves around the fire.</summary>
    public static Position Stand(Position middle, int number, int round = 0)
    {
        var place = Places[number < Inner ? (number + (round * Along)) % Inner : number];
        return new(middle.X + place.X, middle.Z + place.Z);
    }

    /// <summary>The nearest place to the middle of the city with empty ground around it, or the one with the most empty ground.</summary>
    public Position? FindPlace(int city)
    {
        var closed = Things();
        var start = Cell.Of(Ownership.Middle(world, city));
        var (best, most) = ((Position?)null, 0);
        for (var ring = 0; ring <= Farthest && most < Ground.Length; ring++)
        {
            for (var r = -ring; r <= ring && most < Ground.Length; r++)
            {
                for (var c = -ring; c <= ring && most < Ground.Length; c += Math.Abs(r) == ring ? 1 : 2 * ring)
                {
                    var middle = new Cell(start.C + c, start.R + r);
                    var open = !IsOpen(closed, middle.Center) ? 0 : Open(closed, middle);
                    (best, most) = open > most ? (middle.Center, open) : (best, most);
                }
            }
        }
        return best;
    }

    /// <summary>
    /// The place of the feast from now on. It stays, unless walls or a field are there now and another place has more room. A cart or
    /// a heap that is there for a moment moves nobody.
    /// </summary>
    internal Position? KeepPlace(int city, Position? old) =>
        old is not null && Open([], Cell.Of(old)) is var open && (open == Ground.Length || (IsOpen([], old) && open >= (FindPlace(city) is { } other ? Open([], Cell.Of(other)) : 0)))
            ? old : FindPlace(city);

    private int Open(Dictionary<Cell, bool> closed, Cell middle) =>
        Ground.Count(way => new Cell(middle.C + way.C, middle.R + way.R) is var cell && !closed.ContainsKey(cell) && ways.Cost(world, cell) == CostMap.Flat);

    /// <summary>The city of this person celebrates now, or it needs somebody who brings the wood.</summary>
    public bool Calls(Entity person) =>
        Ownership.Of(world, person) is var city && StageRules.Reached(world, city) is { Feast: { } middle } reached && (IsNow(world, city) || LacksWood(person, middle, reached));

    // Before the feast, and nobody else is on the way with the wood.
    private bool LacksWood(Entity person, Position middle, StageReached reached) => world.Now < reached.FeastAt && world.Now >= reached.FeastAt - Ahead
        && !world.All<Visit>().Any(item => item.Component.Deed == Deed.Celebrate && item.Component.Spot == middle && item.Entity != person) && Heap(person, middle) is null;

    // Only logs that wait for this fire. All others belong to everybody, or to a neighbor.
    private Entity? Heap(Entity person, Position middle)
    {
        foreach (var (pile, _) in Ownership.All<Pile>(world, Ownership.Of(world, person)))
        {
            if (IsKept(world, pile) && Reach.Near(world.Get<Position>(pile), middle, AtTheMiddle))
            {
                return pile;
            }
        }
        return null;
    }

    /// <summary>The visit of this person at the feast of this evening, or null.</summary>
    /// <param name="person">Somebody of the city.</param>
    /// <param name="citizen">The same person.</param>
    /// <param name="before">The ticks that the person needs before the walk.</param>
    public Visit? Join(Entity person, Citizen citizen, int before = 0)
    {
        var city = Ownership.Of(world, person);
        if (StageRules.Reached(world, city) is not { Feast: { } middle } reached || Body.Age(citizen, world.Now) < NeedSystem.InfantAge)
        {
            return null;
        }
        if (!IsNow(world, city))
        {
            // Who has empty hands and time brings the wood. Nobody puts a tool away for it.
            return LacksWood(person, middle, reached) && Body.IsAdult(citizen, world.Now) && world.Get<Hands>(person) == Hands.Empty
                && world.TryGet<Needs>(person, out var body) && body.Food >= Fed && body.Water >= Fed
                && Wood(person, Cell.Of(world.Get<Position>(person)), Cell.Of(middle), reached.FeastAt + Early) is not null
                ? new(Deed.Celebrate, 0, Lighter, Evening / Turn, middle) : null;
        }
        Span<bool> taken = stackalloc bool[Places.Length];
        foreach (var (other, visit) in world.All<Visit>())
        {
            if (visit.Deed == Deed.Celebrate && visit.Spot == middle && other != person)
            {
                taken[visit.Number] = true;
            }
        }
        var here = Cell.Of(world.Get<Position>(person));
        var closed = Things();
        for (var number = 0; number < Places.Length; number++)
        {
            // A child does not carry the wood.
            if (taken[number] || !IsOpen(closed, Stand(middle, number)) || (number == Lighter && !Body.IsAdult(citizen, world.Now)))
            {
                continue;
            }
            var walk = WayTime.Ticks(world, ways, person, here, Cell.Of(Stand(middle, number)));
            var left = reached.FeastAt + Evening + (person.Id % 5 * Goodbye) - world.Now - walk - before;
            return left >= Turn ? new(Deed.Celebrate, 0, number, (int)(left.Value / Turn), middle) : null;
        }
        return null;
    }

    /// <summary>The next step of a person who goes there or is there, or null when it is over.</summary>
    public Act? Step(Entity person, Visit visit)
    {
        var city = Ownership.Of(world, person);
        var (at, middle, reached) = (world.Get<Position>(person), visit.Spot!, StageRules.Reached(world, city)!);
        if (visit.Number == Lighter && reached.LitAt < 0 && middle == reached.Feast && Light(person, at, middle, reached) is { } first)
        {
            return first;
        }
        if (world.Now < reached.FeastAt || middle != reached.Feast)
        {
            // The wood is there, or the feast is at another place now. Until the evening, the person goes on with the work.
            return null;
        }
        var time = world.Now - reached.FeastAt;
        var place = Stand(middle, visit.Number, (int)(time / Beat));
        return !IsOpen([], place) ? null
            : Reach.Near(at, place, 100) ? Act.Meet(Deed.Celebrate, middle, (int)Math.Min(Turn, Beat - (time % Beat)))
            : ways.CanReach(world, Cell.Of(at), Cell.Of(place)) ? Act.WalkTo(place) : null;
    }

    // Two logs of the city to the middle. Then the wood burns, and it is no heap that somebody carries away.
    private Act? Light(Entity person, Position at, Position middle, StageReached reached)
    {
        if (world.Now >= reached.FeastAt + Evening)
        {
            // Then the logs are for everybody again. See `IsKept`.
            return null;
        }
        if (Heap(person, middle) is { } heap)
        {
            // Nobody stands in the flames, and nobody lights them before the evening.
            if (Reach.Near(at, middle, 1_800) || world.Now < reached.FeastAt)
            {
                return null;
            }
            GoodsLog.Use(world, Ownership.Of(world, person), Good.Wood, world.Get<Pile>(heap).Amount);
            world.Destroy(heap);
            world.Set(Culture.Home(world, Ownership.Of(world, person))!.Value, reached with { LitAt = world.Now });
            return null;
        }
        if (world.Get<Hands>(person).Holds(Good.Wood) is var held and > 0)
        {
            return Reach.Near(at, middle, 100) ? Act.Drop(Good.Wood, held) : ways.CanReach(world, Cell.Of(at), Cell.Of(middle)) ? Act.WalkTo(middle) : null;
        }
        return Wood(person, Cell.Of(at), Cell.Of(middle), reached.FeastAt + Early) is { } from ? ErrandSteps.GoTo(world, ways, person, from) ?? Act.Take(from, Good.Wood, Logs) : null;
    }

    // The nearest free logs of the city: first in a store, then at a camp or on the ground. A young village has no store yet. What
    // lies in a home is private, and a workshop keeps its logs for the work. A fire that burns only when all go home is not worth the way.
    private Entity? Wood(Entity person, Cell here, Cell middle, long latest)
    {
        if (Carriers.Room(world, person, Good.Wood) < Logs)
        {
            // This person is too weak for the whole load.
            return null;
        }
        var (city, ledger) = (Ownership.Of(world, person), new Ledger(world));
        var (pace, loaded) = (Pace(person, Hands.Empty), Pace(person, Hands.Empty with { Load = Good.Wood, Amount = Logs }));
        var places = Ownership.All<Building>(world, city).Where(item => item.Component.Kind.Home == null && Storage.Offers(world, item.Entity, Good.Wood)).Select(item => item.Entity)
            .Concat(Ownership.All<Pile>(world, city).Where(item => item.Component.Good == Good.Wood).Select(item => item.Entity))
            .Where(place => ledger.Available(place, Good.Wood) >= Logs)
            .OrderBy(place => !Storage.IsStore(world, place)).ThenBy(place => ways.Distance(world, here, Reach.Goal(world, place))).ThenBy(place => place.Id);
        foreach (var place in places)
        {
            var at = Reach.Goal(world, place);
            var (there, back) = (ways.Distance(world, here, at), ways.Distance(world, at, middle));
            if (there != int.MaxValue && back != int.MaxValue && world.Now + Ticks(there, pace) + Ticks(back, loaded) < latest)
            {
                return place;
            }
        }
        return null;
    }

    private int Pace(Entity person, Hands hands) => Body.Pace(world.Get<Citizen>(person), hands, world.Now);

    private static long Ticks(int cost, int pace) => (long)cost * Land.CellSize / CostMap.Flat / pace;

    // Goods on the ground and trees are no wall, but nobody stands in them.
    private Dictionary<Cell, bool> Things()
    {
        Dictionary<Cell, bool> things = [];
        foreach (var thing in world.All<Pile>().Select(item => item.Entity).Where(pile => !IsKept(world, pile)).Concat(world.All<Tree>().Select(item => item.Entity)).Concat(world.All<Carrier>().Select(item => item.Entity)))
        {
            things[Cell.Of(world.Get<Position>(thing))] = true;
        }
        return things;
    }

    private bool IsOpen(Dictionary<Cell, bool> closed, Position at) => Cell.Of(at) is var cell && !closed.ContainsKey(cell) && ways.Cost(world, cell) is CostMap.Flat or CostMap.Road;
}

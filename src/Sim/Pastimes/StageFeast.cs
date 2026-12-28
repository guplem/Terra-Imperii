using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Sim.Pastimes;

/// <summary>
/// The evening when a hamlet became a town, or a town a city. In the golden light, everybody puts down the tool a little earlier,
/// and somebody lights a fire in the open. The people stand around it, the inner ring moves around it slowly, and all cheer. It costs
/// two logs and the last minute of this one work day.
/// </summary>
public sealed class StageFeast(World world, Ways ways)
{
    /// <summary>It begins so long before the night, while the sun is still over the hills.</summary>
    private const int Early = 950;

    /// <summary>It goes on so long after the sunset, when the fire is the light.</summary>
    internal const int Late = 250;
    private const int Evening = Early + Late;

    /// <summary>The wood of the fire: as much as one adult carries.</summary>
    public const int Logs = 2;

    /// <summary>The ticks of one round: the inner ring goes some steps, and then all cheer. One beat for all is calm to look at.</summary>
    public const int Beat = 120;

    /// <summary>So many ticks the fire goes on when the people go home.</summary>
    private const int Embers = 300;

    /// <summary>The time to bring a tool or a load away first.</summary>
    internal const int EmptyingHands = 200;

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

    /// <summary>Nothing stands or lies on the ground around this place.</summary>
    internal bool IsClear(Position place) => Open(Things(), Cell.Of(place)) == Ground.Length;

    private int Open(Dictionary<Cell, bool> closed, Cell middle) =>
        Ground.Count(way => new Cell(middle.C + way.C, middle.R + way.R) is var cell && !closed.ContainsKey(cell) && ways.Cost(world, cell) == CostMap.Flat);

    /// <summary>The city of this person celebrates now.</summary>
    public bool Calls(Entity person) => Ownership.Of(world, person) is var city && IsNow(world, city) && StageRules.Reached(world, city)!.Feast is not null;

    /// <summary>The visit of this person at the feast of this evening, or null.</summary>
    /// <param name="person">Somebody of the city.</param>
    /// <param name="citizen">The same person.</param>
    /// <param name="before">The ticks that the person needs before the walk.</param>
    public Visit? Join(Entity person, Citizen citizen, int before = 0)
    {
        var city = Ownership.Of(world, person);
        if (!IsNow(world, city) || StageRules.Reached(world, city) is not { Feast: { } middle } reached || Body.Age(citizen, world.Now) < NeedSystem.InfantAge)
        {
            return null;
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
        if (visit.Number == Lighter && reached.LitAt < 0 && Light(person, at, middle, reached) is { } first)
        {
            return first;
        }
        var time = Math.Max(0, world.Now - reached.FeastAt);
        var place = Stand(middle, visit.Number, (int)(time / Beat));
        return !IsOpen([], place) ? null
            : Reach.Near(at, place, 100) ? Act.Meet(Deed.Celebrate, middle, (int)Math.Min(Turn, Beat - (time % Beat)))
            : ways.CanReach(world, Cell.Of(at), Cell.Of(place)) ? Act.WalkTo(place) : null;
    }

    // Two logs from the nearest store to the middle. Then the wood burns, and it is no heap that somebody carries away.
    private Act? Light(Entity person, Position at, Position middle, StageReached reached)
    {
        var heap = world.All<Pile>().FirstOrDefault(item => item.Component.Good == Good.Wood && Reach.Near(world.Get<Position>(item.Entity), middle, 300)).Entity;
        if (heap != default)
        {
            // Nobody stands in the flames.
            if (Reach.Near(at, middle, 1_800))
            {
                return null;
            }
            world.Destroy(heap);
            world.Set(Culture.Home(world, Ownership.Of(world, person))!.Value, reached with { LitAt = world.Now });
            return null;
        }
        if (world.Get<Hands>(person).Holds(Good.Wood) is var held and > 0)
        {
            return Reach.Near(at, middle, 100) ? Act.Drop(Good.Wood, held) : ways.CanReach(world, Cell.Of(at), Cell.Of(middle)) ? Act.WalkTo(middle) : null;
        }
        var here = Cell.Of(at);
        var store = Ownership.All<Stock>(world, Ownership.Of(world, person)).Where(item => Storage.IsStore(world, item.Entity) && item.Component.Held[Good.Wood] >= Logs)
            .OrderBy(item => ways.Distance(world, here, Reach.Goal(world, item.Entity))).ThenBy(item => item.Entity.Id).Select(item => item.Entity).FirstOrDefault();
        // A fire that burns only when all go home is not worth the way.
        return store == default || !(world.Now + (2 * WayTime.Ticks(world, ways, person, here, Reach.Goal(world, store))) < reached.FeastAt + Early) ? null
            : ErrandSteps.GoTo(world, ways, person, store) ?? Act.Take(store, Good.Wood, Logs);
    }

    // Goods on the ground and trees are no wall, but nobody stands in them.
    private Dictionary<Cell, bool> Things()
    {
        Dictionary<Cell, bool> things = [];
        foreach (var thing in world.All<Pile>().Select(item => item.Entity).Concat(world.All<Tree>().Select(item => item.Entity)).Concat(world.All<Carrier>().Select(item => item.Entity)))
        {
            things[Cell.Of(world.Get<Position>(thing))] = true;
        }
        return things;
    }

    private bool IsOpen(Dictionary<Cell, bool> closed, Position at) => Cell.Of(at) is var cell && !closed.ContainsKey(cell) && ways.Cost(world, cell) is CostMap.Flat or CostMap.Road;
}

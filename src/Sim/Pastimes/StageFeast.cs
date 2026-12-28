using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Pastimes;

/// <summary>
/// The evening when a hamlet became a town, or a town a city. In the golden light, everybody puts down the tool a little earlier,
/// and the people stand around one place in the open and cheer. It costs only the last minute of this one work day.
/// </summary>
public sealed class StageFeast(World world, Ways ways)
{
    /// <summary>It begins so long before the night, while the sun is still over the hills.</summary>
    private const int Early = 950;

    /// <summary>It ends with the first dark, so nobody goes back to work for a moment.</summary>
    private const int Evening = Early + 100;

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
    private static readonly (int Far, int Step, int First)[] Rings = [(2_400, 3, 0), (3_700, 2, 1), (5_000, 1, 0), (6_300, 1, 0)];

    private static readonly Position[] Places = [.. Rings.SelectMany(ring => Enumerable.Range(0, Circle.Length / ring.Step).Select(i =>
    {
        var (x, z) = Circle[(ring.First + (i * ring.Step)) % Circle.Length];

        // People do not stand as columns do.
        var far = ring.Far + (((i * 137 % 5) - 2) * 110);
        return new Position(x * far / 1_000, z * far / 1_000);
    }))];

    /// <summary>The first evening that is not in winter: then nobody goes out.</summary>
    public static long Date(long now) => Clock.NextEvening(now + Soonest + Early) - Early;

    public static bool IsNow(World world, int city) =>
        StageRules.Reached(world, city) is { FeastAt: >= 0 and var at } && world.Now >= at && world.Now < at + Evening;

    /// <summary>The place of the person with this number.</summary>
    public static Position Stand(Position middle, int number) => new(middle.X + Places[number].X, middle.Z + Places[number].Z);

    /// <summary>The nearest place to the middle of the city with room for everybody, or the one with the most room.</summary>
    public Position? FindPlace(int city)
    {
        var closed = Things();
        var wanted = Math.Min(StageRules.People(world, city), Places.Length);
        var start = Cell.Of(Ownership.Middle(world, city));
        var (best, most) = ((Position?)null, 0);
        for (var ring = 0; ring <= Farthest && most < wanted; ring++)
        {
            for (var r = -ring; r <= ring && most < wanted; r++)
            {
                for (var c = -ring; c <= ring && most < wanted; c += Math.Abs(r) == ring ? 1 : 2 * ring)
                {
                    var middle = new Cell(start.C + c, start.R + r).Center;
                    var open = !IsOpen(closed, middle) ? 0 : Enumerable.Range(0, wanted).Count(number => IsOpen(closed, Stand(middle, number)));
                    (best, most) = open > most ? (middle, open) : (best, most);
                }
            }
        }
        return best;
    }

    /// <summary>The city of this person celebrates now.</summary>
    public bool Calls(Entity person) => Ownership.Of(world, person) is var city && IsNow(world, city) && StageRules.Reached(world, city)!.Feast is not null;

    /// <summary>The visit of this person at the feast of this evening, or null.</summary>
    public Visit? Join(Entity person, Citizen citizen)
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
            if (taken[number] || !IsOpen(closed, Stand(middle, number)))
            {
                continue;
            }
            var walk = WayTime.Ticks(world, ways, person, here, Cell.Of(Stand(middle, number)));
            var left = reached.FeastAt + Evening + (person.Id % 5 * Goodbye) - world.Now - walk;
            return left >= Turn ? new(Deed.Celebrate, 0, number, (int)(left.Value / Turn), middle) : null;
        }
        return null;
    }

    /// <summary>The next step of a person who goes there or is there, or null when it is over.</summary>
    public Act? Step(Entity person, Visit visit)
    {
        var (at, place) = (world.Get<Position>(person), Stand(visit.Spot!, visit.Number));
        return !IsOpen([], place) ? null
            : Reach.Near(at, place, 100) ? Act.Meet(Deed.Celebrate, visit.Spot!, Turn)
            : ways.CanReach(world, Cell.Of(at), Cell.Of(place)) ? Act.WalkTo(place) : null;
    }

    // Goods on the ground and trees are no wall, but nobody stands in them.
    private Dictionary<Cell, bool> Things()
    {
        Dictionary<Cell, bool> things = [];
        foreach (var thing in world.All<Pile>().Select(item => item.Entity).Concat(world.All<Tree>().Select(item => item.Entity)))
        {
            things[Cell.Of(world.Get<Position>(thing))] = true;
        }
        return things;
    }

    private bool IsOpen(Dictionary<Cell, bool> closed, Position at) => Cell.Of(at) is var cell && !closed.ContainsKey(cell) && ways.Cost(world, cell) is CostMap.Flat or CostMap.Road;
}

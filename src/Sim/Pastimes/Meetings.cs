using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Pastimes;

/// <summary>
/// The groups in the open: neighbors who talk and children who play. A group has its middle in the middle of a free cell,
/// and each person an own place around it.
/// </summary>
internal sealed class Meetings(World world, Ways ways, TreeMap trees)
{
    /// <summary>The most people who talk together.</summary>
    public const int Talkers = 4;

    private const int Ring = 700;
    private const int RingAside = 495;
    private const int Tries = 10;
    private const int FromDoor = 2;
    private const int Farthest = 6;

    // Two people stand opposite each other, and the next ones between them.
    private static readonly (int X, int Z)[] Straight = [(0, -Ring), (0, Ring), (Ring, 0), (-Ring, 0)];
    private static readonly (int X, int Z)[] Aslant = [(-RingAside, -RingAside), (RingAside, RingAside), (RingAside, -RingAside), (-RingAside, RingAside)];

    /// <summary>Where the person with this number stands.</summary>
    public static Position Place(Visit visit)
    {
        var middle = visit.Spot!;
        if (visit.Deed == Deed.Play)
        {
            return Game.Start(middle, visit.Number);
        }
        var cell = Cell.Of(middle);
        var (x, z) = ((cell.C + cell.R) % 2 == 0 ? Straight : Aslant)[visit.Number];
        return new(middle.X + x, middle.Z + z);
    }

    /// <summary>A group of the own city near this place that has room, or a new one near the door. Null when the ground is full.</summary>
    public Visit? Join(Entity person, Deed deed, Position near, int reach, Cell door, int rounds)
    {
        var (city, most) = (Ownership.Of(world, person), deed == Deed.Play ? Game.Lanes : Talkers);
        var groups = new Dictionary<Position, int>();
        foreach (var (other, visit) in world.All<Visit>())
        {
            if (visit.Spot is { } spot && visit.Deed == deed && Reach.Near(spot, near, reach) && Ownership.Of(world, other) == city)
            {
                groups[spot] = groups.GetValueOrDefault(spot) | (1 << visit.Number);
            }
        }
        var here = Cell.Of(world.Get<Position>(person));
        foreach (var (spot, taken) in groups.OrderBy(group => group.Key.X).ThenBy(group => group.Key.Z))
        {
            for (var number = 0; number < most; number++)
            {
                if ((taken & (1 << number)) == 0 && ways.CanReach(world, here, Cell.Of(spot)))
                {
                    return new(deed, 0, number, rounds, spot);
                }
            }
        }
        for (var i = 0; i < Tries; i++)
        {
            var cell = new Cell(door.C + world.Random.Next((2 * Farthest) + 1) - Farthest, door.R + world.Random.Next((2 * Farthest) + 1) - Farthest);
            if (IsFree(cell, deed == Deed.Play ? 1 : 0) && ways.CanReach(world, here, cell))
            {
                return new(deed, 0, 0, rounds, cell.Center);
            }
        }
        return null;
    }

    /// <summary>Nothing was built or planted there since the group began.</summary>
    public bool IsOpen(Visit visit)
    {
        var middle = Cell.Of(visit.Spot!);
        var around = visit.Deed == Deed.Play ? 1 : 0;
        for (var r = -around; r <= around; r++)
        {
            for (var c = -around; c <= around; c++)
            {
                if (ways.Cost(world, new(middle.C + c, middle.R + r)) != CostMap.Flat)
                {
                    return false;
                }
            }
        }
        return true;
    }

    // Grass with no slope: no road, no crop and no water. The ways to the doors stay free too.
    private bool IsFree(Cell cell, int around)
    {
        var land = Placement.TheLand(world);
        if (cell.C <= around || cell.R <= around || cell.C >= land.Columns - around - 1 || cell.R >= land.Rows - around - 1
            || !IsOpen(new(around == 0 ? Deed.Talk : Deed.Play, 0, 0, 0, cell.Center)))
        {
            return false;
        }
        foreach (var (_, building) in world.All<Building>())
        {
            if (!building.Kind.Open && Apart(building.Entrance, cell) < FromDoor + around)
            {
                return false;
            }
        }
        foreach (var (_, visit) in world.All<Visit>())
        {
            if (visit.Spot is { } spot && Apart(Cell.Of(spot), cell) <= around + (visit.Deed == Deed.Play ? 1 : 0))
            {
                return false;
            }
        }
        foreach (var (pile, _) in world.All<Pile>())
        {
            if (Apart(Cell.Of(world.Get<Position>(pile)), cell) <= around)
            {
                return false;
            }
        }
        // The crown is wide, but only the trunk is in the way.
        foreach (var (_, foot) in trees.Read(world))
        {
            if (Apart(foot, cell) <= around)
            {
                return false;
            }
        }
        return true;
    }

    private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));
}

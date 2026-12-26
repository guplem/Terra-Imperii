using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Transport;

/// <summary>
/// The ground before a stable, for one carrier. The leader comes in a straight line, so the cart points at the stall. Then
/// the animals walk out of the yoke straight below the roof, and later straight back.
/// </summary>
internal sealed class Yard
{
    // In millimetres. The leader stops so near to the place, and the animals do the last step.
    private const int Near = 300;
    private const int Askew = 2_600;
    private const int Lane = 200;

    // The yard, from the middle of the building. The ox cart ends 10 m before it.
    private const int Deep = 11_000;
    private const int Broad = 6_000;

    // The straight way in, as a part of the pole. The longer it is, the straighter comes the cart.
    private static readonly int[] Ways = [300, 200, 130];

    private readonly WallBox _walls;
    private readonly CarrierKind _kind;
    private readonly Stall _stall;

    private Yard(Building building, CarrierKind kind, Stall stall)
    {
        (_walls, _kind, _stall) = (building.Walls, kind, stall);
        (Wheels, Leader, Bed) = (Out(stall.Wheels), Out(stall.Leader), Out(stall.Bed));
        Rack = Out((stall.Bed.Aside, stall.Bed.Ahead - 1_000));
        var yoke = Hitch.At(Wheels, Leader, kind, kind.Yoke, 0);
        long x = Bed.X - yoke.X, z = Bed.Z - yoke.Z;
        Length = (int)WholeMath.Root((x * x) + (z * z));
    }

    public Position Wheels { get; }

    public Position Leader { get; }

    public Position Bed { get; }

    /// <summary>A point behind the food, so an animal in the stall looks at it.</summary>
    public Position Rack { get; }

    /// <summary>From the yoke to the bed.</summary>
    public int Length { get; }

    /// <summary>Null when the carrier has no stall, or no stable at this moment.</summary>
    public static Yard? Of(World world, Carrier carrier) =>
        carrier.Kind.Stall is { } stall && world.TryGet<Building>(new(carrier.Home), out var home) && !world.Has<Demolition>(new(carrier.Home))
            ? new(home, carrier.Kind, stall) : null;

    public static Yard? Of(Building building, CarrierKind kind) => kind.Stall is { } stall ? new(building, kind, stall) : null;

    /// <summary>The building needs this cell without a tree: its own ground, and the yard of a stable.</summary>
    public static bool Clears(Building building, Cell cell)
    {
        if (building.Covers(cell) || building.Role != Role.Stable)
        {
            return building.Covers(cell);
        }
        var (aside, ahead) = building.Walls.Into(cell.Center);
        return ahead > 0 && ahead < Deep && Math.Abs(aside) < Broad;
    }

    /// <summary>The carrier stands exactly on its place, so the animals can go in and out.</summary>
    public bool Holds(Position wheels, Position leader) => wheels == Wheels && leader == Leader;

    /// <summary>It is so near to its place that the animals can do the rest.</summary>
    public bool IsAlmost(Position wheels, Position leader) => Reach.Near(leader, Leader, Near) && Reach.Near(wheels, Wheels, Askew);

    public bool IsAt(Position leader) => Reach.Near(leader, Leader, Near);

    /// <summary>Nothing stands on the place of the carrier or between it and the building.</summary>
    public bool IsFree(World world, Ways roads)
    {
        for (var at = 0; at <= _kind.Pole; at += Land.CellSize / 2)
        {
            if (roads.Cost(world, Cell.Of(Hitch.At(Wheels, Leader, _kind, at, 0))) == 0)
            {
                return false;
            }
        }
        return roads.Cost(world, Cell.Of(Leader)) > 0;
    }

    /// <summary>The next point on the way in: the beginning of the straight part, or the place of the leader.</summary>
    public Position Next(World world, Ways roads, Position leader, Position wheels)
    {
        var (back, side) = Behind(leader);
        var far = Room(world, roads);
        return far == 0 || (Math.Abs(side) <= Lane && (back >= far / 2 || Reach.Near(wheels, Wheels, (int)Math.Max(Askew, back)))) ? Leader : Back(far);
    }

    // How far the leader is before the place, on the line of the carrier, and to the side of it.
    private (long Back, long Side) Behind(Position leader)
    {
        var (aside, ahead) = _walls.Into(leader);
        var (x, z) = (aside - _stall.Leader.Aside, ahead - _stall.Leader.Ahead);
        return _stall.Wheels.Aside == _stall.Bed.Aside && _kind.Yoke > 0 ? (z, x) : (-x, z);
    }

    private Position Back(int far) =>
        _kind.Yoke > 0 ? Out((_stall.Leader.Aside, _stall.Leader.Ahead + far)) : Out((_stall.Leader.Aside - far, _stall.Leader.Ahead));

    private int Room(World world, Ways roads)
    {
        foreach (var way in Ways)
        {
            var far = _kind.Pole * way / 100;
            var isOpen = true;
            for (var at = Land.CellSize / 2; isOpen && at <= far; at += Land.CellSize / 2)
            {
                isOpen = roads.Cost(world, Cell.Of(Back(at))) > 0;
            }
            if (isOpen)
            {
                return far;
            }
        }
        return 0;
    }

    private Position Out((int Aside, int Ahead) place) => _walls.Out(place.Aside, place.Ahead);
}

using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;

namespace Terra.Sim.Herding;

/// <summary>Where a herd can walk now. It is a cache: it reads the houses again when one is new or gone.</summary>
internal sealed class OpenLand
{
    /// <summary>The animals stand around the middle of their herd, so it keeps away from the edge of the map.</summary>
    private const int Edge = 12_000;

    /// <summary>Nobody walks through a house and its yard, so far from the middle.</summary>
    private const int Yard = 9_000;

    private readonly List<Position> _houses = [];
    private World _world = null!;
    private Land _land = null!;
    private (long Buildings, long Fields) _seen;

    public static OpenLand Of(World world) => new OpenLand().Read(world);

    public OpenLand Read(World world)
    {
        var now = (world.Revision<Building>(), world.Revision<Field>());
        if (_world == world && _seen == now)
        {
            return this;
        }
        (_world, _land, _seen) = (world, Placement.TheLand(world), now);
        _houses.Clear();
        foreach (var (entity, building) in world.All<Building>())
        {
            // A road closes no way, but nobody walks through a ditch.
            if (!building.Kind.Open || building.Role == Role.Canal)
            {
                _houses.Add(building.Middle);
            }
            if (world.TryGet<Field>(entity, out var field))
            {
                for (var i = 0; i < field.Cells.Count; i += 4)
                {
                    _houses.Add(field.Cells[i].Center);
                }
            }
        }
        return this;
    }

    /// <summary>No water, no steep ground and no building is on the straight line, and grass is at its end.</summary>
    public bool HasWay(Position from, Position to)
    {
        if (!IsGrass(to))
        {
            return false;
        }
        var steps = Math.Max(1, WholeMath.Root(Herds.Apart(from, to)) / Land.CellSize);
        for (var step = 1L; step <= steps; step++)
        {
            var cell = Cell.Of(new(from.X + (int)((to.X - from.X) * step / steps), from.Z + (int)((to.Z - from.Z) * step / steps)));
            if (_land.StepCost(cell.C, cell.R) == 0)
            {
                return false;
            }
        }
        foreach (var house in _houses)
        {
            // Who built beside the herd did not catch it: it may always go farther from the house.
            if (IsNearLine(house, from, to) && !(Reach.Near(house, from, Yard) && Herds.Apart(house, to) > Herds.Apart(house, from) && !Reach.Near(house, to, Yard)))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Dry grass that is flat enough.</summary>
    public bool IsGrass(Position at)
    {
        var cell = Cell.Of(at);
        return at.X >= Edge && at.Z >= Edge && _land.Has(new(cell.C + (Edge / Land.CellSize), cell.R + (Edge / Land.CellSize))) && _land.StepCost(cell.C, cell.R) > 0 && _land.GroundAt(at.X, at.Z) == Ground.Grass
            && Placement.Ground(_land, cell) == Refusal.None;
    }

    /// <summary>No house is so near.</summary>
    public bool IsQuiet(Position at, int distance)
    {
        foreach (var house in _houses)
        {
            if (Reach.Near(house, at, distance))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>No tree stands so near. A herd of deer wants some room between the trunks.</summary>
    public bool HasRoom(Position at, int distance)
    {
        foreach (var (tree, _) in _world.All<Tree>())
        {
            if (Reach.Near(_world.Get<Position>(tree), at, distance))
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsNearLine(Position house, Position from, Position to)
    {
        var length = Herds.Apart(from, to);
        if (length == 0)
        {
            return false;
        }
        var along = Math.Clamp((((long)house.X - from.X) * (to.X - from.X)) + (((long)house.Z - from.Z) * (to.Z - from.Z)), 0, length) * 1_000 / length;
var (x, z) = (house.X - from.X - ((to.X - from.X) * along / 1_000), house.Z - from.Z - ((to.Z - from.Z) * along / 1_000));
        return (x * x) + (z * z) <= (long)Yard * Yard;
    }
}

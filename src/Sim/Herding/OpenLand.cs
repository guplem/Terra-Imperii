using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;

namespace Terra.Sim.Herding;

/// <summary>Where a herd can walk now. It reads the houses once, so many herds can ask it.</summary>
internal sealed class OpenLand
{
    private readonly World _world;
    private readonly Land _land;
    private readonly List<Position> _houses = [];

    public OpenLand(World world)
    {
        (_world, _land) = (world, Placement.TheLand(world));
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
        return !_houses.Exists(house => IsNearLine(house, from, to));
    }

    /// <summary>Dry grass that is flat enough.</summary>
    public bool IsGrass(Position at)
    {
        var cell = Cell.Of(at);
        return at.X >= 0 && at.Z >= 0 && _land.Has(cell) && _land.StepCost(cell.C, cell.R) > 0 && _land.GroundAt(at.X, at.Z) == Ground.Grass
            && Placement.Ground(_land, cell) == Refusal.None;
    }

    /// <summary>No house is so near.</summary>
    public bool IsQuiet(Position at, int distance) => !_houses.Exists(house => Reach.Near(house, at, distance));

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

    // A house and its yard are about 7 m around their middle.
    private static bool IsNearLine(Position house, Position from, Position to)
    {
        const int yard = 9_000;
        var length = Herds.Apart(from, to);
        if (length == 0)
        {
            return false;
        }
        var along = Math.Clamp((((long)house.X - from.X) * (to.X - from.X)) + (((long)house.Z - from.Z) * (to.Z - from.Z)), 0, length) * 1_000 / length;
        return Reach.Near(house, new(from.X + (int)((to.X - from.X) * along / 1_000), from.Z + (int)((to.Z - from.Z) * along / 1_000)), yard);
    }
}

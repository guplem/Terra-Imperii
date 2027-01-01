using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Actions;

/// <summary>What stops a led body, for somebody who draws it. These are the numbers of the walk itself.</summary>
public static partial class Stride
{
    /// <summary>A led body keeps this distance from a solid part, in millimetres.</summary>
    public const int SolidAir = Solids.Air;

    /// <summary>The four corners of each solid part. A site has none before its work begins.</summary>
    public static IEnumerable<Position[]> SolidParts(World world, Entity entity, Building building)
    {
        var walls = building.Walls;
        return Stands(world, entity, building)
            ? Solids.Of(building).Select(box => new[] { walls.Out(box.Left, box.Back), walls.Out(box.Right, box.Back), walls.Out(box.Right, box.Front), walls.Out(box.Left, box.Front) })
            : [];
    }

    /// <summary>Each trunk and stump, and the circle around it where the middle of the body stays out.</summary>
    public static IEnumerable<(Position At, Func<Position[]> Circle)> SolidTrunks(World world) =>
        Trunks(world).Select(item => (world.Get<Position>(item.Entity)!, item.Size))
            .Select(item => (item.Item1, (Func<Position[]>)(() => Circle(item.Item1, Trunk * item.Size / 1000))));

    private static Position[] Circle(Position at, long wide) =>
        [.. Enumerable.Range(0, 12).Select(i => i * 30).Select(angle => new Position(at.X + (int)(wide * Compass.Cos(angle) / Compass.One), at.Z + (int)(wide * Compass.Sin(angle) / Compass.One)))];

    /// <summary>
    /// Nobody can stand in this cell, for example on a steep slope or on a grave. It is false for deep water, because some
    /// people swim, and for a building, because there only the solid parts stop a body.
    /// </summary>
    public static bool IsClosed(World world, Ways ways, Cell cell) =>
        !ways.HasGround(world, cell) && !ways.IsDeep(world, cell) && !world.All<Building>().Any(item => item.Component.Covers(cell));
}

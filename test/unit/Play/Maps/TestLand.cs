using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Play.Tests.Maps;

/// <summary>Small lands with a simple form, for tests of the drawing.</summary>
internal static class TestLand
{
    private const int Columns = 96;

    /// <param name="ground">The ground of a place from 0 to 1.</param>
    /// <param name="height">The metres of a dry place.</param>
    /// <param name="tree">A place that has trees.</param>
    /// <param name="start">Where the first people live. It is the middle when nobody says it.</param>
    /// <param name="hasZones">Its materials lie in zones, as in each new game. The test brings them.</param>
    public static World Of(Func<double, double, Ground> ground, Func<double, double, int>? height = null, Func<double, double, bool>? tree = null, bool hasZones = false, (double X, double Y)? start = null)
    {
        const int side = Columns + 1;
        T[] Each<T>(Func<double, double, T> value) => [.. Enumerable.Range(0, side * side).Select(at => value((double)(at % side) / Columns, (double)(at / side) / Columns))];
        var grounds = Each(ground);
        var fresh = grounds.Contains(Ground.River) ? 0 : 900_000;
        bool IsWet(double x, double y) => ground(x, y) is Ground.Sea or Ground.River;
        var land = new Land(
            Columns,
            Columns,
            start is { } first ? new Cell((int)(first.X * Columns), (int)(first.Y * Columns)).Center : new Cell(Columns / 2, Columns / 2).Center,
            Each((x, y) => IsWet(x, y) ? -1_500 : 1_000 * (height?.Invoke(x, y) ?? 5)),
            Each((x, y) => IsWet(x, y) ? 0 : Land.NoWater),
            grounds,
            Each((_, _) => fresh),
            hasZones ? new int[side * side] : null,
            hasZones ? new int[side * side] : null);
        var world = new World(1, []);
        world.Set(world.Create(), land);
        for (var at = 0; tree is not null && at < Columns * Columns; at++)
        {
            var (column, row) = (at % Columns, at / Columns);
            if (tree((double)column / Columns, (double)row / Columns))
            {
                var entity = world.Create();
                world.Set(entity, new Tree(column % 2 == 0 ? TreeKind.Pine : TreeKind.Broadleaf, 1_000, 0));
                world.Set(entity, new Cell(column, row).Center);
            }
        }
        return world;
    }

    /// <summary>The sea in the west, and a river from the east edge to it.</summary>
    public static World Coast() => Of((x, y) => x < 0.3 ? Ground.Sea : Math.Abs(y - 0.5) < 0.02 ? Ground.River : Ground.Grass);
}

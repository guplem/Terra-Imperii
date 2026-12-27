using System.Collections.Concurrent;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Tests.Terrain;

// A land takes much longer to make than to read, so the tests share one for each seed. No test changes it.
internal static class Lands
{
    public const int Size = 768_000;

    private static readonly ConcurrentDictionary<ulong, Lazy<World>> Worlds = new();

    // Most tests want the first twenty lands. Made at the same time, no test waits for them one after another.
    private static readonly Lazy<bool> First = new(() => Parallel.For(1, 21, seed => Make((ulong)seed)).IsCompleted);

    public static World World(ulong seed) => First.Value ? Make(seed) : throw new InvalidOperationException();

    private static World Make(ulong seed) => Worlds.GetOrAdd(seed, key => new(() => NewGame.Create(GameChoices.Land(key), []))).Value;

    public static Land Of(ulong seed) => World(seed).All<Land>().Single().Component;

    /// <summary>The corner has water above the ground, and it is not the sea.</summary>
    public static bool IsRiver(Land land, int c, int r) =>
        land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.River;

    public static bool IsSea(Land land, int c, int r) => land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.Sea;

    public static IEnumerable<(int C, int R)> Corners(Land land) =>
        from r in Enumerable.Range(0, land.Rows + 1)
        from c in Enumerable.Range(0, land.Columns + 1)
        select (c, r);

    public static IEnumerable<(int C, int R)> Around(Land land, int c, int r) =>
        from dr in Enumerable.Range(-1, 3)
        from dc in Enumerable.Range(-1, 3)
        where (dc != 0 || dr != 0) && c + dc >= 0 && r + dr >= 0 && c + dc <= land.Columns && r + dr <= land.Rows
        select (c + dc, r + dr);

    /// <summary>Where a building that digs fits in the zone, and people can walk to its door.</summary>
    public static IEnumerable<Building> Fits(World world, BuildingType type, int zone, int[,] steps, Civilization people = Civilization.Rome)
    {
        var land = world.All<Land>().Single().Component;
        var kind = BuildingKinds.Of(type, people);
        return Corners(land).Where(at => at.C % 2 == 0 && at.R % 2 == 0 && land.ZoneAt(at.C * Land.CellSize, at.R * Land.CellSize) == zone)
            .Select(at => new Building(type, at.C - (kind.Width / 2), at.R - (kind.Depth / 2), 0) { Builders = people })
            .Where(place => Placement.Check(world, place, Ownership.FirstCity) == Refusal.None && steps[place.Entrance.C, place.Entrance.R] > 0);
    }

    /// <summary>The straight steps from the start to each cell, or 0.</summary>
    public static int[,] Steps(Land land)
    {
        var steps = new int[land.Columns, land.Rows];
        var open = new Queue<(int C, int R)>([(land.Start.X / Land.CellSize, land.Start.Z / Land.CellSize)]);
        steps[open.Peek().C, open.Peek().R] = 1;
        while (open.TryDequeue(out var at))
        {
            foreach (var (c, r) in ((int C, int R)[])[(at.C + 1, at.R), (at.C - 1, at.R), (at.C, at.R + 1), (at.C, at.R - 1)])
            {
                if (land.StepCost(c, r) > 0 && steps[c, r] == 0)
                {
                    steps[c, r] = steps[at.C, at.R] + 1;
                    open.Enqueue((c, r));
                }
            }
        }
        return steps;
    }
}

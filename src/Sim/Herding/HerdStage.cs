using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Herding;

/// <summary>
/// Puts the wild herds on a new land, at the edge of the woods and away from the houses. Later, new ones come from the edge of
/// the map to a land that lacks some.
/// </summary>
internal static class HerdStage
{
    /// <summary>The land has room for one herd of each kind in a square with this side.</summary>
    internal const int Slot = 256_000;

    // Layers of the noise that no other stage uses.
    private const int Layer = 160;

    private const int Tries = 40;
    private const int Quiet = 45_000;

    /// <summary>What lives near each first village.</summary>
    private static readonly (HerdType Type, int Herds)[] First = [(HerdType.Deer, 1), (HerdType.Rabbits, 2)];
    private const int NearVillage = 55_000;
    private const int FarFromVillage = 125_000;

    private const int EdgeOfTheMap = 15_000;
    private const int EdgeTries = 60;

    public static void Settle(World world, ulong seed)
    {
        var (land, noise, open, reach) = (Placement.TheLand(world), new FixedNoise(seed), OpenLand.Of(world), new Reach(Placement.TheLand(world)));
        var trees = world.All<Tree>().Select(item => world.Get<Position>(item.Entity)).ToArray();
        bool IsGood(Position at, HerdType type, bool isLate) => open.IsGrass(at) && Cell.Of(at) is var cell && reach.At(cell.C, cell.R) && open.IsQuiet(at, Quiet) && open.HasRoom(at, HerdKinds.Of(type).Apart)
            && (isLate || trees.Count(tree => Actions.Reach.Near(tree, at, 22_000)) >= 4)
            && !world.All<WildHerd>().Any(other => Actions.Reach.Near(other.Component.Home, at, 28_000));

        foreach (var city in Ownership.Cities(world))
        {
            var middle = Ownership.Middle(world, city);
            foreach (var (type, herds) in First)
            {
                for (var (i, found) = (0, 0); i < 4 * Tries && found < herds; i++)
                {
                    var degrees = noise.Below(360, Layer + (int)type, middle.X + i, middle.Z);
                    var far = NearVillage + ((FarFromVillage - NearVillage) * i / (4 * Tries)) + noise.Below(12_000, Layer + 10 + (int)type, middle.X + i, middle.Z);
                    var at = new Position(middle.X + (int)((long)far * Compass.Sin(degrees) / Compass.One), middle.Z + (int)((long)far * Compass.Cos(degrees) / Compass.One));
                    if (IsGood(at, type, i > 2 * Tries))
                    {
                        Place(world, type, at);
                        found++;
                    }
                }
            }
        }
        Position[] villages = [.. Ownership.Cities(world).Select(city => Ownership.Middle(world, city))];
        foreach (var type in HerdKinds.Wild)
        {
            for (var row = 0; row < land.Rows * Land.CellSize / Slot; row++)
            {
                for (var column = 0; column < land.Columns * Land.CellSize / Slot; column++)
                {
                    if (world.All<WildHerd>().Any(item => item.Component.Type == type && item.Component.Home.X / Slot == column && item.Component.Home.Z / Slot == row)
                        || noise.Below(1_000, Layer + 40 + (int)type, column, row) >= HerdKinds.Of(type).Wild!.Share)
                    {
                        continue;
                    }
                    for (var i = 0; i < Tries; i++)
                    {
                        var at = new Position(
                            (column * Slot) + noise.Below(Slot, Layer + 20 + (int)type, column + (i * 100), row), (row * Slot) + noise.Below(Slot, Layer + 30 + (int)type, column + (i * 100), row));
                        if (IsGood(at, type, false) && !villages.Any(village => Actions.Reach.Near(village, at, HerdKinds.Of(type).Wild!.FromVillage)))
                        {
                            Place(world, type, at);
                            break;
                        }
                    }
                }
            }
        }
    }

    // A third of a new herd is young.
    private static void Place(World world, HerdType type, Position at) => WildHerds.Add(world, type, at, 4, 2);

    /// <summary>One herd of each kind that the land lacks comes in spring, on foot from the edge of the map.</summary>
    internal static void Arrive(World world)
    {
        var land = Placement.TheLand(world);
        var squares = Math.Max(1, land.Columns * Land.CellSize / Slot) * Math.Max(1, land.Rows * Land.CellSize / Slot);
        OpenLand? open = null;
        foreach (var type in HerdKinds.Wild)
        {
            if (world.All<WildHerd>().Count(item => item.Component.Type == type && Herds.Grown(item.Component) >= Herds.Pair) >= Math.Max(1, squares * HerdKinds.Of(type).Wild!.Share / 1_000))
            {
                continue;
            }
            open ??= OpenLand.Of(world);
            var (width, depth) = ((land.Columns * Land.CellSize) - (2 * EdgeOfTheMap), (land.Rows * Land.CellSize) - (2 * EdgeOfTheMap));
            for (var i = 0; i < EdgeTries; i++)
            {
                var side = world.Random.Next(4);
                var along = world.Random.Next(side % 2 == 0 ? width : depth);
                var at = side switch
                {
                    0 => new Position(EdgeOfTheMap + along, EdgeOfTheMap),
                    1 => new Position(EdgeOfTheMap, EdgeOfTheMap + along),
                    2 => new Position(EdgeOfTheMap + along, EdgeOfTheMap + depth),
                    _ => new Position(EdgeOfTheMap + width, EdgeOfTheMap + along),
                };
                var home = new Position(EdgeOfTheMap + world.Random.Next(width), EdgeOfTheMap + world.Random.Next(depth));
                if (open.IsGrass(at) && open.IsGrass(home) && open.IsQuiet(home, Quiet) && open.HasRoom(home, HerdKinds.Of(type).Apart))
                {
                    WildHerds.Add(world, type, home, 4, 0, at);
                    break;
                }
            }
        }
    }
}

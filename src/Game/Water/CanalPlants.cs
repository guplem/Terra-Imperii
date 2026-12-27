using Godot;
using Terra.Game.Land;
using Terra.Play.Water;
using Terra.Sim.Terrain;

namespace Terra.Game.Water;

/// <summary>
/// The reeds, the high grass and the small stones on the banks of some cells. They stand in groups where the canal has
/// water, and they grow when it comes.
/// </summary>
internal sealed partial class CanalPlants : Node3D
{
    private const int TriesInCell = 5;
    private const float GrowSeconds = 9;

    // Metres of free ground beside a road, so that no leaf lies on it.
    private const float RoadRoom = 0.8f;

    private readonly List<Young> _young = [];

    /// <param name="found">From <see cref="Find"/>.</param>
    /// <param name="small">The shapes.</param>
    /// <param name="now">The clock of the canals.</param>
    public CanalPlants(IReadOnlyList<Found> found, SmallPlants small, float now)
    {
        foreach (var group in found.GroupBy(plant => plant.Kind))
        {
            var plants = group.ToList();
            var details = small.Shapes.Kinds[group.Key];
            var copies = new DetailCopies(small.Watch, [.. plants.Select(plant => plant.Copy)], details, [130], details[0][0].Mesh);
            AddChild(copies);
            for (var i = 0; i < plants.Count; i++)
            {
                if (plants[i].Since + GrowSeconds > now)
                {
                    _young.Add(new(copies, i, plants[i]));
                }
            }
        }
        Grow(now);
    }

    /// <summary>One plant or stone.</summary>
    /// <param name="Kind">What it is.</param>
    /// <param name="Copy">Its place and size.</param>
    /// <param name="Since">When its water came.</param>
    internal sealed record Found(PlantKind Kind, Copy Copy, float Since);

    private sealed record Young(DetailCopies Copies, int Number, Found Plant);

    /// <summary>The plants of new water grow slowly.</summary>
    public void Grow(float now)
    {
        foreach (var (copies, number, plant) in _young)
        {
            var part = Mathf.SmoothStep(0, 1, (now - plant.Since) / GrowSeconds);
            copies.Change(number, plant.Copy with { Size = plant.Copy.Size * Mathf.Max(part, 0.001f) });
        }
        _young.RemoveAll(young => young.Plant.Since + GrowSeconds <= now);
    }

    /// <summary>Finds the plants of some cells. The same canal always gets the same ones.</summary>
    /// <param name="shape">All canals.</param>
    /// <param name="cells">The cells, also the ones beside the ditch.</param>
    /// <param name="ground">The height of the ground at a place.</param>
    /// <param name="roads">The cells of the roads, and those of houses.</param>
    public static List<Found> Find(ChannelShape shape, IEnumerable<Cell> cells, Func<float, float, float> ground, HashSet<Cell> roads)
    {
        List<Found> found = [];
        foreach (var cell in cells)
        {
            for (var i = 0; i < TriesInCell; i++)
            {
                float Any(int layer) => SoftNoise.Hash((cell.C * TriesInCell) + i, cell.R, layer);
                var (x, z) = ((cell.C + Any(310)) * Relief.Cell, (cell.R + Any(311)) * Relief.Cell);
                if (shape.At(x, z) is not { HasWater: true, Deep: > 0.6 } point || IsBesideRoad(roads, x, z))
                {
                    continue;
                }
                var high = ground(x, z);
                // Not where the river is, and not at the top of a deep ditch.
                if (high - point.Level is < 0.08 or > 0.7 || Choose((float)point.Side, x, z, Any(312)) is not { } kind)
                {
                    continue;
                }
                var size = Any(313);
                var scale = kind switch { PlantKind.Reeds => 0.30f + (size * 0.20f), PlantKind.TallGrass => 0.36f + (size * 0.26f), _ => 0.09f + (size * size * 0.17f) };
                var tint = kind == PlantKind.Pebble ? Colors.White : Undergrowth.Green(Any(314), Any(315), 1);
                var height = (float)ChannelShape.HeightOf(point, high);
                found.Add(new(kind, new(new(x, height, z), Any(316) * Mathf.Tau, Vector3.One * scale, tint), (float)point.WetSince));
            }
        }
        return found;
    }

    // The reeds stand at the water, and the grass on the bank. Between two groups the bank is free, so the water stays in view.
    private static PlantKind? Choose(float side, float x, float z, float any)
    {
        var group = SoftNoise.Smooth(x / 5.5f, z / 5.5f, 317);
        return side switch
        {
            > 0.80f and < 1.0f when group > 0.56f => PlantKind.Reeds,
            > 0.72f and < 1.35f when group < 0.44f && any < 0.42f => PlantKind.Pebble,
            > 1.02f and < 1.5f when group > 0.47f && any < 0.7f => PlantKind.TallGrass,
            _ => null,
        };
    }

    private static bool IsBesideRoad(HashSet<Cell> roads, float x, float z)
    {
        static int At(float length) => Mathf.FloorToInt(length / Relief.Cell);
        return roads.Contains(new(At(x - RoadRoom), At(z - RoadRoom))) || roads.Contains(new(At(x + RoadRoom), At(z - RoadRoom)))
            || roads.Contains(new(At(x - RoadRoom), At(z + RoadRoom))) || roads.Contains(new(At(x + RoadRoom), At(z + RoadRoom)));
    }
}

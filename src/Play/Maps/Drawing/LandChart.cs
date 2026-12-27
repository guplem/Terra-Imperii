using System.Numerics;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Play.Maps.Drawing;

/// <summary>All that the hand needs to know of a land: soft fields of <see cref="Fields"/>, and places from 0 to 1.</summary>
internal sealed class LandChart
{
    // The middle land has one tree for this many square metres. A wood has more.
    private const float MetresOfTree = 70;

    // A land with fewer trees than this share of the middle land is a desert.
    private const float BareLand = 0.25f;

    public LandChart(World world)
    {
        var land = world.All<Land>()[0].Component;
        if (land.Columns != land.Rows)
        {
            throw new ArgumentException($"A map is a square, and this land has {land.Columns} x {land.Rows} cells.", nameof(world));
        }
        var wide = (float)land.Columns * Land.CellSize;
        float[] Read(Func<int, int, float> value) => [.. Enumerable.Range(0, Fields.Side * Fields.Side).Select(at =>
        {
            var place = Fields.PlaceOf(at % Fields.Side, at / Fields.Side) * wide;
            return value((int)place.X, (int)place.Y);
        })];
        float[] Count(TreeKind kind)
        {
            var trees = new float[Fields.Side * Fields.Side];
            var cell = wide / 1000 / Fields.Side;
            foreach (var (entity, tree) in world.All<Tree>())
            {
                if (tree.Kind == kind)
                {
                    var place = world.Get<Position>(entity);
                    int CellOf(int along) => Math.Clamp((int)(along / wide * Fields.Side), 0, Fields.Side - 1);
                    trees[(CellOf(place.Z) * Fields.Side) + CellOf(place.X)] += MetresOfTree / (cell * cell);
                }
            }
            return Fields.Soft(trees, 2.5f);
        }
        Dry = Fields.Soft(Read((x, z) => land.GroundAt(x, z) == Ground.Sea ? 0 : 1), 1.5f);
        Offshore = Fields.Soft(Fields.Distance(at => Dry[at] >= 0.5f), 1.2f);
        Inland = Fields.Distance(at => Dry[at] < 0.5f);
        var height = Read((x, z) => Math.Max(0, land.HeightAt(x, z)) / 1000f);
        (Height, HeightAround) = (Fields.Soft(height, 2.2f), Fields.Soft(height, 16));
        Rough = Fields.Soft([.. Height.Zip(HeightAround, (here, around) => MathF.Abs(here - around))], 10);
        Fertile = Fields.Soft(Read((x, z) => land.FertilityAt(x, z) / 100f), 6);
        Sand = Read((x, z) => land.GroundAt(x, z) == Ground.Sand ? 1 : 0);
        (Leaves, Needles) = (Count(TreeKind.Broadleaf), Count(TreeKind.Pine));
        WoodsAround = Fields.Soft([.. Leaves.Zip(Needles, (leaves, needles) => leaves + needles)], 16);
        IsBare = WoodsAround.Zip(Dry, (woods, dry) => woods * dry).Sum() < BareLand * Dry.Sum();
        Rivers = RiverTrace.Of(land);
        HashSet<int> wet = [.. Rivers.SelectMany(river => river.Line).Where(place => place.X is >= 0 and < 1 && place.Y is >= 0 and < 1).Select(place => ((int)(place.Y * Fields.Side) * Fields.Side) + (int)(place.X * Fields.Side))];
        FromRiver = Fields.Distance(wet.Contains);
        Zones = MaterialZone.Of(world);
        Crossings = [.. Rivers.Count == 0 ? [] : Fords.Of(land).Select(ford =>
        {
            // The line of a river is softer than the water itself, and the ford is a part of the line.
            var middle = ford.Middle * 1000 / wide;
            return (Rivers.SelectMany(river => river.Line).MinBy(place => Vector2.DistanceSquared(place, middle)), ford.Across);
        })];
        Vector2 At(Position place) => new Vector2(place.X, place.Z) / wide;
        Cities = [At(land.Start), .. world.All<City>().Select(city => At(city.Component.Middle))];
    }

    /// <summary>1 on the land and 0 in the sea. The coast is at a half.</summary>
    public float[] Dry { get; }

    /// <summary>The cells from the sea to the land.</summary>
    public float[] Offshore { get; }

    /// <summary>The cells from the land to the sea.</summary>
    public float[] Inland { get; }

    /// <summary>The cells to the nearest river.</summary>
    public float[] FromRiver { get; }

    /// <summary>The metres above the sea.</summary>
    public float[] Height { get; }

    /// <summary>The mean height of a wide piece of land.</summary>
    public float[] HeightAround { get; }

    /// <summary>How many metres the land goes up and down here. A high plain has none.</summary>
    public float[] Rough { get; }

    /// <summary>From 0 to 1.</summary>
    public float[] Fertile { get; }

    /// <summary>1 on a beach.</summary>
    public float[] Sand { get; }

    /// <summary>The broadleaf trees. 1 is as many as in the middle land.</summary>
    public float[] Leaves { get; }

    /// <summary>The pines, in the same measure.</summary>
    public float[] Needles { get; }

    /// <summary>All trees of a wide piece of land, in the same measure.</summary>
    public float[] WoodsAround { get; }

    /// <summary>The low places of the rivers, where people cross, with the direction from bank to bank.</summary>
    public IReadOnlyList<(Vector2 Middle, Vector2 Across)> Crossings { get; }

    /// <summary>The whole land has almost no trees.</summary>
    public bool IsBare { get; }

    public IReadOnlyList<RiverTrace> Rivers { get; }

    /// <summary>The places that are rich in a material.</summary>
    public IReadOnlyList<MaterialZone> Zones { get; }

    /// <summary>The first huts of the player, and then the other cities.</summary>
    public IReadOnlyList<Vector2> Cities { get; }
}

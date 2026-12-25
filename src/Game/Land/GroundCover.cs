using Godot;
using Terra.Game.Shell;
using Terra.Play.Loading;
using Terra.Sim.Terrain;

namespace Terra.Game.Land;

/// <summary>
/// What grows on the ground and follows the changes of a game: the dark soil of a wood, the bushes and the flowers.
/// When trees fall, a thread finds the new cover, and the ground goes softly to its new color.
/// </summary>
internal sealed partial class GroundCover : Node3D
{
    // One tree darkens this much ground, before the blur.
    private const float Shade = 4.2f;

    // The river sees a pile and its foam as a stone of this size.
    private const float Pile = 0.3f;
    private const float PilePower = 0.55f;
    private const float ChangeSeconds = 2;

    // A small change of the wood in a tile does not make its plants again.
    private const float SeenChange = 0.12f;

    // The ground beside a building or a road is worn this far, in corners.
    private const int Worn = 2;

    // Between two houses the grass stays, so that the paths of the people are easy to see.
    private const float MostWorn = 0.20f;

    // The value of cleared ground with water. A plant goes away from 0.4, and only 1 is worn.
    internal const float Water = 0.5f;

    private readonly Relief _relief;
    private readonly GroundKinds _kinds;
    private readonly IReadOnlyList<PlantedTree> _country;
    private readonly List<ShaderMaterial> _painted;
    private readonly DetailWatch _watch;
    private readonly IReadOnlyList<Vector2> _flow;
    private bool _isRich = true;
    private readonly IReadOnlyDictionary<PlantKind, DetailShape[][]> _shapes;
    private readonly Dictionary<int, Node3D> _tiles = [];
    private readonly Dictionary<int, Vector3[]> _flowers = [];
    private readonly Dictionary<int, (Vector2 Place, float Radius)[]> _solid = [];
    private readonly Queue<(int Tile, List<(PlantKind Kind, Copy Copy)> Plants)> _toPlant = [];
    private readonly List<(Vector2[] Outline, float Value)> _newAreas = [];
    private readonly Dictionary<object, IReadOnlyList<Vector2>> _stirred = [];
    private bool _isStirNew;
    private Grown _now;
    private ImageTexture? _picture;
    private ImageTexture? _foam;
    private IReadOnlyList<PlantedTree> _trees;
    private IReadOnlyList<PlantedTree>? _newTrees;
    private Task<Cover>? _work;
    private float _change = 1;

    /// <param name="relief">The shape of the land.</param>
    /// <param name="kinds">The kinds of the ground, which say what grows there.</param>
    /// <param name="trees">The trees of the rules.</param>
    /// <param name="country">The trees outside the map. They never change.</param>
    /// <param name="painted">The materials that show the wood on the ground.</param>
    /// <param name="watch">It gives the camera to the plants.</param>
    /// <param name="shapes">The shapes of the plants: see <see cref="Undergrowth.Shapes"/>.</param>
    /// <param name="flow">The direction of the river at each corner. The foam of a stone follows it.</param>
    public GroundCover(
        Relief relief, GroundKinds kinds, IReadOnlyList<PlantedTree> trees, IReadOnlyList<PlantedTree> country, List<ShaderMaterial> painted, DetailWatch watch, IReadOnlyDictionary<PlantKind, DetailShape[][]> shapes, IReadOnlyList<Vector2> flow)
    {
        (_relief, _kinds, _country, _painted, _watch, _shapes, _trees, _flow) = (relief, kinds, country, painted, watch, shapes, trees, flow);
        var none = new float[relief.Size * relief.Size];
        _now = new(none, none, none);
    }

    /// <summary>The first plants. The city is there by now, so no flower stands in a field and then goes away.</summary>
    public IEnumerable<WorkStep> Begin()
    {
        const string part = LoadingBar.City;
        var size = _relief.Size;
        _trees = _newTrees ?? _trees;
        PlantedTree[] trees = [.. _trees, .. _country];
        (Vector2[], float)[] areas = [.. _newAreas];
        var stirred = Stirred();
        (_newTrees, _isStirNew) = (null, false);
        _newAreas.Clear();
        var finding = Task.Run(() => Find(_relief, _kinds, trees, _now, areas, _flow, (stirred, true), true));
        yield return new(part, finding);
        var first = finding.Result;
        _now = first.Now;
        _picture = ImageTexture.CreateFromImage(Image.CreateFromData(size, size, false, Image.Format.Rgba8, first.Picture));
        _foam = ImageTexture.CreateFromImage(Image.CreateFromData(size, size, false, Image.Format.R8, first.Foam));
        foreach (var material in _painted)
        {
            Give(material, 1);
        }
        yield return part;
        foreach (var (tile, found) in first.Tiles)
        {
            Plant(tile, found);
            yield return part;
        }
    }

    /// <summary>The rules changed the trees. The ground follows in the next seconds.</summary>
    public void Follow(IReadOnlyList<PlantedTree> trees) => _newTrees = trees;

    /// <summary>Takes the grass, the flowers and the small stones away inside an outline, in metres.</summary>
    public void Clear(Vector2[] outline) => _newAreas.Add((outline, 1));

    /// <summary>The same for a place with water. No feet wear the ground around it, so it stays green.</summary>
    public void ClearForWater(Vector2[] outline) => _newAreas.Add((outline, Water));

    /// <summary>One more material that shows the wood and the worn places of the ground.</summary>
    public void Paint(ShaderMaterial material)
    {
        _painted.Add(material);
        if (_picture is not null)
        {
            Give(material, Mathf.SmoothStep(0, 1, _change));
        }
    }

    private void Give(ShaderMaterial material, float change)
    {
        material.SetShaderParameter("wood_map", _picture!);
        material.SetShaderParameter("foam_map", _foam!);
        material.SetShaderParameter("wood_change", change);
    }

    /// <summary>The river makes foam at these places too, in metres. The next call of an owner replaces its places.</summary>
    public void StirAt(object owner, IReadOnlyList<Vector2> places)
    {
        if (places.Count > 0)
        {
            _stirred[owner] = places;
            _isStirNew = true;
        }
        else
        {
            _isStirNew |= _stirred.Remove(owner);
        }
    }

    /// <summary>The places with flowers in a circle.</summary>
    public IEnumerable<Vector3> FlowersNear(Vector2 place, float reach) =>
        _flowers.Values.Where(tile => new Vector2(tile[0].X, tile[0].Z).DistanceTo(place) < reach + Undergrowth.TileReach)
            .SelectMany(tile => tile)
            .Where(flower => new Vector2(flower.X, flower.Z).DistanceTo(place) < reach);

    /// <summary>The bushes and the stones, as an animal meets them.</summary>
    public IEnumerable<(Vector2 Place, float Radius)> Solid => _solid.Values.SelectMany(tile => tile);

    /// <summary>Another number after each change of the plants.</summary>
    public int Changes { get; private set; }

    public override void _Process(double delta)
    {
        if (_isRich != Picture.Details.HasLivingWater)
        {
            _isRich = Picture.Details.HasLivingWater;
            foreach (var tile in _tiles.Values)
            {
                Undergrowth.ShowRich(tile, _isRich);
            }
        }
        if (_toPlant.TryDequeue(out var next))
        {
            Plant(next.Tile, next.Plants);
        }
        if (_work is { IsCompleted: true })
        {
            Show(_work.GetAwaiter().GetResult());
            _work = null;
        }
        if (_change < 1)
        {
            _change = Mathf.Min(_change + ((float)delta / ChangeSeconds), 1);
            foreach (var material in _painted)
            {
                material.SetShaderParameter("wood_change", Mathf.SmoothStep(0, 1, _change));
            }
            return;
        }
        if (_work is null && _toPlant.Count == 0 && (_newTrees is not null || _newAreas.Count > 0 || _isStirNew))
        {
            _trees = _newTrees ?? _trees;
            PlantedTree[] trees = [.. _trees, .. _country];
            (Vector2[], float)[] areas = [.. _newAreas];
            var (relief, kinds, before, flow, stirred) = (_relief, _kinds, _now, _flow, (Stirred(), _isStirNew));
            (_newTrees, _isStirNew) = (null, false);
            _newAreas.Clear();
            _work = Closing.Work(() => Find(relief, kinds, trees, before, areas, flow, stirred, false));
        }
    }

    private Vector2[] Stirred() => [.. _stirred.Values.SelectMany(places => places)];

    public override void _ExitTree() => _work?.Wait();

    private void Show(Cover cover)
    {
        (_now, _change) = (cover.Now, 0);
        foreach (var material in _painted)
        {
            material.SetShaderParameter("wood_change", 0f);
        }
        _picture!.Update(Image.CreateFromData(_relief.Size, _relief.Size, false, Image.Format.Rgba8, cover.Picture));
        if (cover.Foam is not null)
        {
            _foam!.Update(Image.CreateFromData(_relief.Size, _relief.Size, false, Image.Format.R8, cover.Foam));
        }
        foreach (var tile in cover.Tiles)
        {
            _toPlant.Enqueue(tile);
        }
    }

    private void Plant(int tile, List<(PlantKind Kind, Copy Copy)> plants)
    {
        if (_tiles.Remove(tile, out var old))
        {
            old.QueueFree();
        }
        _flowers.Remove(tile);
        if (plants.Where(plant => plant.Kind == PlantKind.Flowers).Select(plant => plant.Copy.Place).ToArray() is { Length: > 0 } flowers)
        {
            _flowers[tile] = flowers;
        }
        _solid[tile] = [.. plants.Select(plant => Undergrowth.SolidOf(plant.Kind, plant.Copy)).OfType<(Vector2, float)>()];
        Changes++;
        AddChild(_tiles[tile] = Undergrowth.Plant(plants, _shapes, _watch));
        Undergrowth.ShowRich(_tiles[tile], _isRich);
    }

    // This runs in a thread. It only reads its input, and it makes new lists.
    private static Cover Find(Relief relief, GroundKinds kinds, IReadOnlyList<PlantedTree> trees, Grown before, (Vector2[] Outline, float Value)[] areas, IReadOnlyList<Vector2> flow, (Vector2[] Places, bool AreNew) stirred, bool all)
    {
        var size = relief.Size;
        var wood = new float[size * size];
        foreach (var tree in trees)
        {
            var column = Mathf.RoundToInt(tree.X / Relief.Cell) + Relief.Border;
            var row = Mathf.RoundToInt(tree.Z / Relief.Cell) + Relief.Border;
            if (column >= 0 && row >= 0 && column < size && row < size)
            {
                wood[(row * size) + column] += Shade;
            }
        }
        Distances.Blur(wood, size, 2);
        // Trees fall often and buildings come seldom, so most changes keep the cleared ground, its border and the foam.
        var isCleared = all || areas.Length > 0;
        var cleared = isCleared ? (float[])before.Cleared.Clone() : before.Cleared;
        foreach (var (outline, value) in areas)
        {
            Fill(relief, cleared, outline, value);
        }

        var worn = isCleared ? Around(cleared, size) : before.Worn;
        var picture = new byte[size * size * 4];
        static byte Byte(float value) => (byte)Mathf.Clamp((value * 255) + 0.5f, 0, 255);
        Parallel.For(0, size, row =>
        {
            for (var i = row * size; i < (row + 1) * size; i++)
            {
                (picture[i * 4], picture[(i * 4) + 1]) = (Byte(all ? wood[i] : before.Wood[i]), Byte(wood[i]));
                (picture[(i * 4) + 2], picture[(i * 4) + 3]) = (Byte(before.Worn[i]), Byte(worn[i]));
            }
        });

        var side = Undergrowth.Tiles(relief);
        var tiles = Enumerable.Range(0, side * side)
            .AsParallel()
            .Where(tile => all || IsDifferent(relief, Undergrowth.Area(tile % side, tile / side).Grow(Undergrowth.BushReach + Undergrowth.Outside), before.Wood, wood, before.Cleared, cleared))
            .Select(tile => (tile, Undergrowth.Find(relief, kinds, wood, cleared, tile % side, tile / side)))
            .ToList();
        // The foam goes away together with its stone.
        return new(new(wood, cleared, worn), picture, isCleared || stirred.AreNew ? LandTextures.Bytes(Foam(relief, cleared, flow, stirred.Places)) : null, tiles);
    }

    /// <summary>1 on a cleared place, and softly less beside it, where feet and tools wear the grass down.</summary>
    internal static float[] Around(float[] cleared, int size)
    {
        float[] trodden = [.. cleared.Select(value => value > Water ? value : 0)];
        var worn = (float[])trodden.Clone();
        Distances.Blur(worn, size, Worn);

        // The blur of a small hut is weak, but as many feet walk around it.
        for (var i = 0; i < worn.Length; i++)
        {
            worn[i] = Mathf.Max(Mathf.Min(worn[i] * 1.5f, MostWorn), trodden[i]);
        }
        return worn;
    }

    /// <summary>The foam of all stones that still stand in the river, and of other things in it.</summary>
    internal static float[] Foam(Relief relief, float[] cleared, IReadOnlyList<Vector2> flow, IReadOnlyList<Vector2> stirred)
    {
        var foam = new float[relief.Size * relief.Size];
        void Stir(Vector2 place, float size, float power)
        {
            var at = (place / Relief.Cell) + new Vector2(Relief.Border, Relief.Border);
            var corner = (Mathf.RoundToInt(at.Y) * relief.Size) + Mathf.RoundToInt(at.X);
            WaterShapes.Stir(foam, relief.Size, at, ((size * 0.8f) + 0.6f) / Relief.Cell, flow[corner], power);
        }
        foreach (var stone in Undergrowth.StonesLeft(relief, cleared))
        {
            Stir(new(stone.Place.X, stone.Place.Z), stone.Size, 1);
        }
        foreach (var place in stirred)
        {
            Stir(place, Pile, PilePower);
        }
        return foam;
    }

    private static bool IsDifferent(Relief relief, Rect2 area, float[] woodBefore, float[] wood, float[] clearedBefore, float[] cleared)
    {
        for (var z = area.Position.Y; z <= area.End.Y; z += Relief.Cell)
        {
            for (var x = area.Position.X; x <= area.End.X; x += Relief.Cell)
            {
                if (Mathf.Abs(Mathf.Min(relief.Sample(wood, x, z), 1) - Mathf.Min(relief.Sample(woodBefore, x, z), 1)) > SeenChange
                    || relief.Sample(cleared, x, z) != relief.Sample(clearedBefore, x, z))
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>The four corners of a cell in metres, for <see cref="LandView.ClearPlants"/>.</summary>
    public static Vector2[] Outline(Cell cell)
    {
        var (x, z) = (cell.C * Relief.Cell, cell.R * Relief.Cell);
        return [new(x, z), new(x + Relief.Cell, z), new(x + Relief.Cell, z + Relief.Cell), new(x, z + Relief.Cell)];
    }

    // A plant reads only the nearest corner, and that one can be this far away and on the other side of the outline.
    private const float ToCorner = Relief.Cell * 0.7072f;

    // Marks each corner that a plant inside the outline can read.
    internal static void Fill(Relief relief, float[] cleared, Vector2[] outline, float value = 1)
    {
        var (left, right) = (outline.Min(point => point.X), outline.Max(point => point.X));
        var (top, bottom) = (outline.Min(point => point.Y), outline.Max(point => point.Y));
        int Corner(float length) => Math.Clamp(Mathf.RoundToInt(length / Relief.Cell) + Relief.Border, 0, relief.Size - 1);
        for (var row = Corner(top - ToCorner); row <= Corner(bottom + ToCorner); row++)
        {
            for (var column = Corner(left - ToCorner); column <= Corner(right + ToCorner); column++)
            {
                if (Outcrops.Touches(outline, new((column - Relief.Border) * Relief.Cell, (row - Relief.Border) * Relief.Cell), ToCorner))
                {
                    ref var here = ref cleared[(row * relief.Size) + column];
                    here = Mathf.Max(here, value);
                }
            }
        }
    }

    /// <summary>The ground after the last change, with one value for each corner.</summary>
    private sealed record Grown(float[] Wood, float[] Cleared, float[] Worn);

    // There is no new foam when no ground was cleared.
    private sealed record Cover(
        Grown Now, byte[] Picture, byte[]? Foam, List<(int Tile, List<(PlantKind Kind, Copy Copy)> Plants)> Tiles);
}

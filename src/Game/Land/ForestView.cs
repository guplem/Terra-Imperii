using System.Collections.Concurrent;
using Godot;
using Terra.Game.Shell;
using Terra.Play.Loading;
using Terra.Sim.Terrain;
using Tree = Terra.Sim.Terrain.Tree;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Draws every tree, in square tiles. When the rules remove a tree, it only leaves its tile. New trees come in a tile of
/// their own.
/// </summary>
internal sealed partial class ForestView : Node3D
{
    // The side of the smallest tile, in metres. Each other tile has some of them on a side.
    private const float Tile = 64;

    private static readonly StringName Leaves = "leaves";
    private static readonly StringName Thinning = "thinning leaves";
    private static readonly StringName Limbs = "limbs";

    // The distances where a near tree changes its detail, and where a far one comes in its place. The first two have many
    // leaves, and the most triangles.
    private static readonly float[] Limits = [NearLeaves.Whole, NearLeaves.End, 105, 225, FarFrom];

    // A tile with fewer trees takes the next new ones too.
    private const int Few = 64;

    // At these two distances, a tree is about 23 and 9 pixels high on a screen of 900 lines.
    private const float FarFrom = 400;
    private const float SpeckFrom = 1000;

    // A simple shape makes the shadow, because the sun draws each shadow up to four times. From the first distance on it
    // is simpler, and from the second one it is one ball. The first change goes pixel by pixel: a small tree that grows
    // would throw a dark spot on the sunny ground near its foot.
    private const float ShadowChange = 60;
    private const float ShadowLimit = 240;

    private readonly SimWorld _world;
    private readonly Relief _relief;
    private readonly DetailWatch _watch;
    private readonly DetailShape[][][] _details = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly DetailShape[][][] _shadows = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly DetailShape[][][] _farShadows = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly DetailShape[][][] _far = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly TreeChanges _changes = new();
    private readonly Layer[] _layers;

    // The last detail of each tree that is not in a tile any more, by its number.
    private readonly Dictionary<int, int> _last = [];
    private long _shown = -1;

    // The first tiles come one after another. A tree that falls before all are there must wait, or it would stay for ever.
    private bool _isBeginning;
    private (bool Crown, bool Thinning, bool Limbs) _parts = BareTrees.Shown(0);

    /// <param name="world">The trees of the rules.</param>
    /// <param name="relief">The shape of the land.</param>
    /// <param name="watch">It gives the camera to the trees.</param>
    /// <param name="material">The look of a tree.</param>
    /// <param name="near">The same look, for a tree that can hide the city from the camera.</param>
    /// <param name="changing">The same look, for a tree that changes its detail now.</param>
    /// <param name="thinning">The same look, for a tree that loses its leaves now.</param>
    /// <param name="country">The trees outside the map.</param>
    public ForestView(SimWorld world, Relief relief, DetailWatch watch, Material material, Material near, Material changing, Material thinning, IEnumerable<PlantedTree> country)
    {
        (_world, _relief, _watch) = (world, relief, watch);
        foreach (var shape in Enum.GetValues<TreeShape>())
        {
            var details = new DetailShape[TreeMeshes.Details][];
            for (var detail = 0; detail < TreeMeshes.Details; detail++)
            {
                var paint = detail <= 1 ? near : material;
                var leaves = new DetailShape(TreeMeshes.Make(shape, detail), paint, changing);
                details[detail] = BareTrees.Is(shape) && detail < BareTrees.Details
                    ?
                    [
                        leaves with { Group = Leaves },
                        new(BareTrees.Make(shape, detail), paint, changing, Group: Limbs),
                        new(leaves.Mesh, thinning, thinning, Group: Thinning),
                    ]
                    : [leaves];
            }
            _details[(int)shape] = [.. details[..(TreeMeshes.Far + 1)], []];
            _far[(int)shape] = [[], .. details[(TreeMeshes.Far + 1)..]];
            _shadows[(int)shape] =
            [
                [new(TreeMeshes.Make(shape, TreeMeshes.Shadow), material, changing, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)],
                [new(TreeMeshes.Make(shape, TreeMeshes.MiddleShadow), material, changing, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)],
                [],
            ];
            _farShadows[(int)shape] =
            [
                [],
                [new(details[TreeMeshes.Far][0].Mesh, material, Shadow: GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)],
            ];
        }
        _layers = Layers();
        foreach (var (layer, _, trees) in InTiles([.. country], Layers()))
        {
            AddChild(new TreeTile(this, trees, layer.Make));
        }
    }

    /// <summary>The trees that the rules have now.</summary>
    public List<PlantedTree> Trees => _changes.Trees;

    /// <summary>The number of details of a near tree.</summary>
    public static int Steps => Limits.Length + 1;

    /// <summary>
    /// Counts the trees of each detail, from the copies for the near trees. The last number counts those that only the far
    /// copies show.
    /// </summary>
    public void CountDetails(int[] counts)
    {
        foreach (var tile in _layers[0].All)
        {
            tile.CountDetails(counts);
        }
    }

    /// <summary>The strength of the winter now.</summary>
    public Func<float> Winter { get; init; } = () => 0;

    /// <summary>The trees are different from the frame before.</summary>
    public event Action? Changed;

    // Changes the shape of the near trees with the strength of the winter, from 0 to 1. While the leaves go away, a tree
    // has its limbs and a crown with holes. Before and after that, the card draws only one shape.
    private void ShowWinter(float winter)
    {
        var parts = BareTrees.Shown(winter);
        if (parts == _parts)
        {
            return;
        }
        _parts = parts;
        foreach (var group in (StringName[])[Leaves, Thinning, Limbs])
        {
            foreach (var tree in GetTree().GetNodesInGroup(group).OfType<Node3D>())
            {
                tree.Visible = IsShown(group);
            }
        }
    }

    private bool IsShown(StringName part) => part == Leaves ? _parts.Crown : part == Thinning ? _parts.Thinning : _parts.Limbs;

    public override void _Process(double delta)
    {
        ShowWinter(Winter());
        var revision = _world.Revision<Tree>();
        if (revision == _shown || _isBeginning)
        {
            return;
        }
        _shown = revision;
        var (gone, added) = _changes.Look(_world);
        foreach (var tree in gone)
        {
            _last[tree.Id] = NearDetail(tree) ?? 0;
            foreach (var layer in _layers)
            {
                _ = layer.At(layer.KeyOf(tree)).Any(tile => tile.Remove(tree));
            }
        }
        foreach (var tree in added)
        {
            _last.Remove(tree.Id);
        }
        foreach (var (layer, key, here) in InTiles(added, _layers))
        {
            Grow(layer.At(key), layer.Make, here);
        }
        Changed?.Invoke();
    }

    // New trees get a tile of their own. While it is small, the next ones join it, because each tile is a draw call.
    private void Grow(List<TreeTile> tiles, MakeCopies make, List<PlantedTree> trees)
    {
        var old = tiles.Count > 0 && tiles[^1].Trees.Count < Few ? tiles[^1] : null;
        var made = new TreeTile(this, [.. old?.Trees ?? [], .. trees], make, old);
        if (old is not null)
        {
            tiles.RemoveAt(tiles.Count - 1);
            old.QueueFree();
        }
        tiles.Add(made);
        AddChild(made);
    }

    /// <summary>The first trees of the rules. Another thread makes them.</summary>
    public IEnumerable<WorkStep> Begin()
    {
        (_shown, _isBeginning) = (_world.Revision<Tree>(), true);
        ShowWinter(Winter());
        var making = Beside.Run(() => InTiles(_changes.Look(_world).New, _layers).AsParallel().WithDegreeOfParallelism(Beside.Threads)
            .Select(tile => (Tiles: tile.Layer.At(tile.Key), Node: new TreeTile(this, tile.Trees, tile.Layer.Make))).ToList());
        yield return new(LoadingBar.Land, making);
        foreach (var (tiles, node) in making.Result)
        {
            tiles.Add(node);
            AddChild(node);
            yield return LoadingBar.Land;
        }
        _isBeginning = false;
    }

    // The sun draws a tile up to four times, so the near shadows have the smallest ones. The eye sees thousands of far trees at
    // one time. They are cheap, but each tile is a draw call for each shape. So the far trees have the largest tiles.
    private Layer[] Layers() => [new(3, Near), new(8, Far), new(1, NearShadows), new(2, FarShadows)];

    private static List<(Layer Layer, (int, int) Key, List<PlantedTree> Trees)> InTiles(List<PlantedTree> trees, Layer[] layers) =>
        [.. layers.SelectMany(layer => trees.GroupBy(layer.KeyOf).Select(tile => (layer, tile.Key, tile.ToList())))];

    /// <summary>The shapes of one detail: the crown with its trunk, and then the limbs and the thin crown of a
    /// tree that is bare in winter.</summary>
    public DetailShape[] ShapesOf(TreeShape shape, int detail) => _details[(int)shape][detail];

    /// <summary>
    /// The detail that a tree shows, or the last one that it had when it is gone. The distance alone is not enough,
    /// because a tree near a limit keeps the detail that it had before.
    /// </summary>
    public int DetailOf(PlantedTree tree, float distance)
    {
        var shown = _last.Remove(tree.Id, out var last) ? last : NearDetail(tree);
        return shown ?? Limits.Count(limit => distance > limit * Picture.Details.PlantReach);
    }

    private int? NearDetail(PlantedTree tree) => _layers[0].At(_layers[0].KeyOf(tree)).Select(tile => tile.DetailOf(tree)).FirstOrDefault(detail => detail is not null);

    /// <summary>The simple shape that makes the shadow of a near tree.</summary>
    public Mesh ShadowOf(TreeShape shape) => _shadows[(int)shape][0][0].Mesh;

    /// <summary>
    /// Trees of one shape: the near ones, the far ones and the shadows of both. They go on with the changes of the older copies
    /// whose place they take.
    /// </summary>
    public DetailCopies[] Copies(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies[]? old = null) =>
        [Near(shape, copies, old?[0]), Far(shape, copies, old?[1]), NearShadows(shape, copies, old?[2]), FarShadows(shape, copies, old?[3])];

    private DetailCopies Near(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old) =>
        GoOn(old, new(_watch, copies, _details[(int)shape], Limits, Largest(shape)) { IsShown = IsShown, HasPartner = true });

    private DetailCopies Far(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old) =>
        GoOn(old, new(_watch, copies, _far[(int)shape], [FarFrom, SpeckFrom], Largest(shape)) { HasPartner = true });

    private DetailCopies NearShadows(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old) =>
        GoOn(old, new(_watch, copies, _shadows[(int)shape], [ShadowChange, ShadowLimit], Largest(shape)));

    private DetailCopies FarShadows(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old) =>
        GoOn(old, new(_watch, copies, _farShadows[(int)shape], [ShadowLimit], Largest(shape)));

    private Mesh Largest(TreeShape shape) => _details[(int)shape][0][0].Mesh;

    private static DetailCopies GoOn(DetailCopies? old, DetailCopies made)
    {
        if (old is not null)
        {
            made.Keep(old);
        }
        return made;
    }

    /// <summary>The place, the size and the tint of a tree.</summary>
    public Copy CopyOf(PlantedTree tree)
    {
        var (column, row) = (Mathf.FloorToInt(tree.X * 5), Mathf.FloorToInt(tree.Z * 5));
        var (light, warm) = (SoftNoise.Hash(column, row, 140), SoftNoise.Hash(column, row, 141));
        var group = SoftNoise.Smooth(tree.X / 34, tree.Z / 34, 142);
        var value = 0.84f + (light * 0.2f) + (group * 0.12f);
        var tint = new Color(value * (0.92f + (warm * 0.2f)), value, value * (1.02f - (warm * 0.2f)), 0.5f + (light * 0.5f));
        return new(
            new(tree.X, _relief.HeightAt(tree.X, tree.Z) - 0.1f, tree.Z),
            tree.Turn,
            new Vector3(1, tree.Stretch, 1) * tree.Size,
            tint);
    }

    private delegate DetailCopies MakeCopies(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old);

    // One kind of copies of all trees, in tiles.
    private sealed record Layer(int Together, MakeCopies Make)
    {
        private readonly ConcurrentDictionary<(int, int), List<TreeTile>> _tiles = [];

        public (int, int) KeyOf(PlantedTree tree) => (Mathf.FloorToInt(tree.X / (Tile * Together)), Mathf.FloorToInt(tree.Z / (Tile * Together)));

        public IEnumerable<TreeTile> All => _tiles.Values.SelectMany(tiles => tiles);

        public List<TreeTile> At((int, int) key) => _tiles.GetOrAdd(key, _ => []);
    }

    // The trees of one square of the land.
    private sealed partial class TreeTile : Node3D
    {
        private readonly Dictionary<TreeShape, DetailCopies> _shapes = [];
        private readonly ForestView _forest = null!;

        public TreeTile()
        {
        }

        public TreeTile(ForestView forest, List<PlantedTree> trees, MakeCopies make, TreeTile? old = null)
        {
            (_forest, Trees) = (forest, trees);
            foreach (var group in trees.GroupBy(tree => tree.Shape))
            {
                AddChild(_shapes[group.Key] = make(group.Key, [.. group.Select(forest.CopyOf)], old?._shapes.GetValueOrDefault(group.Key)));
            }
        }

        public List<PlantedTree> Trees { get; } = [];

        public void CountDetails(int[] counts)
        {
            foreach (var copies in _shapes.Values)
            {
                copies.CountDetails(counts);
            }
        }

        public bool Remove(PlantedTree tree)
        {
            if (_shapes.GetValueOrDefault(tree.Shape)?.Remove(_forest.CopyOf(tree).Place) != true)
            {
                return false;
            }
            Trees.RemoveAt(Trees.FindIndex(one => one.Id == tree.Id));
            return true;
        }

        public int? DetailOf(PlantedTree tree) => _shapes.GetValueOrDefault(tree.Shape)?.DetailAt(_forest.CopyOf(tree).Place);
    }
}

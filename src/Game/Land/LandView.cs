using Godot;
using Terra.Game.Shell;
using Terra.Game.Water;
using Terra.Game.World;
using Terra.Play.Loading;
using Terra.Sim.Buildings;
using Terra.Play.Maps;
using Terra.Play.Water;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using SimLand = Terra.Sim.Terrain.Land;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>Draws the land of the world: the ground, the water, the trees and the small plants.</summary>
public sealed partial class LandView : Node3D
{
    private readonly SimWorld _world;
    private readonly Relief _relief;
    private readonly FloorMap _floors;
    private readonly GroundKinds _kinds;
    private readonly LandTextures _textures;
    private readonly DitchHoles _ditches;
    private List<PlantedTree> _trees;
    private GroundCover? _cover;
    private TrailView? _trails;
    private Outcrops? _outcrops;
    private ILookup<(int, int), PlantedTree>? _treesByPlace;
    private Dictionary<int, PlantedTree>? _treesById;

    /// <summary>It reads the whole land, so call it on another thread. Then <see cref="Build"/> makes what the player sees.</summary>
    public LandView(SimWorld world)
    {
        _world = world;
        _relief = new Relief(world.All<SimLand>()[0].Component);
        _floors = new FloorMap(world, _relief.Land);
        _trees = PlantedTrees.OfWorld(world);
        var look = LandCharacter.Of(_relief.Land);
        _kinds = new GroundKinds(_relief, look);
        _textures = new LandTextures(_relief, _kinds, look);
        _ditches = new DitchHoles(_relief);
        Watch = new(() => Light(), new(_relief.HeightAt, -Relief.Border * Relief.Cell, _relief.MapSize + (Relief.Border * Relief.Cell)));
    }

    /// <summary>The strength of the winter now, from 0 to 1. Some trees lose their leaves with it.</summary>
    public Func<float> Winter { get; init; } = () => 0;

    /// <summary>The gold of the leaves that fall, now, from 0 to 1.</summary>
    public Func<float> Gilded { get; init; } = () => 0;

    /// <summary>
    /// The direction from the ground to the sun or the moon, and the distance from the camera that has shadows. A tree
    /// beside the picture can throw its shadow into it.
    /// </summary>
    public Func<(Vector3 To, float Reach)> Light { get; init; } = () => (Vector3.Up, float.MaxValue);

    /// <summary>The length of each side of the map, in metres.</summary>
    public float MapSize => _relief.MapSize;

    /// <summary>The land of the rules.</summary>
    internal SimLand Ground => _relief.Land;

    /// <summary>The height of the ground, also outside the map.</summary>
    public float HeightAt(float x, float z) => _relief.HeightAt(x, z);

    /// <summary>The height of the ground, of the water over it, or of the floor over both.</summary>
    public float SurfaceAt(float x, float z) => _floors.HeightAt(x, z) ?? WaterAt(x, z);

    /// <summary>The height of the ground, or of the water over it, also below a bridge.</summary>
    public float WaterAt(float x, float z) => _relief.HeightAt(x, z) + Mathf.Max(_relief.WaterAt(x, z), 0);

    /// <summary>The height of a floor that is not ready too.</summary>
    internal float FloorOf(Building bridge, float x, float z) => FloorMap.HeightOn(_relief.Land, bridge, x, z);

    /// <summary>What a foot stands on: the ground, the earth or the base of a building, the bed of a canal, or the floor of a bridge.</summary>
    public float FloorAt(float x, float z) => FloorAt(x, z, false);

    /// <summary>What a heap lies on. It never lies on the ground of a building that goes away, else it would fall.</summary>
    public float HeapAt(float x, float z) => FloorAt(x, z, true);

    private float FloorAt(float x, float z, bool lasting) =>
        _floors.HeightAt(x, z) ?? Mathf.Max(_ditches.FloorAt(x, z, _relief.HeightAt(x, z)), Raised.HeightAt(x, z, lasting) ?? float.MinValue);

    /// <summary>The same as <see cref="FloorAt"/>, without the holes that people dig. A thing lies on it, and a camera stays over it.</summary>
    public float GroundAt(float x, float z) => Mathf.Max(_relief.HeightAt(x, z), FloorAt(x, z));

    /// <summary>The ground that people heaped up below their buildings.</summary>
    internal RaisedGround Raised { get; } = new();

    /// <summary>The ground below the wheels of a cart, for its middle at this place.</summary>
    public Func<float, float, float> BelowWheels(Vector2 middle)
    {
        var land = _ditches.BelowWheels(middle);
        if (_floors.HeightAt(middle.X, middle.Y) is not null)
        {
            // The whole cart is on a bridge, or one axle still stands on the bank.
            return (x, z) => _floors.HeightAt(x, z) ?? land(x, z);
        }
        var isOver = Raised.HeightAt(middle.X, middle.Y) is not null;

        // One wheel never jumps up a wall while its cart passes beside it.
        return (x, z) => land(x, z) is var low && Raised.HeightAt(x, z) is { } high && (isOver || high < low + 0.6f) ? Mathf.Max(low, high) : low;
    }

    /// <summary>The height of the water around a foot, also in a canal. Without water, it is the ground or lower.</summary>
    public float WaterAround(float x, float z) => _ditches.WaterAt(x, z) ?? SurfaceAt(x, z);

    /// <summary>How deep the water around a foot is, also in a canal, as the player sees it now.</summary>
    internal float WadeAt(float x, float z) => _ditches.WaterAt(x, z) is { } water ? Mathf.Max(water - FloorAt(x, z), 0) : DepthAt(x, z);

    /// <summary>The canals changed. The ground gets holes for them, and no grass grows where people dig.</summary>
    internal void Dig(CanalFloor floor, HashSet<Cell> sites) => _ditches.Show(floor, sites);

    /// <summary>How wet the ground looks.</summary>
    internal WetGround Wet { get; private set; } = null!;

    /// <summary>The shapes of the small plants and stones. They are there after the first frame.</summary>
    internal SmallPlants Small { get; private set; } = null!;

    /// <summary>How much the trees in front of a camera hide, for a camera at a place that looks along a way.</summary>
    public float TreesInFront(Vector2 eye, Vector2 way)
    {
        var hidden = 0f;
        foreach (var tree in _trees)
        {
            var to = new Vector2(tree.X, tree.Z) - eye;
            var ahead = to.Dot(way);
            if (ahead is > -8 and < 85 && Mathf.Abs(to.Cross(way)) < 12 + (ahead * 0.7f))
            {
                hidden += 1 - (Mathf.Max(ahead, 0) / 95);
            }
        }
        return hidden;
    }

    /// <summary>
    /// Takes the grass, the flowers and the stones away inside an outline, in metres. A building or a farm calls it for
    /// its place. The trees belong to the rules, so they stay.
    /// </summary>
    public void ClearPlants(params Vector2[] outline)
    {
        _cover?.Clear(outline);
        _outcrops?.Clear(outline);
    }

    /// <summary>The same for a canal. The ground beside it stays green.</summary>
    internal void ClearForWater(Vector2[] outline)
    {
        _cover?.ClearForWater(outline);
        _outcrops?.Clear(outline);
    }

    /// <summary>The river makes foam at these things, such as the piles of a bridge. No places take the foam away.</summary>
    /// <param name="owner">What stands there. Its new places replace the old ones.</param>
    /// <param name="places">In metres.</param>
    internal void StirAt(object owner, IReadOnlyList<Vector2> places) => _cover?.StirAt(owner, places);

    /// <summary>A building took the place of this large rock.</summary>
    internal bool IsRockGone(int entity) => _outcrops?.IsGone(entity) ?? false;

    /// <summary>The shapes of the trees. It is there when the land is built.</summary>
    internal ForestView Forest { get; private set; } = null!;

    /// <summary>The trees of the rules now. After a change it is a new list.</summary>
    internal IReadOnlyList<PlantedTree> Trees => _trees;

    /// <summary>The depth of the water, negative on dry ground.</summary>
    internal float DepthAt(float x, float z) => _relief.DepthAt(x, z);

    /// <summary>The look of a tree of the rules, or null after its fall.</summary>
    internal PlantedTree? TreeOf(int id) =>
        (_treesById ??= _trees.ToDictionary(tree => tree.Id)).TryGetValue(id, out var tree) ? tree : null;

    /// <summary>A tree stands within this distance of a place.</summary>
    internal bool TreeNear(Vector2 place, float reach) => TreesNear(place, reach).Any();

    /// <summary>The trees within this distance of a place.</summary>
    internal IEnumerable<PlantedTree> TreesNear(Vector2 place, float reach)
    {
        static int At(float length) => Mathf.FloorToInt(length / 8);
        _treesByPlace ??= _trees.ToLookup(tree => (At(tree.X), At(tree.Z)));
        for (var row = At(place.Y - reach); row <= At(place.Y + reach); row++)
        {
            for (var column = At(place.X - reach); column <= At(place.X + reach); column++)
            {
                foreach (var tree in _treesByPlace[(column, row)])
                {
                    if (place.DistanceSquaredTo(new(tree.X, tree.Z)) < reach * reach)
                    {
                        yield return tree;
                    }
                }
            }
        }
    }

    /// <summary>It gives the camera to all groups of copies.</summary>
    internal DetailWatch Watch { get; }

    /// <summary>The large rocks of the land around a place: see <see cref="Outcrops.Near"/>.</summary>
    internal IEnumerable<Transform3D> RocksNear(Vector2 place, float reach) => _outcrops?.Near(place, reach) ?? [];

    /// <summary>The trunks, the rocks and the bushes in a circle, as an animal meets them.</summary>
    internal IEnumerable<(Vector2 Place, float Radius)> SolidNear(Vector2 place, float reach) =>
        _trees.Select(tree => tree.TrunkAt(0.5f)).Concat(_outcrops?.Rocks ?? []).Concat(_cover?.Solid ?? []).Where(thing => thing.Item1.DistanceTo(place) < reach + thing.Item2);

    /// <summary>Another number after each change of the bushes.</summary>
    internal int PlantChanges => _cover?.Changes ?? 0;

    /// <summary>The places with flowers in a circle, without those that a path took away.</summary>
    internal IEnumerable<Vector3> FlowersNear(Vector2 place, float reach) => _cover?.FlowersNear(place, reach).Where(flower => _trails?.HasFlowers(flower) ?? true) ?? [];

    /// <summary>A material that can use `Land/common.gdshaderinc`, because it has the pictures of the land.</summary>
    internal ShaderMaterial Paint(string shader)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(shader) };
        _textures.Give(material);
        return material;
    }

    /// <summary>A material that shows the same ground as the land: wet or dry, in a wood, or worn by feet.</summary>
    internal ShaderMaterial PaintAsGround(string shader)
    {
        var material = Paint(shader);
        Wet.Paint(material);
        _cover?.Paint(material);
        return material;
    }

    /// <summary>
    /// Makes the ground, the water and the plants, in small steps. The land must be in the scene. The plants need the
    /// buildings, so <see cref="Plant"/> ends the work.
    /// </summary>
    internal IEnumerable<WorkStep> Build()
    {
        const string part = LoadingBar.Land;
        _textures.Share();
        yield return part;
        ShaderMaterial Material(string name) => Paint($"res://Land/{name}.gdshader");
        ShaderMaterial Low(string name)
        {
            var material = Material(name);
            material.SetShaderParameter("is_low", true);
            return material;
        }
        var (ground, dug, grass) = (Material("terrain"), Material("terrain_ditch"), Material("grass"));
        yield return part;
        var water = Material("water");
        yield return part;
        var (foliage, near, changing, thinning, stone) = (Material("foliage"), Material("near_foliage"), Material("changing_foliage"), Material("thinning_foliage"), Material("stone"));
        // The things that people gather have their own materials, because only they shine for a gatherers' camp.
        ShaderMaterial Source(string name)
        {
            var material = Material(name);
            material.SetShaderParameter("is_source", true);
            return material;
        }
        var (wildLeaves, wildNear, wildStone) = (Source("foliage"), Source("near_foliage"), Source("stone"));
        yield return part;

        // These need only the land, so other threads make them at the same time.
        var shapes = Beside.Run(() => Undergrowth.Shapes(Low("foliage"), Low("changing_foliage"), Low("stone")));
        var country = Beside.Run(() => PlantedTrees.OfCountry(_relief));
        var woods = Beside.Run(async () => new ForestView(_world, _relief, Watch, foliage, near, changing, thinning, await country.ConfigureAwait(false)) { Winter = Winter });
        var terrain = Beside.Run(() => TerrainMesh.Build(_relief, ground));
        var waters = Beside.Run(() => new WaterView(_relief, water, WaterLook.Of(NewGame.MapOf(_relief.Land))));
        var wet = Beside.Run(() => new WetGround(_world, _relief, [ground, dug, grass]).Prepare());
        var trails = Beside.Run(() => new TrailView(_world, _relief.Land.Columns, _relief.Fords).Prepare());
        var rocks = Beside.Run(() => new Outcrops(_world, _relief, Watch, stone));
        var digs = Beside.Run(async () => new DugView(_world, [ground, dug], await rocks.ConfigureAwait(false)));
        var carpet = Beside.Run(() => new GrassCarpet(_relief, grass));
        var fords = Beside.Run(() => new FordStones(_relief, stone));

        AddChild(Watch);
        AddChild(new WarmUp(new MeshInstance3D { Mesh = new PlaneMesh(), MaterialOverride = dug }));
        // The flat crown of a far tree has its own form of points. The shadow of a near tree changes with the soft look.
        var (bush, flat) = (SmallMeshes.Bush(3), TreeMeshes.Make(TreeShape.Oak, TreeMeshes.Far + 1));
        MultiMeshInstance3D One(Mesh mesh, Material paint, GeometryInstance3D.ShadowCastingSetting shadow = GeometryInstance3D.ShadowCastingSetting.Off) =>
            Scatter.Make(mesh, paint, [new(Vector3.Zero, 0, Vector3.One, Colors.White)], shadow);
        AddChild(new WarmUp(
            One(bush, changing),
            One(bush, thinning),
            One(bush, changing, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly),
            One(flat, foliage),
            One(flat, changing)));
        yield return new(part, trails);
        AddChild(_trails = trails.Result);
        yield return new(part, terrain);
        var made = terrain.Result;
        AddChild(made.Ground);
        _ditches.Begin(made.Pieces, ground, dug, grass);
        yield return new(part, wet);
        AddChild(Wet = wet.Result);
        yield return new(part, waters);
        AddChild(waters.Result);
        yield return new(part, Task.WhenAll(country, shapes));
        Small = new(Watch, shapes.Result);
        _cover = new GroundCover(_relief, _kinds, _trees, country.Result, [ground, dug, grass, water], Watch, Small.Shapes, _textures.FlowWays);
        AddChild(_cover);
        yield return new(part, woods);
        var forest = Forest = woods.Result;
        forest.Changed += () =>
        {
            (_trees, _treesByPlace, _treesById) = (forest.Trees, null, null);
            _cover.Follow(_trees);
        };
        AddChild(forest);
        yield return part;
        AddChild(new Regrowth(_world, forest, Watch, foliage));
        AddChild(new WildView(_world, _relief, forest, Watch, wildLeaves, wildNear, wildStone));
        yield return new(part, rocks);
        AddChild(_outcrops = rocks.Result);
        yield return new(part, digs);
        AddChild(digs.Result);
        yield return new(part, carpet);
        AddChild(carpet.Result);
        yield return new(part, fords);
        AddChild(fords.Result);
        yield return part;
        foreach (var step in forest.Begin())
        {
            yield return step;
        }
    }

    /// <summary>
    /// Makes the small plants, and gives each plant its detail for the camera. The buildings must be there, so no flower
    /// stands in a field and then goes away.
    /// </summary>
    internal IEnumerable<WorkStep> Plant()
    {
        // Nothing else grows where people gather, so the eye finds the place at once.
        foreach (var (source, _) in _world.All<Wild>())
        {
            var at = _world.Get<Position>(source);
            var place = new Vector2(at.X / 1000f, at.Z / 1000f);
            _cover!.ClearForWater([.. ((Vector2[])[new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)]).Select(corner => place + (corner * WildView.Room))]);
        }
        return _cover!.Begin().Concat(Watch.Begin());
    }
}

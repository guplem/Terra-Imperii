using Godot;
using Terra.Game.Buildings;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Game.World;
using Terra.Play.Maps;
using Terra.Play.Water;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Water;

/// <summary>
/// Draws the canals: a strip of earth while people dig, then a ditch with banks and plants, the water in it, the furrows in
/// a field, and a bridge below each road that crosses it.
/// </summary>
internal sealed partial class CanalView : Node3D
{
    private const int TileCells = 24;

    private readonly CanalCity _city;
    private readonly LandView _land;
    private readonly Paints _paints;
    private readonly ShaderMaterial _bank;
    private readonly ShaderMaterial _water;
    private readonly ShaderMaterial _furrow;
    private readonly CanalTimes _times = new();
    private readonly Dictionary<(int, int), Tile> _tiles = [];
    private readonly Dictionary<(Cell, bool), MeshInstance3D> _bridges = [];
    private readonly HashSet<Cell> _covered = [];
    private MeshInstance3D? _furrows;
    private MeshInstance3D? _sites;
    private HashSet<Cell> _dug = [];

    // The ready canals, with the cells of the river where they open.
    private HashSet<Cell> _opened = [];

    public CanalView(SimWorld world, LandView land, Paints paints)
    {
        (_city, _land, _paints) = (new(world), land, paints);
        (_bank, _water, _furrow) = (land.PaintAsGround("res://Water/bank.gdshader"), land.Paint("res://Water/canal_water.gdshader"), land.Paint("res://Water/furrow.gdshader"));
        var look = WaterLook.Of(NewGame.MapOf(land.Ground));
        WaterView.Paint(_water, look);
        WaterView.Paint(_furrow, look);
        // The two waters share one height at the mouth, so the order of the drawing must not change with the camera.
        (_water.RenderPriority, _furrow.RenderPriority) = (1, 2);
        AddChild(new WarmUp([.. ((ShaderMaterial[])[_bank, _water, _furrow]).Select(paint => new MeshInstance3D { Mesh = new PlaneMesh(), MaterialOverride = paint })]));
    }

    public event Action<Vector2[]>? Covered;

    public override void _Process(double delta)
    {
        if (!_times.Runs)
        {
            return;
        }
        _times.Pass((float)delta);
        foreach (var paint in (ReadOnlySpan<ShaderMaterial>)[_bank, _water, _furrow])
        {
            paint.SetShaderParameter("canal_now", _times.Now);
        }
        foreach (var tile in _tiles.Values)
        {
            tile.Plants.Grow(_times.Now);
        }
    }

    public void Follow()
    {
        if (!_city.Follow())
        {
            return;
        }
        var (ready, sites) = (_city.Ready, _city.Sites);
        Dig(ready, sites, _city.Firm, _city.Roads);
        Mark(sites);
        // The leaves of a plant beside the ditch would hide the water, so the banks are free too.
        const float free = 0.8f;
        foreach (var cell in _opened.Concat(sites).Where(_covered.Add))
        {
            var (x, z) = (cell.C * 2f, cell.R * 2f);
            Covered?.Invoke([new(x - free, z - free), new(x + 2 + free, z - free), new(x + 2 + free, z + 2 + free), new(x - free, z + 2 + free)]);
        }
        _covered.RemoveWhere(cell => !_opened.Contains(cell) && !sites.Contains(cell));
    }

    private void Dig(Dictionary<Cell, Channel> ready, HashSet<Cell> sites, HashSet<Cell> firm, HashSet<Cell> roads)
    {
        var plan = new ChannelPlan { Planned = sites, Firm = firm, Since = _times.Of };
        var shape = new ChannelShape(_land.Ground, ready, plan);
        if (_times.Follow(ready, shape.OrderOf))
        {
            // The times need the order of the cells first, and then the shape needs the times.
            shape = new ChannelShape(_land.Ground, ready, plan);
        }
        _opened = [.. shape.Cells.Select(item => item.Cell)];
        var bridges = ready.Keys.Where(roads.Contains).ToHashSet();
        _land.Dig(new CanalFloor(shape, bridges) { Now = () => _times.Now, Sites = sites }, sites);
        Cross(bridges, roads, shape);

        // A cell beside the ditch belongs to one square only, so no bank is there two times.
        var tiles = shape.Cells.SelectMany(item => Patch.Around(item.Cell)).Distinct()
            .GroupBy(cell => (Mathf.FloorToInt(cell.C / (float)TileCells), Mathf.FloorToInt(cell.R / (float)TileCells))).ToDictionary(tile => tile.Key, tile => tile.ToList());
        foreach (var key in _tiles.Keys.Union(tiles.Keys).ToList())
        {
            var cells = tiles.GetValueOrDefault(key, []);
            var mark = cells.Aggregate(cells.Count, (all, cell) => HashCode.Combine(all, cell, shape.MarkOf(cell), firm.Contains(cell), roads.Contains(cell), sites.Contains(cell)));
            if (_tiles.TryGetValue(key, out var old))
            {
                if (old.Mark == mark)
                {
                    continue;
                }
                old.Node.QueueFree();
                _tiles.Remove(key);
            }
            if (cells.Count > 0)
            {
                var node = new Node3D();
                var (banks, water) = CanalMesh.Make(shape, cells, _land.HeightAt, roads, sites, _times.Now);
                node.AddChild(Flat(banks, _bank));
                node.AddChild(Flat(water, _water));
                var plants = new CanalPlants(CanalPlants.Find(shape, cells, _land.HeightAt, firm), _land.Small, _times.Now);
                node.AddChild(plants);
                AddChild(node);
                _tiles[key] = new(mark, node, plants);
            }
        }
        _furrows?.QueueFree();
        _furrows = FurrowMesh.Make(_land, shape, _city.Fields.Select(field => field.Cells), firm) is { } mesh ? Flat(mesh, _furrow) : null;
        if (_furrows is not null)
        {
            AddChild(_furrows);
        }
    }

    private static MeshInstance3D Flat(Mesh mesh, Material paint) =>
        new() { Mesh = mesh, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };

    // The road goes to its neighbors. Without one, it goes straight over the ditch.
    private void Cross(HashSet<Cell> bridges, HashSet<Cell> roads, ChannelShape shape)
    {
        var wanted = bridges.ToDictionary(cell => (cell, IsAlongX(cell)));
        foreach (var gone in _bridges.Keys.Where(key => !wanted.ContainsKey(key)).ToList())
        {
            _bridges[gone].QueueFree();
            _bridges.Remove(gone);
        }
        foreach (var key in wanted.Keys.Where(key => !_bridges.ContainsKey(key)))
        {
            var (cell, isAlongX) = key;
            var mesh = Bridge.Make(_land.HeightAt, new((cell.C * 2) + 1, (cell.R * 2) + 1), isAlongX ? Vector2.Right : Vector2.Down);
            AddChild(_bridges[key] = new MeshInstance3D { Mesh = mesh, MaterialOverride = _paints.Solid });
        }

        bool IsAlongX(Cell cell)
        {
            var ways = shape.WaysOf(cell);
            var isDitchAlongX = ways.HasFlag(Ways.East) || ways.HasFlag(Ways.West);
            var isDitchAlongZ = ways.HasFlag(Ways.North) || ways.HasFlag(Ways.South);
            return isDitchAlongX == isDitchAlongZ
                ? roads.Contains(cell with { C = cell.C + 1 }) || roads.Contains(cell with { C = cell.C - 1 })
                : isDitchAlongZ;
        }
    }

    private void Mark(HashSet<Cell> sites)
    {
        if (sites.SetEquals(_dug))
        {
            return;
        }
        _dug = sites;
        _sites?.QueueFree();
        _sites = null;
        if (sites.Count > 0)
        {
            AddChild(_sites = new MeshInstance3D
            {
                Mesh = Patch.Over(_land, sites, 4, 1.02f, 0.05f),
                MaterialOverride = _paints.Yard,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }

    private sealed record Tile(int Mark, Node3D Node, CanalPlants Plants);
}

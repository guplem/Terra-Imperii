using Godot;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Buildings;

/// <summary>
/// Draws all roads as one soft shape for each square of the map. A road that waits for its stones is a path of earth.
/// </summary>
internal sealed partial class RoadView(SimWorld world, LandView land, Paints paints) : Node3D
{
    private const int Tile = 24;
    private const float Seconds = 0.7f;
    private readonly ShaderMaterial _stone = paints.Make("res://Buildings/road.gdshader");
    private readonly Dictionary<(int, int, bool IsReady), (int Mark, MeshInstance3D Node)> _tiles = [];
    private (long, long) _seen = (-1, -1);

    public event Action<Vector2[]>? Covered;

    public void Follow()
    {
        var now = (world.Revision<Building>(), world.Revision<Site>());
        if (now == _seen)
        {
            return;
        }
        var isFirst = _seen.Item1 < 0;
        _seen = now;
        var all = world.All<Building>().Where(item => item.Component.Role == Role.Road)
            .Select(item => (Cell: new Cell(item.Component.Column, item.Component.Row), IsReady: !world.Has<Site>(item.Entity)))
            .ToHashSet();
        var roads = all.GroupBy(road => (Mathf.FloorToInt(road.Cell.C / (float)Tile), Mathf.FloorToInt(road.Cell.R / (float)Tile), road.IsReady))
            .ToDictionary(tile => tile.Key, tile => tile.Select(road => road.Cell).ToList());
        foreach (var key in _tiles.Keys.Union(roads.Keys).ToList())
        {
            var cells = roads.GetValueOrDefault(key, []);
            var near = cells.SelectMany(Patch.Around).Distinct().Where(cell => all.Contains((cell, key.IsReady))).ToList();
            var mark = near.Aggregate(cells.Count, HashCode.Combine);
            if (_tiles.TryGetValue(key, out var old))
            {
                if (old.Mark == mark)
                {
                    continue;
                }
                // The old piece lies below the new one until that one is whole.
                var gone = old.Node;
                gone.Position += Vector3.Down * 0.01f;
                gone.CreateTween().TweenCallback(Callable.From(gone.QueueFree)).SetDelay(cells.Count == 0 ? 0 : Seconds);
            }
            var node = new MeshInstance3D
            {
                Mesh = Patch.Over(land, cells, 4, key.IsReady ? 1.18f : 1.02f, key.IsReady ? 0.09f : 0.05f, whole: near),
                MaterialOverride = key.IsReady ? _stone : paints.Yard,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(node);
            if (!isFirst)
            {
                node.SetInstanceShaderParameter("shown", 0f);
                node.CreateTween().TweenMethod(Callable.From<float>(part => node.SetInstanceShaderParameter("shown", part)), 0f, 1f, Seconds);
            }
            _tiles[key] = (mark, node);
            foreach (var cell in cells)
            {
                Covered?.Invoke(GroundCover.Outline(cell));
            }
        }
    }
}

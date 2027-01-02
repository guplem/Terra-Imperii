using Godot;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Play.Roads;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Buildings;

/// <summary>
/// Draws all roads as soft lines, in one piece for each square of the map. A road that waits for its stones is a path of earth.
/// </summary>
internal sealed partial class RoadView(SimWorld world, LandView land, Paints paints) : Node3D
{
    private const int Tile = 24;
    private const float Seconds = 0.7f;
    private readonly ShaderMaterial _stone = paints.Make("res://Buildings/road.gdshader");
    private readonly Dictionary<(int, int, bool IsReady), (int Mark, MeshInstance3D Node)> _tiles = [];
    private bool _isLater;

    public event Action<Vector2[]>? Covered;

    /// <summary>The roads, with the places where the player sees them.</summary>
    public RoadCity City { get; } = new(world);

    public void Follow()
    {
        if (!City.Follow())
        {
            return;
        }
        Draw(City.Ready, true);
        Draw(City.Sites, false);
        _isLater = true;
    }

    private void Draw(HashSet<Cell> all, bool isReady)
    {
        var line = new RoadLine(City.Shape, all, isReady ? RoadLine.ReadyHalf : RoadLine.SiteHalf);
        var tiles = all.GroupBy(cell => (Mathf.FloorToInt(cell.C / (float)Tile), Mathf.FloorToInt(cell.R / (float)Tile), isReady)).ToDictionary(tile => tile.Key, tile => tile.ToList());
        foreach (var key in _tiles.Keys.Where(key => key.IsReady == isReady).Union(tiles.Keys).ToList())
        {
            var cells = tiles.GetValueOrDefault(key, []);
            // The line of a cell reaches so far that the cells around it count too, also those that wait. Else two squares meet with a step.
            var mark = (cells.Count == 0 ? [] : Near(key.Item1, key.Item2)).Where(City.Shape.Has)
                .Aggregate(cells.Count, (sum, cell) => HashCode.Combine(sum, cell, all.Contains(cell), City.Shape.IsBroad(cell), City.Shape.At(cell)));
            if (_tiles.TryGetValue(key, out var old))
            {
                if (old.Mark == mark)
                {
                    continue;
                }
                Leave(old.Node, cells.Count == 0);
                _tiles.Remove(key);
            }
            if (cells.Count == 0)
            {
                continue;
            }
            var node = new MeshInstance3D
            {
                Mesh = Patch.Over(land, cells, 4, 0, isReady ? 0.09f : 0.05f, value: (x, z) => line.Depth(new(x, z))),
                MaterialOverride = isReady ? _stone : paints.Yard,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(node);
            if (_isLater)
            {
                Fade(node, 0, 1, 0);
            }
            _tiles[key] = (mark, node);
            foreach (var strip in cells.SelectMany(line.Strips))
            {
                Covered?.Invoke([.. strip.Select(corner => new Vector2(corner.X, corner.Y))]);
            }
        }
    }

    private static IEnumerable<Cell> Near(int column, int row)
    {
        const int beside = 2;
        for (var r = (row * Tile) - beside; r < ((row + 1) * Tile) + beside; r++)
        {
            for (var c = (column * Tile) - beside; c < ((column + 1) * Tile) + beside; c++)
            {
                yield return new(c, r);
            }
        }
    }

    // The old piece lies below the new one until that one is whole. A new road can bend the end of an old one, so the rest of
    // the old piece goes away softly after that.
    private static void Leave(MeshInstance3D node, bool isLast)
    {
        node.Position += Vector3.Down * 0.01f;
        Fade(node, 1, 0, isLast ? 0 : Seconds).TweenCallback(Callable.From(node.QueueFree));
    }

    private static Tween Fade(MeshInstance3D node, float from, float to, float wait)
    {
        node.SetInstanceShaderParameter("shown", from);
        var tween = node.CreateTween();
        tween.TweenMethod(Callable.From<float>(part => node.SetInstanceShaderParameter("shown", part)), from, to, Seconds).SetDelay(wait);
        return tween;
    }
}

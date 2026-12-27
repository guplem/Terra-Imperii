using Godot;
using Terra.Game.Shell;
using Terra.Play.Pictures;

namespace Terra.Game.Land;

/// <summary>
/// Short grass around the camera. Every tile uses one mesh, and the shader puts each tuft on the ground. The tiles move
/// with the camera in whole steps, so a tuft never slides.
/// </summary>
internal sealed partial class GrassCarpet : Node3D
{
    private const float Tile = 8;
    private const int Reach = 6;
    private const int Side = (2 * Reach) + 1;
    private const int Tufts = 420;

    // The ground of a tile is at most this much higher or lower than its middle.
    private const float Slope = 6;

    /// <summary>Over this height the grass is too small to see.</summary>
    private const float Highest = 45;

    private readonly Relief _relief;
    private readonly ShaderMaterial _material;
    private readonly MeshInstance3D[] _tiles = new MeshInstance3D[Side * Side];
    private float _share = 1;
    private float _far = 1;

    public GrassCarpet(Relief relief, ShaderMaterial material)
    {
        (_relief, _material) = (relief, material);
        var mesh = Patch(1);
        for (var i = 0; i < _tiles.Length; i++)
        {
            _tiles[i] = new MeshInstance3D
            {
                Mesh = mesh,
                MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                CustomAabb = new Aabb(new(0, -4, 0), new(Tile, 9, Tile)),
            };
            AddChild(_tiles[i]);
        }
    }

    // Not in the constructor, because another thread runs it, and two threads must not change one material.
    public override void _Ready() => _material.SetShaderParameter("reach", (Reach * Tile * _far) - 1);

    public override void _Process(double delta)
    {
        var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? Vector3.Zero;
        Visible = eye.Y - _relief.HeightAt(eye.X, eye.Z) < Highest;
        if (!Visible)
        {
            return;
        }
        Follow(Picture.Details);
        var (column, row) = (Mathf.FloorToInt(eye.X / Tile), Mathf.FloorToInt(eye.Z / Tile));
        for (var i = 0; i < _tiles.Length; i++)
        {
            // Each tile keeps its place while it is in reach. Then it jumps to the other side.
            var c = column - Reach + Mathf.PosMod((i % Side) - column, Side);
            var r = row - Reach + Mathf.PosMod((i / Side) - row, Side);
            var (x, z) = (c * Tile, r * Tile);
            var ground = _relief.HeightAt(x + (Tile / 2), z + (Tile / 2));
            _tiles[i].Visible = IsNear(eye - new Vector3(x, ground, z));
            if (_tiles[i].Position.X != x || _tiles[i].Position.Z != z || _tiles[i].Position.Y == 0)
            {
                _tiles[i].Position = new(x, ground, z);
            }
        }
    }

    // The shader makes a tuft smaller with the distance. It is gone at the reach, so a tile past it would only cost time.
    private bool IsNear(Vector3 eye)
    {
        var aside = new Vector3(Past(eye.X, 0, Tile), Past(eye.Y, -Slope, Slope), Past(eye.Z, 0, Tile));
        return aside.Length() < (Reach * Tile * _far) - 1;
        static float Past(float at, float low, float high) => Mathf.Max(0, Mathf.Max(low - at, at - high));
    }

    // The quality of the picture can change at each moment.
    private void Follow(PictureDetails details)
    {
        if (_far != details.PlantReach)
        {
            _far = details.PlantReach;
            _material.SetShaderParameter("reach", (Reach * Tile * _far) - 1);
        }
        if (_share != details.Grass)
        {
            _share = details.Grass;
            var mesh = Patch(_share);
            foreach (var tile in _tiles)
            {
                tile.Mesh = mesh;
            }
        }
    }

    // The first UV pair is the root of the tuft, and the alpha of the color is a random number for it.
    private static ArrayMesh Patch(float share)
    {
        List<Vector3> points = [];
        List<Vector2> roots = [];
        List<Color> colors = [];
        for (var i = 0; i < Tufts * share; i++)
        {
            // Steps of the golden ratio in two directions cover a square with no groups and no holes, also with a part of the tufts.
            var root = new Vector2(Mathf.PosMod(i * 0.754878f, 1), Mathf.PosMod(i * 0.569840f, 1)) * Tile;
            var any = SoftNoise.Hash(i, 0, 220);
            for (var blade = 0; blade < 4; blade++)
            {
                var turn = (blade * 1.7f) + (any * 6);
                var way = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                var side = new Vector3(-way.Z, 0, way.X) * 0.035f;
                var foot = way * 0.05f;
                var tall = 0.16f + (SoftNoise.Hash(i, blade, 221) * 0.18f);
                var tip = (way * (0.10f + (0.1f * SoftNoise.Hash(i, blade, 222)))) + new Vector3(0, tall, 0);
                points.AddRange([foot - side, foot + side, tip]);
                roots.AddRange([root, root, root]);
                var low = new Color(0, 0, 0, any);
                colors.AddRange([low, low, new Color(1, 0, 0, any)]);
            }
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = roots.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}

using Godot;
using Terra.Game.Land;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Borders;

/// <summary>
/// The borders of the cities, as soft lines on the ground. They are clear while the player holds a building or looks at
/// the relation, and faint from far. Else the ground stays calm.
/// </summary>
internal sealed partial class BorderView(PlayState play, LandView land) : Node3D
{
    private static readonly Color Ours = new("e2673c");

    private const int Reach = 4;
    private const float Faint = 0.38f;
    private const float FaintFrom = 110;
    private const float FaintFull = 190;
    private const float SecondsToShow = 0.4f;

    private readonly Territory _territory = new();
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://Borders/border.gdshader") };
    private readonly List<MeshInstance3D> _lines = [];
    private long _seen = -1;
    private float _strength;

    public BorderView()
        : this(null!, null!)
    {
    }

    public override void _Process(double delta)
    {
        var goal = Goal();
        _strength = Mathf.MoveToward(_strength, goal, (float)delta / SecondsToShow);
        Visible = _strength > 0.01f;
        if (!Visible)
        {
            return;
        }
        var now = play.World.Revision<Building>();
        if (now != _seen)
        {
            _seen = now;
            Draw();
        }
        foreach (var line in _lines)
        {
            line.SetInstanceShaderParameter("strength", _strength);
        }
    }

    // With no neighbor, a border has no meaning.
    private float Goal()
    {
        if (play.Mode == Mode.Leading || play.Neighbor is null)
        {
            return 0;
        }
        if (play.Mode == Mode.Placing || play.IsRelationOpen || play.Selection.Items.Any(play.World.IsOfNeighbor))
        {
            return 1;
        }
        var far = GetViewport().GetCamera3D().GlobalPosition.DistanceTo(new(play.Camera.Target.X, land.SurfaceAt(play.Camera.Target.X, play.Camera.Target.Y), play.Camera.Target.Y));
        return Faint * Mathf.SmoothStep(FaintFrom, FaintFull, far);
    }

    private void Draw()
    {
        foreach (var line in _lines)
        {
            line.QueueFree();
        }
        _lines.Clear();
        foreach (var city in Ownership.Cities(play.World))
        {
            var mesh = Line(BorderLines.Of(cell => _territory.At(play.World, cell) == city, Area(city)));
            var line = new MeshInstance3D { Mesh = mesh, MaterialOverride = _paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 20 };
            line.SetInstanceShaderParameter("tint", city == Ownership.FirstCity ? Ours : new Color(CityFlag.Of(play.World, city).Border));
            _lines.Add(line);
            AddChild(line);
        }
    }

    // Only the cells near a building can belong to its city.
    private HashSet<Cell> Area(int city)
    {
        HashSet<Cell> cells = [];
        foreach (var (_, building) in Ownership.All<Building>(play.World, city))
        {
            var (middle, radius) = (Cell.Of(building.Middle), Territory.Radius(building.Role));
            for (var r = -radius; r <= radius; r++)
            {
                for (var c = -radius; c <= radius; c++)
                {
                    cells.Add(new(middle.C + c, middle.R + r));
                }
            }
        }
        return cells;
    }

    private ArrayMesh Line(IReadOnlyList<Vector2[]> loops)
    {
        const float cell = SimLand.CellSize / 1000f;
        List<Vector3> places = [];
        List<Vector3> inward = [];
        List<Vector2> parts = [];
        List<int> faces = [];
        foreach (var loop in loops)
        {
            var first = places.Count;
            for (var i = 0; i < loop.Length; i++)
            {
                // The direction of a longer piece. The strip is wide, so a short turn would fold it.
                var along = (loop[(i + Reach) % loop.Length] - loop[(i + loop.Length - Reach) % loop.Length]).Normalized();
                var at = loop[i] * cell;
                var place = new Vector3(at.X, land.SurfaceAt(at.X, at.Y), at.Y);
                places.AddRange([place, place]);
                // The land of the city is on the right side of the way.
                inward.AddRange([new(-along.Y, 0, along.X), new(-along.Y, 0, along.X)]);
                parts.AddRange([new(0, 0), new(1, 0)]);
                var (a, b) = (first + (2 * i), first + (2 * ((i + 1) % loop.Length)));
                faces.AddRange([a, b, a + 1, b, b + 1, a + 1]);
            }
        }
        var mesh = new ArrayMesh();
        if (faces.Count == 0)
        {
            return mesh;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = places.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = inward.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = parts.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = faces.ToArray();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}

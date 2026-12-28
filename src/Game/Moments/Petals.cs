using Godot;
using Terra.Game.Land;
using Terra.Game.World;

namespace Terra.Game.Moments;

/// <summary>
/// Petals that fall over a small feast. They sway on the way down, lie on the ground for a moment and go away. There is
/// one feast at a time.
/// </summary>
internal sealed partial class Petals(LandView land) : MultiMeshInstance3D
{
    private const int Most = 260;
    private const float Around = 9;
    private const float Falls = 1.5f;
    private const float Lies = 4;
    private static readonly Color[] Colors = [new("e8607a"), new("f7d9dc"), new("f2b84b"), new("fbf3e4")];

    private readonly Petal[] _petals = new Petal[Most];
    private readonly RandomNumberGenerator _random = new();
    private float _age;

    public Petals()
        : this(null!)
    {
    }

    public override void _Ready()
    {
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = Shape(),
            InstanceCount = Most,
        };
        MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000);
        for (var i = 0; i < Most; i++)
        {
            Multimesh.SetInstanceTransform(i, new(Basis.FromScale(Vector3.Zero), Vector3.Zero));
        }
    }

    // One petal: narrow where it grew, round at its end, and hollow like a small spoon.
    private static ArrayMesh Shape()
    {
        const float Length = 0.26f;
        const float Width = 0.17f;
        const int Corners = 10;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (var i = 0; i < Corners; i++)
        {
            tool.AddVertex(Vector3.Zero);
            tool.AddVertex(Edge(i));
            tool.AddVertex(Edge(i + 1));
        }
        tool.GenerateNormals();
        return tool.Commit();

        static Vector3 Edge(int corner)
        {
            var (sin, cos) = Mathf.SinCos(corner * Mathf.Tau / Corners);
            return new(cos * Length / 2, 0.025f + (0.02f * cos * cos), sin * Width / 2 * (1 + (0.45f * cos)));
        }
    }

    /// <summary>The petals fall around this place, from above the roof.</summary>
    public void Fall(Vector2 place)
    {
        var floor = land.SurfaceAt(place.X, place.Y);
        for (var i = 0; i < Most; i++)
        {
            var way = Vector2.FromAngle(_random.RandfRange(0, Mathf.Tau)) * (Mathf.Sqrt(_random.Randf()) * Around);
            var at = place + way;
            _petals[i] = new(new(at.X, floor + _random.RandfRange(9, 20), at.Y), land.SurfaceAt(at.X, at.Y) + 0.03f, _random.RandfRange(0, 9), _random.RandfRange(0.7f, 1.3f));
            Multimesh.SetInstanceColor(i, Colors[i % Colors.Length]);
        }
        (_age, Visible) = (0, true);
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }
        _age += (float)delta;
        var some = false;
        for (var i = 0; i < Most; i++)
        {
            var petal = _petals[i];
            if (petal.Size == 0)
            {
                continue;
            }
            var lands = (petal.From.Y - petal.Floor) / Falls;
            var air = Mathf.Min(_age, lands);
            var size = petal.Size * Mathf.Clamp(_age * 2, 0, 1) * Mathf.Clamp(lands + Lies - _age, 0, 1);
            var sway = new Vector3(Mathf.Sin((air * 1.7f) + petal.Turn), 0, Mathf.Cos((air * 1.3f) + petal.Turn)) * 0.7f;
            // Near the ground it turns flat.
            var tumble = Mathf.Clamp(lands - _age, 0, 1);
            var turn = Basis.FromEuler(new(Mathf.Sin((air * 2.3f) + petal.Turn) * 0.9f * tumble, petal.Turn + air, Mathf.Cos(air * 2.9f) * 0.9f * tumble));
            Multimesh.SetInstanceTransform(i, new(turn.Scaled(Vector3.One * size), new Vector3(petal.From.X, petal.From.Y - (air * Falls), petal.From.Z) + sway));
            some |= _age < lands + Lies;
        }

        // The card prepares the material in the first pictures, not at the first feast.
        Visible = some || WarmUp.IsOn;
    }

    private readonly record struct Petal(Vector3 From, float Floor, float Turn, float Size);
}

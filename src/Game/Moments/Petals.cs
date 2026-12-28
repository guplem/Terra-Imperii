using Godot;
using Terra.Game.Land;
using Terra.Game.World;

namespace Terra.Game.Moments;

/// <summary>
/// Petals over a small feast. People throw them up, some after the others. They sway on the way down, lie on the ground for
/// a moment and go away. There is one feast at a time.
/// </summary>
internal sealed partial class Petals(LandView land) : MultiMeshInstance3D
{
    private const int Most = 260;
    private const float Falls = 0.75f;
    private const float Lies = 3;

    // Seconds: how long the people throw, how long a petal rises, and how long it comes and goes.
    private const float Throws = 14;
    private const float Rises = 1.4f;
    private const float Fades = 1.2f;
    private static readonly Color[] Colors = [new("e9a13b"), new("d9643f"), new("e27a4a"), new("f0c060")];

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
        // The blue light of the dusk makes a warm petal violet, so each one has a little light of its own.
        MaterialOverride = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
            Roughness = 1,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            EmissionEnabled = true,
            Emission = new("c8682e"),
            EmissionEnergyMultiplier = 0.3f,
        };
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
        const float Length = 0.115f;
        const float Width = 0.075f;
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
            return new(cos * Length / 2, 0.01f + (0.012f * cos * cos), sin * Width / 2 * (1 + (0.45f * cos)));
        }
    }

    /// <summary>People around this place throw petals, for as long as they cheer.</summary>
    /// <param name="place">The middle, in metres.</param>
    /// <param name="around">How far from the middle the petals fall.</param>
    public void Fall(Vector2 place, float around = 6)
    {
        for (var i = 0; i < Most; i++)
        {
            var way = Vector2.FromAngle(_random.RandfRange(0, Mathf.Tau)) * (Mathf.Sqrt(_random.Randf()) * around);
            var at = place + way;
            var floor = land.SurfaceAt(at.X, at.Y) + 0.03f;
            _petals[i] = new(new(at.X, floor + _random.RandfRange(2.4f, 4.2f), at.Y), floor, _random.RandfRange(0, 9), _random.RandfRange(0.7f, 1.25f), _random.RandfRange(0, Throws));
            Multimesh.SetInstanceColor(i, Colors[i % Colors.Length].Lightened(_random.RandfRange(0, 0.15f)));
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
            // It leaves the hands at the height of a head, slows down at the top and comes down.
            var age = _age - petal.Starts;
            var lands = Rises + ((petal.From.Y - petal.Floor) / Falls);
            some |= age < lands + Lies;
            var air = Mathf.Clamp(age, 0, lands);
            var up = 1 - Mathf.Clamp(air / Rises, 0, 1);
            var hands = petal.Floor + 1.7f;
            var high = petal.From.Y - ((petal.From.Y - hands) * up * up) - (Mathf.Max(air - Rises, 0) * Falls);
            var size = petal.Size * Mathf.Clamp(age / 0.3f, 0, 1) * Mathf.Clamp((lands + Lies - age) / Fades, 0, 1);
            var sway = new Vector3(Mathf.Sin((air * 1.7f) + petal.Turn), 0, Mathf.Cos((air * 1.3f) + petal.Turn)) * 0.35f * (1 - up);
            // Near the ground it turns flat.
            var tumble = Mathf.Clamp(lands - age, 0, 1);
            var turn = Basis.FromEuler(new(Mathf.Sin((air * 2.3f) + petal.Turn) * 0.9f * tumble, petal.Turn + air, Mathf.Cos(air * 2.9f) * 0.9f * tumble));
            Multimesh.SetInstanceTransform(i, new(turn.Scaled(Vector3.One * size), new Vector3(petal.From.X, high, petal.From.Z) + sway));
        }

        // The card prepares the material in the first pictures, not at the first feast.
        Visible = some || WarmUp.IsOn;
    }

    private readonly record struct Petal(Vector3 From, float Floor, float Turn, float Size, float Starts);
}

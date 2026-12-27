using Godot;
using Terra.Game.Land;
using Terra.Game.World;

namespace Terra.Game.Life;

/// <summary>
/// Many small things in the air around the player: butterflies, fireflies, leaves and snow. The code chooses a home for
/// each one, and the shader moves it around that home. When a home is too far away, the thing gets a new one.
/// </summary>
internal sealed partial class Drifters : MultiMeshInstance3D
{
    private const int LooksPerFrame = 12;
    private readonly Surroundings _around;
    private readonly Func<Vector3?> _home;
    private readonly Func<float> _strength;
    private readonly float _reach;
    private readonly Vector2[] _homes;
    private readonly ShaderMaterial _paint;
    private int _next;

    /// <param name="around">What the animals know.</param>
    /// <param name="kind">The name of the movement in the shader file.</param>
    /// <param name="mesh">The shape of one.</param>
    /// <param name="count">The number of them.</param>
    /// <param name="reach">The longest distance from the player.</param>
    /// <param name="strength">The share of them that shows now, from 0 to 1.</param>
    /// <param name="home">Finds a home, or null when there is none.</param>
    public Drifters(Surroundings around, string kind, Mesh mesh, int count, float reach, Func<float> strength, Func<Vector3?> home)
    {
        (_around, _home, _strength, _reach) = (around, home, strength, reach);
        _homes = new Vector2[count];
        Array.Fill(_homes, Vector2.One * -1e6f);
        _paint = around.Land.Paint($"res://Life/{kind}.gdshader");
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = mesh,
            InstanceCount = count,
        };
        for (var i = 0; i < count; i++)
        {
            Multimesh.SetInstanceTransform(i, new(Basis.Identity, new(0, -100, 0)));
            Multimesh.SetInstanceCustomData(i, new(around.Any(0, 1), around.Any(0, 1), around.Any(0, 1), (i + 0.5f) / count));
        }
        MaterialOverride = _paint;
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -3000, Vector3.One * 6000);
    }

    /// <summary>A small square that the shader turns to the camera.</summary>
    public static Mesh Dot => new QuadMesh { Size = Vector2.One };

    /// <summary>A leaf that is bent in the middle.</summary>
    public static Mesh Leaf()
    {
        var sculpt = new Sculpt();
        var (a, b) = (sculpt.Add(new(0, 0, -0.13f), Vector3.Up, Colors.White), sculpt.Add(new(0, 0, 0.13f), Vector3.Up, Colors.White));
        sculpt.Face(a, b, sculpt.Add(new(0.08f, 0.03f, 0), Vector3.Up, Colors.White));
        sculpt.Face(a, b, sculpt.Add(new(-0.08f, 0.03f, 0), Vector3.Up, Colors.White));
        return sculpt.Build();
    }

    public static Mesh Butterfly()
    {
        var sculpt = new Sculpt();
        for (var side = -1; side <= 1; side += 2)
        {
            Vector3[] points = [new(0, 0, -0.03f), new(0, 0, 0.04f), new(0.10f, 0, -0.09f), new(0.11f, 0, 0.01f), new(0.07f, 0, 0.08f)];
            var places = points.Select((point, i) =>
                sculpt.Add(point * new Vector3(side, 1, 1), Vector3.Up, i < 2 ? new Color(0.35f, 0.28f, 0.25f) : Colors.White, point.X / 0.11f, 1)).ToArray();
            sculpt.Face(places[0], places[3], places[2]);
            sculpt.Face(places[0], places[1], places[3]);
            sculpt.Face(places[1], places[4], places[3]);
        }
        return sculpt.Build();
    }

    public override void _Process(double delta)
    {
        var strength = _strength();
        Visible = strength > 0.001f || WarmUp.IsOn;
        if (!Visible)
        {
            return;
        }
        _paint.SetShaderParameter("strength", strength);
        for (var i = 0; i < LooksPerFrame; i++)
        {
            _next = (_next + 1) % _homes.Length;
            if (_homes[_next].DistanceTo(_around.Focus) > _reach && _home() is { } home)
            {
                _homes[_next] = Surroundings.Flat(home);
                Multimesh.SetInstanceTransform(_next, new(Basis.Identity, home));
            }
        }
    }
}

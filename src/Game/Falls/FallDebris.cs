using Godot;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.World;

namespace Terra.Game.Falls;

/// <summary>The leaves that a tree loses in its fall, and the dust that comes from the ground. In winter the dust is snow.</summary>
internal sealed partial class FallDebris : Node3D
{
    private const int MostLeaves = 260;
    private const int MostClouds = 60;
    private const float Slow = 1.1f;

    private readonly Leaf[] _leaves = new Leaf[MostLeaves];
    private readonly Cloud[] _clouds = new Cloud[MostClouds];
    private readonly RandomNumberGenerator _random = new();
    private readonly MultiMeshInstance3D _foliage;
    private readonly MultiMeshInstance3D _dust;
    private int _nextLeaf;
    private int _nextCloud;

    public FallDebris()
    {
        var clear = new Transform3D(Basis.FromScale(Vector3.Zero), Vector3.Zero);
        MultiMeshInstance3D Many(Mesh mesh, Material paint, int count, bool isDust)
        {
            var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = !isDust, UseCustomData = isDust, Mesh = mesh, InstanceCount = count };
            for (var i = 0; i < count; i++)
            {
                many.SetInstanceTransform(i, clear);
            }
            var shown = new MultiMeshInstance3D
            {
                Multimesh = many,
                MaterialOverride = paint,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000),
            };
            AddChild(shown);
            return shown;
        }
        _foliage = Many(
            Drifters.Leaf(),
            new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1, CullMode = BaseMaterial3D.CullModeEnum.Disabled },
            MostLeaves,
            false);
        _dust = Many(new QuadMesh { Size = Vector2.One }, new ShaderMaterial { Shader = GD.Load<Shader>("res://Falls/dust.gdshader") }, MostClouds, true);
    }

    /// <summary>One leaf leaves the tree.</summary>
    public void Drop(Vector3 from, Vector3 speed, float ground, Color color)
    {
        _leaves[_nextLeaf] = new(from, speed, ground + 0.03f, _random.RandfRange(0.45f, 1), _random.RandfRange(0, 9), _random.RandfRange(2.5f, 5), 0.001f);
        _foliage.Multimesh.SetInstanceColor(_nextLeaf, color.Lightened(_random.RandfRange(-0.12f, 0.18f)));
        _nextLeaf = (_nextLeaf + 1) % MostLeaves;
        _foliage.Visible = true;
    }

    /// <summary>One cloud of dust goes over the ground.</summary>
    /// <param name="from">Its place.</param>
    /// <param name="speed">Its way in the first moment. The air stops it.</param>
    /// <param name="size">Its size in metres.</param>
    /// <param name="power">From 0, not visible, to 1.</param>
    /// <param name="life">The longest time that somebody sees it, in seconds.</param>
    public void Puff(Vector3 from, Vector3 speed, float size, float power, float life = 2)
    {
        _clouds[_nextCloud] = new(from, speed, size, power, _random.RandfRange(0, 6), _random.RandfRange(0.55f, 1) * life, 0.001f);
        _nextCloud = (_nextCloud + 1) % MostClouds;
        _dust.Visible = true;
    }

    /// <summary>Moves everything by a time in seconds.</summary>
    public void Move(float step)
    {
        // The card prepares the materials in the first pictures, not at the first fall.
        var isEarly = WarmUp.IsOn;
        _foliage.Visible = (_foliage.Visible && MoveLeaves(step)) || isEarly;
        _dust.Visible = (_dust.Visible && MoveClouds(step)) || isEarly;
    }

    private bool MoveLeaves(float step)
    {
        var some = false;
        for (var i = 0; i < MostLeaves; i++)
        {
            var leaf = _leaves[i];
            if (leaf.Age <= 0)
            {
                continue;
            }
            some = true;
            var age = leaf.Age + step;
            var isDown = leaf.Place.Y <= leaf.Floor;
            var speed = isDown ? Vector3.Zero : leaf.Speed.Lerp(Vector3.Down * Slow, 1 - Mathf.Exp(-2.6f * step));
            var sway = isDown ? Vector3.Zero : new Vector3(Mathf.Sin((age * 3.1f) + leaf.Turn), 0, Mathf.Cos((age * 2.6f) + leaf.Turn)) * 0.5f;
            var place = leaf.Place + ((speed + sway) * step);
            place.Y = Mathf.Max(place.Y, leaf.Floor);
            var isOver = age >= leaf.Life;
            var size = isOver ? 0 : leaf.Size * Mathf.Min(1, Mathf.Min(age * 8, (leaf.Life - age) * 2));
            var turn = isDown ? new Vector3(0, leaf.Turn, 0) : new Vector3(Mathf.Sin((age * 4) + leaf.Turn) * 1.2f, leaf.Turn + (age * 2), Mathf.Cos(age * 3.3f) * 0.9f);
            _foliage.Multimesh.SetInstanceTransform(i, new(Basis.FromEuler(turn).Scaled(Vector3.One * size), place));
            _leaves[i] = leaf with { Place = place, Speed = speed, Age = isOver ? 0 : age };
        }
        return some;
    }

    private bool MoveClouds(float step)
    {
        var some = false;
        for (var i = 0; i < MostClouds; i++)
        {
            var cloud = _clouds[i];
            if (cloud.Age <= 0)
            {
                continue;
            }
            some = true;
            var age = cloud.Age + step;
            var part = Mathf.Min(age / cloud.Life, 1);
            var speed = cloud.Speed * Mathf.Exp(-2.2f * step);
            var place = cloud.Place + (speed * step) + (Vector3.Up * 0.16f * step);
            var power = cloud.Power * Mathf.SmoothStep(0, 0.12f, part) * Mathf.Pow(1 - part, 1.5f);
            _dust.Multimesh.SetInstanceTransform(i, new(Basis.Identity, place));
            _dust.Multimesh.SetInstanceCustomData(i, new(power, cloud.Turn + (part * 0.8f), cloud.Size * Mathf.Lerp(0.5f, 1.5f, Mathf.Sqrt(part)), 0));
            _clouds[i] = cloud with { Place = place, Speed = speed, Age = part >= 1 ? 0 : age };
        }
        return some;
    }

    private readonly record struct Leaf(Vector3 Place, Vector3 Speed, float Floor, float Size, float Turn, float Life, float Age);

    private readonly record struct Cloud(Vector3 Place, Vector3 Speed, float Size, float Power, float Turn, float Life, float Age);
}

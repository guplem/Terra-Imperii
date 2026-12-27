using Godot;
using Terra.Game.Land;
using Terra.Play.Time;
using Terra.Sim.Combat;
using Terra.Sim.Core;

namespace Terra.Game.Play;

/// <summary>The stones of the slings on their way.</summary>
internal sealed partial class Stones(GameClock clock, LandView land) : MultiMeshInstance3D
{
    private const int Most = 64;

    /// <summary>In metres: the height of the hand over the head, and of the breast where it meets somebody.</summary>
    private const float From = 1.9f;
    private const float To = 1.1f;
    private const float Way = 30_000;

    public Stones()
        : this(null!, null!)
    {
    }

    public override void _Ready()
    {
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            // Larger than a real one, or nobody would see it.
            Mesh = new SphereMesh { Radius = 0.055f, Height = 0.1f, RadialSegments = 8, Rings = 4 },
            InstanceCount = Most,
            VisibleInstanceCount = 0,
        };
        MaterialOverride = new StandardMaterial3D { AlbedoColor = new("8f887c"), Roughness = 1 };
        CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000);
    }

    public override void _Process(double delta)
    {
        var count = 0;
        foreach (var (stone, shot) in clock.Shown.All<Shot>().Take(Most))
        {
            var now = clock.Shown.Get<Position>(stone);
            var before = clock.Before.TryGet<Position>(stone, out var old) ? old : now;
            var place = new Vector2(before.X, before.Z).Lerp(new(now.X, now.Z), clock.Blend) / 1000;
            var high = Mathf.Lerp(To, From, Mathf.Clamp(shot.Left / Way, 0, 1));
            Multimesh.SetInstanceTransform(count++, new(Basis.Identity, new(place.X, land.FloorAt(place.X, place.Y) + high, place.Y)));
        }
        Multimesh.VisibleInstanceCount = count;
    }
}

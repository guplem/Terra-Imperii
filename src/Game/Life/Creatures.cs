using Godot;

namespace Terra.Game.Life;

/// <summary>What an animal does now: the four numbers of `bird.gdshader` or `swimmer.gdshader`.</summary>
internal readonly record struct Pose(float Beat, float Strength, float Third = 0, float Fourth = 0);

/// <summary>Birds, fish or dolphins of one kind. One draw call shows all of them.</summary>
internal sealed partial class Creatures : MultiMeshInstance3D
{
    // Only the animals that have a shadow now, so far ones cost nothing.
    private readonly MultiMesh? _shadows;
    private int _cast;

    public Creatures(Material paint, Mesh mesh, int count, Material? shadow = null)
    {
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = mesh,
            InstanceCount = count,
        };
        MaterialOverride = paint;
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -3000, Vector3.One * 6000);
        if (shadow is not null)
        {
            // The same animals again, only for the sun.
            _shadows = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseCustomData = true,
                Mesh = mesh,
                InstanceCount = count,
                VisibleInstanceCount = 0,
            };
            AddChild(new MultiMeshInstance3D { Multimesh = _shadows, MaterialOverride = shadow, CastShadow = ShadowCastingSetting.ShadowsOnly, CustomAabb = CustomAabb });
        }
        for (var i = 0; i < count; i++)
        {
            Hide(i);
        }
    }

    /// <summary>Shows one animal that looks along `way`.</summary>
    public void Set(int index, Vector3 place, Vector3 way, float size, Pose pose, float roll = 0, bool hasShadow = false)
    {
        var up = Mathf.Abs(way.Normalized().Y) > 0.98f ? Vector3.Right : Vector3.Up;
        var basis = Basis.LookingAt(way.LengthSquared() < 1e-6f ? Vector3.Forward : way, up) * new Basis(Vector3.Back, roll);
        var (at, now) = (new Transform3D(basis.Scaled(Vector3.One * size), place), new Color(pose.Beat, pose.Strength, pose.Third, pose.Fourth));
        Multimesh.SetInstanceTransform(index, at);
        Multimesh.SetInstanceCustomData(index, now);
        if (hasShadow && _shadows is not null)
        {
            _shadows.SetInstanceTransform(_cast, at);
            _shadows.SetInstanceCustomData(_cast++, now);
        }
    }

    /// <summary>Call it after all animals of a picture have their place: the shadows are complete.</summary>
    public void EndShadows()
    {
        if (_shadows is not null)
        {
            (_shadows.VisibleInstanceCount, _cast) = (_cast, 0);
        }
    }

    public void Hide(int index) => Multimesh.SetInstanceTransform(index, new(Basis.FromScale(Vector3.One * 1e-4f), new(0, -50, 0)));
}

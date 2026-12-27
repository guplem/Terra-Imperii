using Godot;
using Terra.Game.Land;

namespace Terra.Game.Falls;

/// <summary>The room of the leaves of a tree of the normal size.</summary>
/// <param name="Low">The height of the lowest leaf.</param>
/// <param name="High">The height of the highest leaf.</param>
/// <param name="Wide">The longest way from the trunk to a leaf.</param>
/// <param name="Rise">How much the trunk points up when it lies on its crown, in radians.</param>
internal sealed record CrownForm(float Low, float High, float Wide, float Rise)
{
    // The branches below the trunk bend and break, so the crown is only this part of its width there.
    private const float Pressed = 0.4f;
    private const float MostRise = 0.28f;

    /// <summary>Reads it from the points of a tree. It takes a moment, so read it before the first fall.</summary>
    public static CrownForm Of(TreeShape shape)
    {
        var sculpt = TreeMeshes.Shape(shape, 3);
        var leaves = sculpt.Points.Where((_, i) => sculpt.Colors[i].A > 0.5f).ToArray();
        static float Aside(Vector3 point) => new Vector2(point.X, point.Z).Length();
        var rise = leaves.Where(point => point.Y > StumpMeshes.Cut + 1)
            .Max(point => ((Aside(point) * Pressed) - StumpMeshes.Cut) / (point.Y - StumpMeshes.Cut));
        return new(leaves.Min(point => point.Y), leaves.Max(point => point.Y), leaves.Max(Aside), Mathf.Clamp(rise, 0.02f, MostRise));
    }
}

using System.Numerics;

namespace Terra.Play.Details;

/// <summary>The space that the camera shows now, and the larger spaces with everything that throws a shadow into it.</summary>
public sealed class ViewSpace
{
    private readonly Vector4[] _picture;
    private readonly Vector4[] _shadows;
    private readonly Vector4[] _both;

    /// <param name="picture">The sides of the picture: a direction that looks out of it, and its distance from the zero point.</param>
    /// <param name="shaded">More sides of the space where a shadow can be seen, such as the lowest ground.</param>
    /// <param name="toLight">The direction from the ground to the sun or the moon.</param>
    public ViewSpace(Vector4[] picture, Vector4[] shaded, Vector3 toLight) =>
        (_picture, _shadows, _both) = (picture, ToLight([.. picture, .. shaded], toLight), ToLight(picture, toLight));

    /// <summary>For a thing that throws no shadow.</summary>
    public ReadOnlySpan<Vector4> Picture => _picture;

    /// <summary>For a thing that is only a shadow. A thing far away is not in it, because no shadow is there.</summary>
    public ReadOnlySpan<Vector4> Shadows => _shadows;

    /// <summary>For a thing that the eye sees and that also throws its shadow.</summary>
    public ReadOnlySpan<Vector4> Both => _both;

    // A space goes on to the light, so the sides that look to the light go away. Each of them leaves its edges with the
    // other sides. From there, a new side goes along the light. It is the mix of both that does not face the light.
    private static Vector4[] ToLight(Vector4[] sides, Vector3 toLight)
    {
        float Facing(Vector4 side) => Vector3.Dot(new(side.X, side.Y, side.Z), toLight);
        var lit = sides.Where(side => Facing(side) > 0).ToArray();
        var kept = sides.Where(side => Facing(side) <= 0).ToArray();
        return
        [
            .. kept,
            .. lit.SelectMany(one => kept.Select(other => (one * -Facing(other)) + (other * Facing(one))))
                .Select(side => (Side: side, Length: new Vector3(side.X, side.Y, side.Z).Length()))
                .Where(item => item.Length > 1e-4f).Select(item => item.Side / item.Length),
        ];
    }
}

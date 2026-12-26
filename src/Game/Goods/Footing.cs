using Godot;

namespace Terra.Game.Goods;

/// <summary>
/// The ground below a block of goods. The block leans with the land as one piece. With an own height for each unit, a
/// stack would come apart on a hill.
/// </summary>
internal static class Footing
{
    /// <summary>The bare earth around a house lies this high over the land.</summary>
    public const float Skin = 0.025f;

    private const float MostSunk = 0.15f;

    /// <summary>From the space of a stack on flat ground to the land.</summary>
    /// <param name="stack">The place of the stack. Its height does not count.</param>
    /// <param name="middle">The middle of the block in the stack.</param>
    /// <param name="half">Half of the ground below the block.</param>
    /// <param name="height">The height of the land at a place.</param>
    public static Transform3D Under(Transform3D stack, Vector3 middle, Vector2 half, Func<float, float, float> height)
    {
        float High(float x, float z)
        {
            var place = stack * (middle + new Vector3(x * half.X, 0, z * half.Y));
            return height(place.X, place.Z);
        }
        var east = (High(1, -1) + High(1, 1) - High(-1, -1) - High(-1, 1)) / 4;
        var south = (High(-1, 1) + High(1, 1) - High(-1, -1) - High(1, -1)) / 4;
        var average = (High(-1, -1) + High(1, -1) + High(-1, 1) + High(1, 1)) / 4;

        // Where the land is hollow, the block goes down until no corner is in the air.
        var sunk = 0f;
        for (var i = 0; i < 9; i++)
        {
            var (x, z) = ((i % 3) - 1, (i / 3) - 1);
            sunk = Mathf.Max(sunk, average + (east * x) + (south * z) - High(x, z));
        }
        var along = new Vector3(half.X, east, 0).Normalized();
        var up = new Vector3(0, south, half.Y).Cross(new Vector3(half.X, east, 0)).Normalized();
        var lean = new Basis(along, up, along.Cross(up));
        var center = stack * middle;
        var foot = new Transform3D(stack.Basis * lean, center with { Y = average - Mathf.Min(sunk, MostSunk) + Skin });
        return foot * new Transform3D(Basis.Identity, -middle);
    }
}

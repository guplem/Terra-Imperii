using Godot;

namespace Terra.Game.Interface;

/// <summary>What stands in the place of a photo until it comes.</summary>
internal enum SignShape : byte
{
    Person,
    Building,
    Good,

    /// <summary>A piece of a road or of a canal, or a grave.</summary>
    Ground,
}

/// <summary>The soft gray form of a thing, until its photo comes. An empty box would look broken.</summary>
internal static class PhotoSign
{
    private const int Pixels = PhotoRoom.Pixels;
    private const float Strength = 0.25f;

    /// <summary>A new picture. It has the smaller copies for a small button.</summary>
    public static Image Of(SignShape shape)
    {
        // The engine takes all the pixels in one call. One call for each pixel would stop the game.
        var bytes = new byte[Pixels * Pixels * 4];
        for (var y = 0; y < Pixels; y++)
        {
            for (var x = 0; x < Pixels; x++)
            {
                // From -0.5 to 0.5 across, and from 0 at the top to 1 at the bottom.
                var far = Far(shape, new((x / (float)Pixels) - 0.5f, y / (float)Pixels)) * Pixels;
                var at = ((y * Pixels) + x) * 4;
                (bytes[at], bytes[at + 1], bytes[at + 2]) = ((byte)Style.SoftInk.R8, (byte)Style.SoftInk.G8, (byte)Style.SoftInk.B8);
                bytes[at + 3] = (byte)(255 * Strength * Mathf.Clamp(0.5f - far, 0, 1));
            }
        }
        var image = Image.CreateFromData(Pixels, Pixels, false, Image.Format.Rgba8, bytes);
        image.GenerateMipmaps();
        return image;
    }

    // How far a point is from the edge of the form. It is below zero inside.
    private static float Far(SignShape shape, Vector2 at) => shape switch
    {
        SignShape.Person => Mathf.Min(at.DistanceTo(new(0, 0.40f)) - 0.15f, new Vector2(at.X, (at.Y - 1) * 0.9f).Length() - 0.34f),

        // Walls, and a roof that is a little wider.
        SignShape.Building => Mathf.Min(Box(at, new(0, 0.68f), new(0.27f, 0.16f)), Mathf.Max(at.Y - 0.5f, ((Mathf.Abs(at.X) * 0.5f) + 0.28f - at.Y) * 0.89f)),

        // A sack with its neck.
        SignShape.Good => Mathf.Min(new Vector2(at.X, (at.Y - 0.6f) * 0.95f).Length() - 0.25f, Box(at, new(0, 0.31f), new(0.09f, 0.06f))),
        _ => (new Vector2(at.X, (at.Y - 0.5f) * 1.7f).Length() - 0.38f) * 0.7f,
    };

    private static float Box(Vector2 at, Vector2 middle, Vector2 half)
    {
        var over = (at - middle).Abs() - half;
        return over.Max(Vector2.Zero).Length() + Mathf.Min(Mathf.Max(over.X, over.Y), 0);
    }
}

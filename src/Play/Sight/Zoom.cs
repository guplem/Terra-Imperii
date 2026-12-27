namespace Terra.Play.Sight;

/// <summary>How near the camera of the strategy view is, in metres, and how a wheel or a trackpad changes it.</summary>
public static class Zoom
{
    public const float Nearest = 4f;
    public const float Farthest = 900f;

    /// <summary>One step of the wheel to the player leaves this part of the distance.</summary>
    private const float Step = 0.88f;

    /// <summary>The distance after some steps of the wheel. A trackpad gives parts of a step. Less than 0 goes nearer.</summary>
    public static float Scroll(float zoom, float steps) => Within(zoom * MathF.Pow(Step, -steps));

    /// <summary>The distance after two fingers moved apart. More than 1 goes nearer.</summary>
    public static float Pinch(float zoom, float factor) => factor > 0 ? Within(zoom / factor) : zoom;

    private static float Within(float zoom) => Math.Clamp(zoom, Nearest, Farthest);
}

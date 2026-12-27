using Terra.Sim.Sight;

namespace Terra.Play.Setup;

/// <summary>
/// How much of a drawn map the player may see before the city lives. The page of a new game and the curtain both ask it, so
/// the curtain never tells more than the page.
/// </summary>
/// <param name="Middle">The first huts on the sheet.</param>
/// <param name="Radius">A part of the sheet. Around it lies empty paper. Below zero, the whole land shows.</param>
public readonly record struct KnownPaper(Spot Middle, double Radius)
{
    /// <summary>The part of the sheet that the first people see.</summary>
    public const double FirstLook = 0.08;

    /// <param name="vision">A map to explore shows only the land around the first huts.</param>
    /// <param name="start">The first huts, or null while nobody knows the place. Then a map to explore is empty.</param>
    public static KnownPaper Of(Vision vision, Spot? start) =>
        vision.IsMapKnown ? new(default, -1) : start is { } place ? new(place, FirstLook) : new(default, 0);
}

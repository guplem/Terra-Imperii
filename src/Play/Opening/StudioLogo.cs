using System.Numerics;
using System.Text.Json;

namespace Terra.Play.Opening;

/// <summary>
/// The logo of Triunity Studios and the times of its melody. `bun run studio` writes the file from `art/studio/`. The numbers
/// are in the units of `logo.svg`.
/// </summary>
/// <param name="Times">When each part arrives.</param>
/// <param name="Box">Left, top, right and bottom of the whole logo.</param>
/// <param name="SymbolBox">The same for the symbol alone.</param>
/// <param name="Symbol">The outline of each piece of the symbol, by its name.</param>
/// <param name="Lid">How the eye opens.</param>
/// <param name="Name">The letters of "Triunity". Each one is some outlines with no hole.</param>
/// <param name="Studios">The letters of "Studios".</param>
public sealed record StudioLogo(StudioTimes Times, double[] Box, double[] SymbolBox, IReadOnlyDictionary<string, float[][]> Symbol, StudioLid Lid, float[][][][] Name, float[][][][] Studios)
{
    public static StudioLogo Load()
    {
        using var file = typeof(StudioLogo).Assembly.GetManifestResourceStream("studio.json")!;
        return JsonSerializer.Deserialize<StudioLogo>(file, JsonSerializerOptions.Web)!;
    }

    public static Vector2[] Points(float[][] line) => [.. line.Select(point => new Vector2(point[0], point[1]))];
}

/// <summary>The seconds of the notes. The melody and the picture come from the same score.</summary>
/// <param name="Eye">The eye is open.</param>
/// <param name="Pieces">The five pieces around the eye.</param>
/// <param name="Blink">The eye is shut, and it is open again.</param>
/// <param name="Name">The four syllables of "Triunity".</param>
/// <param name="End">The two parts of "Studios".</param>
public sealed record StudioTimes(double Eye, double[] Pieces, double[] Blink, double[] Name, double[] End);

/// <summary>The eye along its long axis.</summary>
/// <param name="From">One tip of it.</param>
/// <param name="Along">The direction to the other tip, with the length 1.</param>
/// <param name="Rows">For each place along the axis, the upper and the lower side.</param>
public sealed record StudioLid(float[] From, float[] Along, float[][] Rows);

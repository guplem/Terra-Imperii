using System.Globalization;

namespace Terra.Play.Pictures;

/// <summary>How rich the picture is. One word sets all details together.</summary>
public enum Quality
{
    High,
    Medium,
    Low,
}

/// <summary>What the player chose on the page of the picture. The settings file keeps it.</summary>
/// <param name="Quality">The quality of the next start.</param>
/// <param name="IsFullScreen">The game covers the whole screen, with no frame and no bar.</param>
/// <param name="Limit">The most pictures in a second. 0 is no limit.</param>
/// <param name="IsChosen">The player chose the quality. If not, the game can lower it on a slow computer.</param>
public sealed record PictureChoice(Quality Quality = Quality.High, bool IsFullScreen = true, int Limit = 0, bool IsChosen = false)
{
    private const string Window = "window";

    /// <summary>The lower quality that the game took by itself. It ends when the game closes.</summary>
    public Quality? Lowered { get; init; }

    /// <summary>The same, from the start before this one. Null when that start was fast enough.</summary>
    public Quality? LoweredBefore { get; init; }

    /// <summary>The quality of this moment.</summary>
    public Quality Shown => Lowered ?? Quality;

    /// <summary>A lower number keeps a laptop cool and saves its battery.</summary>
    public static IReadOnlyList<int> Limits { get; } = [30, 60, 0];

    /// <summary>
    /// A picture, a robot and a measure must be the same on each computer. So a game with other options than these never
    /// reads the settings of the person.
    /// </summary>
    public static bool IsOfPlayer(IEnumerable<string> options) =>
        options.All(text => text.StartsWith("--language=", StringComparison.Ordinal) || text.StartsWith("--saves=", StringComparison.Ordinal));

    /// <summary>A value that is missing, broken or from another version gives its default.</summary>
    public static PictureChoice Read(Func<string, string> value) => new(
        QualityOf(value("quality")) ?? Quality.High,
        value("screen") != Window,
        int.TryParse(value("limit"), NumberStyles.None, CultureInfo.InvariantCulture, out var limit) && Limits.Contains(limit) ? limit : 0,
        value("quality_chosen") == "on")
    {
        LoweredBefore = QualityOf(value("lowered")),
    };

    public PictureChoice Choose(Quality quality) => this with { Quality = quality, IsChosen = true, Lowered = null, LoweredBefore = null };

    /// <summary>
    /// The game is too slow. Another program can be the reason, so the lower quality stays for the next start only when the
    /// start before this one needed it too.
    /// </summary>
    public PictureChoice Lower(Quality to)
    {
        var both = LoweredBefore is { } before ? (Quality)Math.Min((int)before, (int)to) : Quality.High;
        return this with { Lowered = to, Quality = (Quality)Math.Max((int)Quality, (int)both) };
    }

    public void Write(Action<string, string> set)
    {
        set("quality", Quality.ToString());
        // Only a choice against the default is in the file. An old `full_screen` there says nothing, because the game wrote it
        // for each player.
        set("screen", IsFullScreen ? "" : Window);
        set("quality_chosen", IsChosen ? "on" : "off");
        set("lowered", Lowered?.ToString() ?? "");
        set("limit", Limit.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>The quality with this name, such as "low", or null.</summary>
    public static Quality? QualityOf(string? name)
    {
        foreach (var quality in Enum.GetValues<Quality>())
        {
            if (string.Equals(name, quality.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return quality;
            }
        }
        return null;
    }
}

/// <summary>
/// What a quality changes. The high one is the full picture. In a town of 100 people at 2560x1600 on Intel Arc, they gave
/// 60, 90 and 135 pictures in a second. The pixels cost the most. A smaller shadow map saved nothing and drew false lines on
/// the walls. With no smooth edges the low one gained only a tenth, and it looked rough.
/// </summary>
/// <param name="Pixels">The most pixels of the 3D picture. A larger screen gets a smaller picture that is made larger.</param>
/// <param name="ShadowReach">The part of the usual distance that has shadows.</param>
/// <param name="HasSoftCorners">The soft dark in corners and below roofs.</param>
/// <param name="HasSoftShadowSteps">Near the ground, the shadows of the near things and of the far things blend.</param>
/// <param name="PlantReach">The part of the usual distance where plants are visible.</param>
/// <param name="Grass">The part of the short grass near the camera.</param>
/// <param name="HasLivingWater">The water shows the lines of its flow, and the dark shape of its bank.</param>
public sealed record PictureDetails(int Pixels, float ShadowReach, bool HasSoftCorners, bool HasSoftShadowSteps, float PlantReach, float Grass, bool HasLivingWater)
{
    private static readonly PictureDetails High = new(3_000_000, 1, true, true, 1, 1, true);
    private static readonly PictureDetails Medium = new(2_000_000, 0.8f, true, true, 0.8f, 0.6f, true);
    private static readonly PictureDetails Low = new(1_200_000, 0.6f, false, false, 0.6f, 0.3f, false);

    public static PictureDetails Of(Quality quality) => quality switch
    {
        Quality.Low => Low,
        Quality.Medium => Medium,
        _ => High,
    };
}

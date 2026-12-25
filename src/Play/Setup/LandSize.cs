using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>How large a land is, before anybody makes it.</summary>
/// <param name="Metres">The length of one side.</param>
public readonly record struct LandSize(int Metres)
{
    // A small new land is under it. A large one and the real places are over it.
    private const int Large = 1_000;
    private const int Grown = 30;

    private static readonly Dictionary<(string Place, LandScale Scale), LandSize> Known = [];

    /// <summary>The time of a normal adult with free hands, on flat ground and at normal speed.</summary>
    public int MinutesToCross => (int)Math.Round(Metres * 1000.0 / (Pace * World.TicksPerSecond * 60));

    private static int Pace => Body.Pace(new(Sex.Female, Body.BornFor(Grown, 0), 50, 50, 50), Hands.Empty, 0);

    public static LandSize Of(GameChoices choices)
    {
        var key = (choices.Place, choices.Scale);
        if (!Known.TryGetValue(key, out var size))
        {
            // The map of a real place is a file, and the page asks after each click.
            Known[key] = size = new(NewGame.SideOf(choices.Place, choices.Scale) / 1000);
        }
        return size;
    }

    public string Say(Texts texts) => texts[Metres < Large ? "land.Size.small" : "land.Size.large", MinutesToCross];
}

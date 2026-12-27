using Terra.Sim.Terrain;

namespace Terra.Play.Maps;

/// <summary>
/// The colors of the ground of one place, and how dry and how stony it is. So Alexandria is not Latium. The drawn
/// maps of the page of a new game do not use it: they have the paint of old paper.
/// </summary>
/// <param name="Lush">Grass with much water.</param>
/// <param name="Meadow">Usual grass.</param>
/// <param name="Dry">Grass with little water.</param>
/// <param name="Earth">Ground with no plants.</param>
/// <param name="Rock">The stones that lie on the hills.</param>
/// <param name="Thirst">How fast the grass gets dry far from the river. 1 is usual, and 2 is a land with little rain.</param>
/// <param name="Stony">The part of the slopes with stones. 1 is usual.</param>
public sealed record LandCharacter(Tint Lush, Tint Meadow, Tint Dry, Tint Earth, Tint Rock, float Thirst = 1, float Stony = 1)
{
    /// <summary>A land that nobody knows yet: the mild country of the middle of Italy.</summary>
    public static LandCharacter New { get; } = new(new(98, 134, 62), new(139, 157, 76), new(168, 159, 92), new(150, 126, 80), new(172, 160, 140));

    private static readonly Dictionary<string, LandCharacter> Places = new()
    {
        // Wet fields beside the Tiber.
        ["latium"] = New with { Lush = new(92, 134, 62), Meadow = new(133, 157, 74), Thirst = 0.85f },

        // The dark earth of Vesuvius.
        ["naples"] = New with { Lush = new(86, 128, 59), Meadow = new(127, 153, 71), Earth = new(118, 103, 74), Rock = new(134, 126, 118), Thirst = 0.8f },

        // Thin soil over pale marble.
        ["athens"] = New with { Lush = new(110, 136, 66), Meadow = new(151, 159, 90), Dry = new(178, 167, 102), Earth = new(174, 147, 98), Rock = new(196, 186, 168), Thirst = 1.5f, Stony = 1.5f },

        // Pines on the hills, brown earth from old granite, and the golden sandstone of Montjuïc.
        ["barcelona"] = New with { Lush = new(94, 130, 62), Meadow = new(144, 156, 78), Dry = new(177, 161, 94), Earth = new(163, 125, 83), Rock = new(186, 162, 130), Thirst = 1.15f, Stony = 1.1f },

        // Wide fields of grain on red earth.
        ["carthage"] = New with { Lush = new(108, 138, 64), Meadow = new(155, 161, 76), Dry = new(186, 165, 90), Earth = new(170, 127, 79), Thirst = 1.3f, Stony = 0.8f },

        // Green beside the Nile, and the desert behind it.
        ["alexandria"] = New with { Lush = new(94, 138, 64), Meadow = new(149, 159, 80), Dry = new(196, 181, 118), Earth = new(192, 169, 110), Rock = new(200, 186, 158), Thirst = 2.2f, Stony = 0.5f },
    };

    /// <summary>The character of a land, from its shape.</summary>
    public static LandCharacter Of(Land land) => NewGame.MapOf(land) is { } name && Places.TryGetValue(name, out var place) ? place : New;

    /// <summary>How well the grass grows, from the fertility (0 to 1) that the rules give to the ground.</summary>
    public float Growth(float fertility) => MathF.Pow(Math.Clamp(fertility, 0, 1), Thirst);
}

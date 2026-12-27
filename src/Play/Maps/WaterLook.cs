namespace Terra.Play.Maps;

/// <summary>
/// The colors of the water of a place, as six hexadecimal digits. Each one is the color of the body of the water, with
/// no light and no sky. The bed shows through the edge, so the edge has the color of clear water over sand.
/// </summary>
/// <param name="RiverEdge">The river beside its bank.</param>
/// <param name="RiverDeep">The river in its middle.</param>
/// <param name="SeaEdge">The sea at the beach.</param>
/// <param name="SeaMiddle">The sea where a person can swim.</param>
/// <param name="SeaDeep">The open sea.</param>
public sealed record WaterLook(string RiverEdge, string RiverDeep, string SeaEdge, string SeaMiddle, string SeaDeep)
{
    private static readonly WaterLook Usual = new("86a07c", "236a64", "8dc0ae", "37898f", "17486a");

    // A place that is not here has the usual water.
    private static readonly Dictionary<string, WaterLook> Places = new()
    {
        // The Nile is brown and green with the earth of its flood, and it makes the sea before the delta milky.
        ["alexandria"] = new("b3a56c", "47785c", "a3bfa0", "4b8f8b", "1b5069"),

        // Small rivers from bare hills of limestone, and a very clear sea.
        ["athens"] = new("8bad90", "2a7270", "92c8bb", "318a98", "154475"),

        // Rome named the Llobregat Rubricatus, the red one, and it carries much earth. The sea is open and clear.
        ["barcelona"] = new("ab9a72", "57705c", "95c1a8", "33878f", "164a70"),
        ["carthage"] = new("9aa67a", "3a7257", "9bc4ac", "3d8d8f", "1a4e6c"),
        ["naples"] = new("85a588", "256b66", "88bfb4", "318493", "154570"),
    };

    /// <summary>The water of a real place, or the usual one for a land with no name.</summary>
    public static WaterLook Of(string? place) => place is not null && Places.TryGetValue(place, out var look) ? look : Usual;
}

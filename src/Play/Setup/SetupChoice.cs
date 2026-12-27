using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>Where the page of a new game shows a choice.</summary>
public enum SetupPart
{
    /// <summary>The large map and its list.</summary>
    Map,

    /// <summary>One line below the name of a new land.</summary>
    Land,

    /// <summary>The card of the player.</summary>
    You,

    /// <summary>No row of its own: there is one card for each neighbor.</summary>
    Count,

    /// <summary>In sight on the card of one neighbor.</summary>
    Neighbor,

    /// <summary>Behind the arrow on the card of one neighbor.</summary>
    BehindNeighbor,

    /// <summary>What counts for the whole world, behind the button "More".</summary>
    World,
}

/// <summary>
/// One choice of the page of a new game. The page, the settings and the texts work from this row. So a new choice is a
/// new row in <see cref="GameSetup"/> and its words, and not a new page.
/// </summary>
/// <param name="Key">The name in the settings and for a robot.</param>
/// <param name="Part">The place on the page.</param>
/// <param name="Options">What the player can choose.</param>
/// <param name="Words">
/// The topic of the names of its options, such as "civilization" for `civilization.Rome`. An option with its own text, such
/// as `setup.neighbor.surprise`, wins.
/// </param>
/// <param name="Fill">Writes an option into the choices of the game. The number is the luck of this game.</param>
public sealed record SetupChoice(string Key, SetupPart Part, IReadOnlyList<string> Options, string Words, Func<GameChoices, string, ulong, GameChoices> Fill)
{
    /// <summary>The topic of its own texts: `setup.{Topic}` is its title. The rows of the neighbors share one.</summary>
    public string Topic { get; init; } = Key;

    /// <summary>The place of its neighbor in the list, or null for a choice of the player or of the world.</summary>
    public int? Neighbor { get; init; }

    /// <summary>The choice of a new player.</summary>
    public string Usual { get; init; } = Options[0];
}

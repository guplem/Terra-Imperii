using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>Where the page of a new game shows a choice.</summary>
public enum SetupPart
{
    /// <summary>The large map and its list.</summary>
    Map,

    /// <summary>One line below the name of a new land.</summary>
    Land,

    /// <summary>The rows of the cities.</summary>
    City,

    /// <summary>A small row for the people of one neighbor. The number of the neighbors says how many rows there are.</summary>
    Neighbor,

    /// <summary>Behind the button "More".</summary>
    More,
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
/// as `setup.neighbors.0`, wins.
/// </param>
/// <param name="Fill">Writes an option into the choices of the game. The number is the luck of this game.</param>
public sealed record SetupChoice(string Key, SetupPart Part, IReadOnlyList<string> Options, string Words, Func<GameChoices, string, ulong, GameChoices> Fill)
{
    /// <summary>The key of the choice that this one says more about, or null. It stands small below that one.</summary>
    public string? Below { get; init; }

    /// <summary>The topic of its own texts: `setup.{Topic}` is its title. The rows of the neighbors share one.</summary>
    public string Topic { get; init; } = Key;

    /// <summary>The choice of a new player.</summary>
    public string Usual { get; init; } = Options[0];
}

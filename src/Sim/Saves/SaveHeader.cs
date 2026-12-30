using System.Text.Json.Serialization;

namespace Terra.Sim.Saves;

/// <summary>What the list of saves shows. It has nothing about the computer or the name of the player.</summary>
public sealed record SaveHeader
{
    /// <summary>
    /// The number of the format of the world. See <see cref="SaveSteps"/>. A newer game with only new names has the same one.
    /// </summary>
    public int Format { get; init; }

    /// <summary>A random number that all saves of one city share. The turning files of two cities never mix.</summary>
    public long City { get; init; }

    /// <summary>The name that the player wrote for the imperium, or empty. Then <see cref="City"/> gives it one.</summary>
    public string Imperium { get; init; } = "";

    /// <summary>The version of the game.</summary>
    public string Version { get; init; } = "";

    /// <summary>
    /// It goes up with each save of this computer, so it says which one is the newest. The clock of a computer can go back.
    /// </summary>
    public long Number { get; init; }

    /// <summary>The seconds since 1970, in UTC.</summary>
    public long SavedAt { get; init; }

    /// <summary>The seconds that the player played this game.</summary>
    public long Played { get; init; }

    public int People { get; init; }

    /// <summary>
    /// The real place, such as "latium", or the number of a new land. It is empty for a game from before the choices. The
    /// names are texts, because an old game must also read the header of a new one.
    /// </summary>
    public string Land { get; init; } = "";

    /// <summary>The civilization of the player, such as "Rome", or empty.</summary>
    public string Civilization { get; init; } = "";

    /// <summary>Where the camera was, and the hints that are done. The rules do not know them.</summary>
    public string View { get; init; } = "";

    public string Hints { get; init; } = "";

    /// <summary>The branches with a win that the player saw. A win that waits shows itself after the load.</summary>
    public string Wins { get; init; } = "";

    /// <summary>The wish that the player follows, or an empty text. <c>Play/Wishes</c> knows its form.</summary>
    public string Wish { get; init; } = "";

    /// <summary>The goods that the player keeps in the top bar, such as "Bread,Wool".</summary>
    public string Pins { get; init; } = "";

    /// <summary>The notices that the player pinned or removed. <c>Play/Words/NoticeList</c> knows its form.</summary>
    public string Notices { get; init; } = "";

    /// <summary>The stage that the menu of buildings shows. It is a number of <c>PeopleKind.Stages</c>.</summary>
    public int MenuStage { get; init; }

    /// <summary>What the player chose outside of the rules. The world does not change with it, but a save without it is old.</summary>
    [JsonIgnore]
    public (string Wins, string Wish, string Pins, int MenuStage, string Notices) Choices => (Wins, Wish, Pins, MenuStage, Notices);

    /// <summary>The speed of the time, or 0 for a pause.</summary>
    public int Speed { get; init; }

    /// <summary>The most letters of the name of an imperium. The title of the page of the charts has no room for more.</summary>
    public const int LongestName = 24;

    /// <summary>A number after this one is not real: as a time, it is the year 5138.</summary>
    internal const long Latest = 100_000_000_000;

    /// <summary>
    /// The header with possible values only. A strange number must not break the list, and the city can still be good.
    /// </summary>
    internal SaveHeader Checked() => Format < 1 ? throw new InvalidDataException("The format is wrong.") : this with
    {
        Imperium = CleanName.Of(Imperium, LongestName),
        Version = Version ?? "",
        Number = Number is >= 0 and <= Latest ? Number : 0,
        SavedAt = Math.Clamp(SavedAt, 0, Latest),
        Played = Math.Clamp(Played, 0, Latest),
        People = Math.Max(0, People),
        Land = Land ?? "",
        Civilization = Civilization ?? "",
        View = View ?? "",
        Hints = Hints ?? "",
        Wins = Wins ?? "",
        Wish = Wish ?? "",
        Pins = Pins ?? "",
        Notices = Notices ?? "",
        MenuStage = Math.Max(0, MenuStage),
        Speed = Math.Clamp(Speed, 0, FastestSpeed),
    };

    private const int FastestSpeed = 4;
}

public enum SaveProblem
{
    /// <summary>The file is not whole, or it is not a save.</summary>
    Damaged,

    /// <summary>A newer version of the game wrote it.</summary>
    Newer,
}

public sealed class SaveException(SaveProblem problem, Exception? cause = null) : Exception($"The save is not good: {problem}.", cause)
{
    public SaveProblem Problem => problem;
}

/// <summary>A save has a name that the rules do not know, or it lacks one that they need.</summary>
internal sealed class UnknownNameException(string message) : Exception(message);

/// <summary>
/// An array with one number for each value of an enum. The save writes the names, so a new good in the middle of the list
/// does not change what an old save has.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
internal sealed class ByNameAttribute(Type names) : Attribute
{
    public Type Names => names;
}

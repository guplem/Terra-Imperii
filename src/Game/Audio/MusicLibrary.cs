namespace Terra.Game.Audio;

/// <summary>
/// The pieces of each civilization. `MusicOrder` chooses the next one by chance, with a rest of 10 seconds or more before it.
/// So a piece can begin and end in any key. The names `theme`, `morning` and `evening` mean something there.
/// </summary>
public static class MusicLibrary
{
    private static readonly Dictionary<string, string[]> Pieces = new()
    {
        ["roman"] = ["theme", "morning", "work", "evening"],
        ["egyptian"] = ["theme", "morning", "work", "evening"],
        ["greek"] = ["theme", "morning", "work", "evening"],
        ["carthaginian"] = ["theme", "morning", "work", "evening"],
    };

    public static IReadOnlyList<string> PiecesOf(string civilization) => Pieces[civilization];

    public static string FileOf(string civilization, string piece) => $"res://Audio/Music/{civilization}/{piece}.ogg";
}

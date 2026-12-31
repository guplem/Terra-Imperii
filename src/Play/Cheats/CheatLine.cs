using Terra.Play.Words;
using Terra.Sim.Cheats;

namespace Terra.Play.Cheats;

/// <summary>What a player wrote into the line.</summary>
public enum LineKind
{
    Nothing,

    /// <summary>No `/` at the start: words for the other players. The chat (#623) sends them. Until then nothing happens.</summary>
    Talk,

    /// <summary>The list of the cheats.</summary>
    Help,
    Unknown,

    /// <summary>A `/` in a game with cheats off.</summary>
    NoCheats,
    Cheat,
}

public sealed record LineEntry(LineKind Kind, CheatKind Cheat = default);

/// <summary>Reads the line, and says what the game says about cheats.</summary>
public static class CheatLine
{
    private const char Start = '/';

    // Both languages work in each game, so a player can copy the word of a friend.
    private static readonly Dictionary<string, CheatKind> Words = new(StringComparer.OrdinalIgnoreCase)
    {
        ["madera"] = CheatKind.Wood,
        ["wood"] = CheatKind.Wood,
        ["piedra"] = CheatKind.Stone,
        ["stone"] = CheatKind.Stone,
        ["comida"] = CheatKind.Food,
        ["food"] = CheatKind.Food,
        ["monedas"] = CheatKind.Coins,
        ["coins"] = CheatKind.Coins,
        ["obras"] = CheatKind.Build,
        ["build"] = CheatKind.Build,
        ["saber"] = CheatKind.Knowledge,
        ["knowledge"] = CheatKind.Knowledge,
        ["mapa"] = CheatKind.Map,
        ["map"] = CheatKind.Map,
    };

    public static LineEntry Read(string text, bool isOn)
    {
        var line = text.Trim();
        if (line.Length == 0 || line[0] != Start)
        {
            return new(line.Length == 0 ? LineKind.Nothing : LineKind.Talk);
        }
        var word = line[1..].Trim();
        return !isOn ? new(LineKind.NoCheats)
            : Words.TryGetValue(word, out var kind) ? new(LineKind.Cheat, kind)
            : new(word.Equals("trucos", StringComparison.OrdinalIgnoreCase) || word.Equals("cheats", StringComparison.OrdinalIgnoreCase) ? LineKind.Help : LineKind.Unknown);
    }

    /// <summary>Each cheat in the language of the player, with what it does.</summary>
    public static IReadOnlyList<(string Word, string Does)> List(Texts texts) =>
        [.. Enum.GetValues<CheatKind>().Select(kind => (Word(texts, kind), texts[$"cheat.does.{kind}", Amount(kind)]))];

    public static string Word(Texts texts, CheatKind kind) => texts[$"cheat.word.{kind}"];

    /// <summary>The news for all players. <paramref name="by"/> is empty for a player who is alone.</summary>
    public static string Used(Texts texts, CheatKind kind, string by) =>
        by.Length == 0 ? texts["cheat.used", Word(texts, kind)] : texts["cheat.used-by", by, Word(texts, kind)];

    private static int Amount(CheatKind kind) => kind switch
    {
        CheatKind.Wood => CheatRules.Wood,
        CheatKind.Stone => CheatRules.Stone,
        CheatKind.Coins => CheatRules.Coins,
        _ => CheatRules.FoodDays,
    };
}

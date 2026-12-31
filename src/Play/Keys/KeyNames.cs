using Terra.Play.Words;

namespace Terra.Play.Keys;

/// <summary>
/// The keys that the player can choose. A key is a place on the keyboard and has the name that Godot gives to it. Only
/// three signs count by what they print, because each keyboard has them in another place.
/// </summary>
public static class KeyNames
{
    public const string Plus = "+";
    public const string Minus = "-";
    public const string Dot = ".";

    /// <summary>Between full screen and a window, as in many games. Alt+Enter does the same.</summary>
    public const string Screen = "F11";

    /// <summary>Shows what the game knows about the picture, for a screenshot of a fault.</summary>
    public const string Inspect = "F3";

    // Some keyboards of Europe have one more key beside the left Shift. Godot calls it Section or Bar.
    private static readonly HashSet<string> Free =
    [
        Plus, Minus, Dot,
        .. Enumerable.Range('A', 26).Select(letter => $"{(char)letter}"),
        .. Enumerable.Range(1, 12).Select(number => $"F{number}").Where(name => name != Screen && name != Inspect),
        .. Enumerable.Range(0, 10).Select(number => $"Kp{number}"),
        "Key0", "Space", "Tab", "Enter", "Backspace", "Insert", "Delete", "Home", "End", "Pageup", "Pagedown", "Capslock",
        "KpEnter", "KpMultiply", "KpDivide", "KpPeriod",
        "Quoteleft", "Bracketleft", "Bracketright", "Backslash", "Semicolon", "Apostrophe", "Comma", "Slash", "Section", "Bar", "Less",

        // On some keyboards, these places print another sign.
        "Minus", "Equal", "Period",
    ];

    public static IReadOnlyCollection<string> All => Free;

    /// <summary>The player can give this key to an action. Esc, F3, F11, the arrows, 1 to 9 and Shift always do the same.</summary>
    public static bool IsFree(string key) => Free.Contains(key);

    /// <summary>What the player reads: a word of the language, or what the keyboard prints there.</summary>
    /// <param name="texts">The language.</param>
    /// <param name="key">The name of the key.</param>
    /// <param name="printed">Gives the sign on the keyboard of the player for a place.</param>
    public static string Shown(Texts texts, string key, Func<string, string> printed) =>
        texts.Has($"key.{key}") ? texts[$"key.{key}"]
        : key.StartsWith("Kp", StringComparison.Ordinal) && key.Length == 3 ? texts["key.pad", key[2..]]
        : printed(key);
}

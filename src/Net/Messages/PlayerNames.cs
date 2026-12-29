using Terra.Sim.Saves;

namespace Terra.Net.Messages;

/// <summary>The names of the players. They come from other computers, and each screen shows them.</summary>
public static class PlayerNames
{
    public const int MostLetters = 20;

    /// <summary>A name with normal letters only, and never empty.</summary>
    public static string Clean(string name) => CleanName.Of(name, MostLetters) is { Length: > 0 } clean ? clean : "?";

    /// <summary>Another name when somebody already has it, such as "Livia 2".</summary>
    internal static string Free(string name, IReadOnlyCollection<string> used)
    {
        var free = name;
        for (var number = 2; used.Contains(free); number++)
        {
            free = $"{(name.Length > MostLetters - 2 ? name[..(MostLetters - 2)].Trim() : name)} {number}";
        }
        return free;
    }
}

using Godot;

namespace Terra.Game.Shell;

/// <summary>Options after `--` on the command line, such as `--capture=picture.png`.</summary>
public static class Arguments
{
    /// <summary>`--panels=no` gives a picture of the world with nothing over it.</summary>
    public static bool HasPanels => Value("panels") != "no";

    /// <summary>
    /// `--steady=1` with `--fixed-fps` runs the rules between two pictures and not on a clock of their own. So the
    /// rules do the same on a slow computer and on a fast one. A video always does it.
    /// </summary>
    public static bool IsSteady => Value("steady") is not null || Engine.GetWriteMoviePath().Length > 0;

    public static string? Value(string name)
    {
        var start = $"--{name}=";
        return OS.GetCmdlineUserArgs().FirstOrDefault(text => text.StartsWith(start, StringComparison.Ordinal))?[start.Length..];
    }
}

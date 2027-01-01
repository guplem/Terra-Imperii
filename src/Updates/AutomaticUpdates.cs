namespace Terra.Updates;

/// <summary>Which new versions the game downloads by itself. The player installs all others with a click.</summary>
public enum AutomaticUpdates
{
    Off,

    /// <summary>Only the last number changes: repairs, and nothing new to learn.</summary>
    Fixes,

    /// <summary>Also new things. A new first number is a large change, so it always waits for the player.</summary>
    All,
}

public static class AutomaticUpdateRules
{
    public static bool Takes(this AutomaticUpdates choice, string running, string found)
    {
        var (now, next) = (GameVersion.Parse(running), GameVersion.Parse(found));
        return now.Major == next.Major && choice switch
        {
            AutomaticUpdates.All => true,
            AutomaticUpdates.Fixes => now.Minor == next.Minor,
            _ => false,
        };
    }
}

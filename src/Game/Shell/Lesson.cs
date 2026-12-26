namespace Terra.Game.Shell;

/// <summary>Words that explain something only the first times. The count stays for the next start.</summary>
internal static class Lesson
{
    private const string Section = "lessons";

    /// <summary>True while the player saw it fewer times than this. It counts one more time.</summary>
    /// <param name="name">Such as "pauses".</param>
    /// <param name="most">How often the player reads it.</param>
    public static bool Take(string name, int most)
    {
        var seen = int.TryParse(Settings.Text(Section, name), out var count) ? count : 0;
        if (seen >= most)
        {
            return false;
        }
        Settings.Set(Section, name, $"{seen + 1}");
        return true;
    }
}

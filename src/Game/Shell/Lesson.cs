using System.Globalization;
using Terra.Play.Tutorial;

namespace Terra.Game.Shell;

/// <summary>Words that explain something only the first times. The count stays for the next start.</summary>
internal static class Lesson
{
    private const string Section = "lessons";
    private const string Tutorial = "tutorial";

    /// <summary>The lessons of the tutorial that this player knows. A robot begins with none.</summary>
    public static LessonMemory Memory { get; } = new(Settings.Text(Tutorial, "known"), Settings.Text(Tutorial, "met"), (known, met) => Settings.Set(Tutorial, write =>
    {
        write("known", known);
        write("met", met);
    }));

    /// <summary>The quiet seconds between two lessons. A robot makes them short with `--lesson-quiet=1`.</summary>
    public static double Quiet { get; } = double.TryParse(Arguments.Value("lesson-quiet"), CultureInfo.InvariantCulture, out var seconds) ? seconds : Tutor.QuietSeconds;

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

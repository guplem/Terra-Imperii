using System.Globalization;
using Terra.Play.Saves;

namespace Terra.Play.Reports;

/// <summary>The newest saves for a report. It leaves out the name of the imperium and of the file.</summary>
public static class SaveLines
{
    public const int Most = 5;

    public static IReadOnlyList<string> Of(IReadOnlyList<SavedGame> saves) =>
    [
        string.Create(CultureInfo.InvariantCulture, $"{saves.Count} saves, {saves.Count(save => save.Problem is not null)} with a problem"),
        .. saves.Take(Most).Select(Line),
    ];

    private static string Line(SavedGame save)
    {
        var state = $"{save.Kind}{(save.Problem is { } problem ? $", {problem}" : "")}";
        return save.Header is not { } header ? state : string.Create(
            CultureInfo.InvariantCulture,
            $"{state}: v{header.Version}, format {header.Format}, {header.People} people, {header.Played / 60} min played, land {header.Land}, {header.Civilization}, {DateTimeOffset.FromUnixTimeSeconds(header.SavedAt):yyyy-MM-dd HH:mm} UTC");
    }
}

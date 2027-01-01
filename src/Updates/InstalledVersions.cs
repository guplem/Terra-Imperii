using System.Globalization;

namespace Terra.Updates;

/// <summary>
/// The versions on this computer. Each one has its own folder in `versions`. The launcher counts each
/// start, and a healthy run sets the count back to zero. After two bad starts in a row an older version
/// starts, so a bad release cannot stop the player from getting the next one.
/// </summary>
public sealed class InstalledVersions(string root)
{
    public const string HealthyFile = ".healthy";
    private const string TriesFile = ".tries";
    private const string RepairedFile = ".repaired";
    private const int MaxTries = 2;

    private string Folder => Path.Combine(root, "versions");

    public string FolderOf(string version) => Path.Combine(Folder, version);

    private List<string> NewestFirst() =>
        Directory.Exists(Folder)
            ? [.. Directory.GetDirectories(Folder)
                .Select(path => Path.GetFileName(path))
                .Where(name => GameVersion.TryParse(name, out _))
                .OrderByDescending(GameVersion.Parse)]
            : [];

    /// <summary>The version to start now, or null when none is left. It counts the start.</summary>
    public string? PickForStart(IReadOnlyCollection<string>? except = null)
    {
        var versions = NewestFirst().Where(version => except?.Contains(version) != true).ToList();
        var picked = versions.FirstOrDefault(version => !IsBroken(version)) ?? versions.FirstOrDefault();
        if (picked is not null)
        {
            WriteMark(picked, TriesFile, (Tries(picked) + 1).ToString(CultureInfo.InvariantCulture));
        }
        return picked;
    }

    /// <summary>The game calls this after some time of normal play, and when the player closes it.</summary>
    public void MarkHealthy(string version)
    {
        WriteMark(version, TriesFile, "0");
        WriteMark(version, HealthyFile, "");
    }

    public void MarkRepaired(string version) => WriteMark(version, RepairedFile, "");

    /// <summary>True when an update must download this version. A broken version gets one repair.</summary>
    public bool Needs(string version) =>
        !Directory.Exists(FolderOf(version)) || (IsBroken(version) && !File.Exists(Mark(version, RepairedFile)));

    /// <summary>False for a version that the launcher leaves out, because it ended badly too often.</summary>
    public bool CanStart(string version) => Directory.Exists(FolderOf(version)) && !IsBroken(version);

    /// <summary>Keeps the running version, each newer version and one older version.</summary>
    public void RemoveOld(string running)
    {
        foreach (var version in NewestFirst().Where(name => GameVersion.Parse(name) < GameVersion.Parse(running)).Skip(1))
        {
            Files.TryDelete(FolderOf(version));
        }
    }

    private bool IsBroken(string version) => Tries(version) >= MaxTries;

    private string Mark(string version, string name) => Path.Combine(FolderOf(version), name);

    private int Tries(string version) =>
        File.Exists(Mark(version, TriesFile)) && int.TryParse(File.ReadAllText(Mark(version, TriesFile)), out var tries) ? tries : 0;

    private void WriteMark(string version, string name, string text)
    {
        try
        {
            File.WriteAllText(Mark(version, name), text);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // A full disk must not stop the game. Only the count is lost.
        }
    }
}

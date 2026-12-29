using System.Collections.Concurrent;
using System.Globalization;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;
using Terra.Sim.Saves;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Play.Saves;

public enum SaveKind
{
    /// <summary>The game wrote it by itself. Each city has a few of these files, and the newest replaces the oldest.</summary>
    Auto,

    /// <summary>The player asked for it. The game never deletes it.</summary>
    Own,
}

/// <summary>One file of the list. A bad file has a problem, and maybe no header.</summary>
public sealed record SavedGame(string Path, SaveKind Kind, SaveHeader? Header, IReadOnlyList<byte> Picture, SaveProblem? Problem);

/// <summary>
/// A file with exactly these bytes. Another copy of the game can write another city into the same place, so the name of the
/// file alone says nothing.
/// </summary>
/// <param name="Path">The file.</param>
/// <param name="Check">The checksum at its end.</param>
public sealed record FileMark(string Path, string Check)
{
    public bool IsThere => Check.Length > 0 && Of(Path).Check == Check;

    public static FileMark Of(string file)
    {
        try
        {
            using var stream = File.OpenRead(file);
            stream.Seek(-SaveFile.CheckSize, SeekOrigin.End);
            var check = new byte[SaveFile.CheckSize];
            stream.ReadExactly(check);
            return new(file, Convert.ToHexString(check));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new(file, "");
        }
    }

    public static FileMark Of(string file, byte[] bytes) => new(file, Convert.ToHexString(bytes.AsSpan(Math.Max(0, bytes.Length - SaveFile.CheckSize))));
}

/// <summary>The files of the saves on this computer.</summary>
public sealed class SaveFolder(string path)
{
    public const string Extension = ".terra";
    public const string Unfinished = ".part";
    public const int Turning = 4;
    public const long LargestFile = 100_000_000;

    // Only the opening of the whole file finds this damage, or a name of a newer game. The mark says that the file is still
    // the same one.
    private readonly ConcurrentDictionary<FileMark, SaveProblem> _broken = new();

    public string Path => path;

    /// <summary>The save for the button "Continue".</summary>
    public SavedGame? Newest => List().FirstOrDefault(save => save.Problem is null);

    /// <summary>A damaged save is newer than the one of "Continue". The player must know it.</summary>
    public bool HidesNewer
    {
        get
        {
            var all = List();
            var newest = all.FirstOrDefault(save => save.Problem is null);
            return all.Any(save => save.Problem == SaveProblem.Damaged && (newest is null
                || (save.Header is { } header ? header.Number > newest.Header!.Number : File.GetLastWriteTimeUtc(save.Path) > File.GetLastWriteTimeUtc(newest.Path))));
        }
    }

    /// <summary>The newest city that really opens, or null. It remembers the bad ones, so the list shows their problem.</summary>
    public (SaveHeader Header, World World, FileMark Mark)? OpenNewest(IReadOnlyList<ISystem> systems)
    {
        foreach (var save in List().Where(save => save.Problem is null))
        {
            try
            {
                return Load(save.Path, systems);
            }
            catch (SaveException)
            {
                // The next one can be good.
            }
        }
        return null;
    }

    /// <summary>Opens a save of the list. It remembers a bad one.</summary>
    public (SaveHeader Header, World World, FileMark Mark) Load(string file, IReadOnlyList<ISystem> systems)
    {
        try
        {
            return Open(file, systems);
        }
        catch (SaveException error) when (error.InnerException is not (IOException and not EndOfStreamException) and not UnauthorizedAccessException)
        {
            // A file that another program holds for a moment is not damaged.
            _broken[FileMark.Of(file)] = error.Problem;
            throw;
        }
    }

    /// <summary>
    /// Each save, the newest first. Bad files are at the end. The number of the save decides, because the clock of the
    /// computer can go back.
    /// </summary>
    public IReadOnlyList<SavedGame> List() => !Directory.Exists(path) ? [] :
    [
        .. Directory.EnumerateFiles(path, $"*{Extension}").Select(Look)
            .OrderByDescending(save => save.Problem is null).ThenByDescending(save => save.Header?.Number).ThenBy(save => save.Path, StringComparer.Ordinal),
    ];

    public FileMark Write(SaveKind kind, World world, SaveHeader header, byte[] picture)
    {
        Directory.CreateDirectory(path);
        var bytes = SaveFile.Write(world, header with { Number = NextNumber() }, picture);
        var target = kind == SaveKind.Auto ? Turn(header.City, header.Version) : Free(header.SavedAt);
        Put(target, bytes);
        return FileMark.Of(target, bytes);
    }

    /// <summary>The world of a file. A bad file throws a <see cref="SaveException"/>.</summary>
    public static (SaveHeader Header, World World, FileMark Mark) Open(string file, IReadOnlyList<ISystem> systems)
    {
        var bytes = ReadAll(file);
        var world = SaveFile.Read(bytes, systems);
        if (world.All<Land>() is not [{ Component.IsWhole: true }] || !Sights.IsWhole(world))
        {
            throw new SaveException(SaveProblem.Damaged);
        }
        StageSystem.Begin(world);
        KnowledgeSystem.Remember(world);
        using var stream = new MemoryStream(bytes);
        return (SaveFile.ReadHeader(stream).Header, world, FileMark.Of(file, bytes));
    }

    public static void Export(string save, string target) => Put(target, File.ReadAllBytes(save));

    /// <summary>Takes a file from another place. It must open first, so a bad file never enters the list.</summary>
    public SavedGame Import(string file)
    {
        var header = Open(file, []).Header;
        Directory.CreateDirectory(path);
        var target = Free(header.SavedAt);
        var number = NextNumber();
        Put(target, SaveFile.WithHeader(ReadAll(file), old => old with { Number = number }));
        return Look(target);
    }

    // A crash or a power cut can stop the writing at any moment. Only a whole file gets the real name.
    internal static void Put(string target, byte[] bytes)
    {
        var part = target + Unfinished;
        try
        {
            using (var stream = File.Create(part))
            {
                stream.Write(bytes);
                stream.Flush(true);
            }
            File.Move(part, target, true);
        }
        catch
        {
            // Half a file must not fill the last place of a full disk.
            if (File.Exists(part))
            {
                File.Delete(part);
            }
            throw;
        }
    }

    private static byte[] ReadAll(string file)
    {
        try
        {
            return new FileInfo(file).Length <= LargestFile ? File.ReadAllBytes(file) : throw new SaveException(SaveProblem.Damaged);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new SaveException(SaveProblem.Damaged, error);
        }
    }

    private SavedGame Look(string file)
    {
        var kind = System.IO.Path.GetFileName(file).StartsWith("auto-", StringComparison.Ordinal) ? SaveKind.Auto : SaveKind.Own;
        try
        {
            using var stream = File.OpenRead(file);
            var (header, picture) = SaveFile.ReadHeader(stream);
            return new(file, kind, header, picture, SaveFile.IsNewer(header) ? SaveProblem.Newer : ProblemOf(file));
        }
        catch (Exception error) when (error is SaveException or IOException or UnauthorizedAccessException)
        {
            return new(file, kind, null, [], SaveProblem.Damaged);
        }
    }

    private SaveProblem? ProblemOf(string file) =>
        !_broken.IsEmpty && _broken.TryGetValue(FileMark.Of(file), out var problem) ? problem : null;

    private long NextNumber() => List().Select(save => save.Header?.Number ?? 0).DefaultIfEmpty().Max() + 1;

    // The first free file of the city, or its oldest one. A damaged file goes first. The last save of another version
    // stays: when an update is bad, the old game can still open it.
    private string Turn(long city, string version)
    {
        var start = string.Create(CultureInfo.InvariantCulture, $"auto-{city:x}-");
        var files = Directory.EnumerateFiles(path, $"{start}*{Extension}").Select(Look).ToArray();
        var kept = files.Where(save => save.Problem != SaveProblem.Damaged && save.Header is { } header && header.Version != version)
            .GroupBy(save => save.Header!.Version).Select(group => group.MaxBy(save => save.Header!.Number)!).ToArray();
        SavedGame[] turning = [.. files.Except(kept)];
        return turning.Length >= Turning
            ? turning.MinBy(save => save.Problem == SaveProblem.Damaged ? -1 : save.Header!.Number)!.Path
            : Enumerable.Range(1, int.MaxValue).Select(number => System.IO.Path.Combine(path, string.Create(CultureInfo.InvariantCulture, $"{start}{number}{Extension}")))
                .First(file => !File.Exists(file));
    }

    private string Free(long time)
    {
        var name = DateTimeOffset.FromUnixTimeSeconds(Math.Clamp(time, 0, int.MaxValue)).ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        return Enumerable.Range(1, int.MaxValue).Select(number => System.IO.Path.Combine(path, $"own-{name}{(number == 1 ? "" : $"-{number}")}{Extension}"))
            .First(file => !File.Exists(file));
    }
}

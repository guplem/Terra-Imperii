using System.IO.Compression;
using Terra.Play.Saves;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class SaveFolderTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"terra-{Path.GetRandomFileName()}");
    private readonly SaveFolder _folder;
    private readonly SmallTown _town = new(16);
    private long _time = 1_800_000_000;

    // The first tick gives the city its knowledge. The opening of a city without it does the same, and changes the world.
    public SaveFolderTests()
    {
        _folder = new(Path.Combine(_path, "saves"));
        _town.Run(1);
    }

    public void Dispose()
    {
        if (Directory.Exists(_path))
        {
            Directory.Delete(_path, true);
        }
    }

    private SaveHeader Next(long city = 1) => new() { City = city, Version = "1.0.0", SavedAt = _time++, People = 3 };

    private SavedGame Save(SaveKind kind, long city = 1) => Shown(_folder.Write(kind, _town.World, Next(city), [7]));

    private SavedGame Shown(FileMark mark) => _folder.List().Single(save => save.Path == mark.Path);

    [Theory]
    [InlineData("latium", "Rome", "Latium · Rome")]
    [InlineData("4711", "Rome", "New land 4711 · Rome")]
    [InlineData("", "", "")]
    [InlineData("atlantis", "Atlantis", "")]
    public void The_list_names_the_land_and_the_people_of_a_save(string land, string people, string words) =>
        Assert.Equal(words, SaveWords.Game(Texts.Load("en"), new SaveHeader { Land = land, Civilization = people }));

    [Fact]
    public void An_empty_computer_has_no_saves() => Assert.Empty(_folder.List());

    [Fact]
    public void The_saves_of_the_clock_turn_and_the_ones_of_the_player_stay()
    {
        var other = Save(SaveKind.Auto, 2);
        for (var i = 0; i < SaveFolder.Turning + 4; i++)
        {
            Save(SaveKind.Auto);
            Save(SaveKind.Own);
        }
        var all = _folder.List();
        Assert.Equal(SaveFolder.Turning + 1, all.Count(save => save.Kind == SaveKind.Auto));
        Assert.Equal(SaveFolder.Turning + 4, all.Count(save => save.Kind == SaveKind.Own));
        Assert.Contains(all, save => save.Path == other.Path);

        // The newest is the first, and the turning files are the last ones.
        Assert.Equal(_time - 1, all[0].Header!.SavedAt);
        Assert.Equal(all.Select(save => save.Header!.SavedAt).OrderDescending(), all.Select(save => save.Header!.SavedAt));
        Assert.Equal([7], all[0].Picture);
        Assert.Equal(SaveFolder.Turning, all.Where(save => save.Kind == SaveKind.Auto && save.Header!.City == 1).Count(save => save.Header!.SavedAt >= _time - (2 * SaveFolder.Turning)));
    }

    // The clock of a computer can go back: the winter time, or a travel, or an empty battery.
    [Fact]
    public void A_clock_that_goes_back_does_not_hide_the_newest_city()
    {
        for (var i = 0; i < SaveFolder.Turning; i++)
        {
            Save(SaveKind.Auto);
        }
        _time -= 7_200;
        List<string> written = [];
        for (var i = 0; i < 8; i++)
        {
            var save = Save(SaveKind.Auto);
            written.Add(save.Path);
            Assert.Equal(save.Path, _folder.Newest?.Path);
        }
        Assert.Equal(SaveFolder.Turning, written.Distinct().Count());
        Assert.Equal(SaveFolder.Turning, _folder.List().Count);
        Assert.Equal(Save(SaveKind.Own).Path, _folder.Newest?.Path);
    }

    [Fact]
    public void An_update_never_writes_over_the_last_save_of_the_old_version()
    {
        SavedGame Auto(string version) => Shown(_folder.Write(SaveKind.Auto, _town.World, Next() with { Version = version }, []));
        List<SavedGame> last = [];
        foreach (var version in (string[])["1.0.0", "1.1.0", "1.2.0"])
        {
            for (var i = 0; i < 9; i++)
            {
                var save = Auto(version);
                last.RemoveAll(other => other.Header!.Version == version);
                last.Add(save);
            }
        }

        // Back to an old version: it goes on from its own save, and the ones of the other versions stay.
        Auto("1.0.0");
        var files = _folder.List().Select(save => save.Header!.Version).ToArray();
        Assert.Contains(last[1].Header!.Number, _folder.List().Select(save => save.Header!.Number));
        Assert.Contains(last[2].Header!.Number, _folder.List().Select(save => save.Header!.Number));
        Assert.Contains("1.0.0", files);
        Assert.InRange(files.Length, SaveFolder.Turning, SaveFolder.Turning + 2);
    }

    [Fact]
    public void A_crash_while_a_save_is_written_leaves_the_old_save()
    {
        var good = Save(SaveKind.Own);
        File.WriteAllText($"{good.Path}{SaveFolder.Unfinished}", "half");
        Assert.Equal(good.Path, Assert.Single(_folder.List()).Path);
        Assert.Equal(_town.World.StateHash(), SaveFolder.Open(good.Path, []).World.StateHash());
    }

    [Fact]
    public void A_bad_file_shows_in_the_list_with_its_problem()
    {
        var good = Save(SaveKind.Own);
        File.WriteAllText(Path.Combine(_folder.Path, $"own-0{SaveFolder.Extension}"), "no save");
        File.WriteAllBytes(Path.Combine(_folder.Path, $"own-1{SaveFolder.Extension}"), SaveFile.Pack(Next() with { Format = 999 }, [], []));
        var all = _folder.List();
        Assert.Equal([null, SaveProblem.Newer, SaveProblem.Damaged], all.OrderBy(save => save.Problem is null ? 0 : save.Problem == SaveProblem.Newer ? 1 : 2).Select(save => save.Problem));
        Assert.Equal(good.Path, _folder.Newest?.Path);
    }

    // The header of such a file is good. Only its city has a name that this game does not know.
    [Fact]
    public void A_newer_city_does_not_open_and_the_list_then_says_that_it_is_newer()
    {
        var good = Save(SaveKind.Own);
        using var packed = new MemoryStream();
        using (var stream = new BrotliStream(packed, CompressionLevel.Fastest, true))
        {
            // The time, the next entity, the random numbers, and one store with one thing of the kind "Zeppelin".
            stream.Write([0, 18, 2, 2, 2, 2, 2, 16, .. "Zeppelin"u8, 0]);
        }
        var newer = Path.Combine(_folder.Path, $"own-1{SaveFolder.Extension}");
        File.WriteAllBytes(newer, SaveFile.Pack(Next() with { Format = SaveSteps.Newest, Number = 99 }, [], packed.ToArray()));
        Assert.Equal(newer, _folder.Newest?.Path);
        Assert.Equal(good.Path, _folder.OpenNewest([])?.Mark.Path);
        Assert.Equal(SaveProblem.Newer, _folder.List().Single(save => save.Path == newer).Problem);
        Assert.Equal(good.Path, _folder.Newest?.Path);
        Assert.False(_folder.HidesNewer);
    }

    [Fact]
    public void A_save_goes_to_another_computer_as_one_file()
    {
        var target = Path.Combine(_path, "my city.terra");
        SaveFolder.Export(Save(SaveKind.Auto).Path, target);
        var other = new SaveFolder(Path.Combine(_path, "other"));
        var came = other.Import(target);
        Assert.Equal(SaveKind.Own, came.Kind);
        Assert.Equal(_town.World.StateHash(), SaveFolder.Open(came.Path, []).World.StateHash());

        // The player brought it now, so it is the first one. Its old date stays.
        other.Write(SaveKind.Auto, _town.World, Next(2), []);
        var again = other.Import(target);
        Assert.Equal(again.Path, other.List()[0].Path);
        Assert.Equal(came.Header!.SavedAt, again.Header!.SavedAt);
        File.Delete(again.Path);
        File.Delete(other.List()[0].Path);

        File.WriteAllText(target, "no save");
        Assert.Equal(SaveProblem.Damaged, Assert.Throws<SaveException>(() => other.Import(target)).Problem);
        Assert.Single(other.List());
    }

    // Such a file opens, but the game cannot show it. In the list, it would stop each start of the game.
    [Fact]
    public void A_file_without_a_land_does_not_come_in()
    {
        Directory.CreateDirectory(_path);
        var target = Path.Combine(_path, "empty.terra");
        File.WriteAllBytes(target, SaveFile.Write(new World(1, []), Next(), []));
        Assert.Equal(SaveProblem.Damaged, Assert.Throws<SaveException>(() => _folder.Import(target)).Problem);
        Assert.Empty(_folder.List());
    }

    // Only the opening shows that the city is damaged: the header at the start of the file is good.
    [Fact]
    public void A_damaged_city_does_not_hide_the_older_good_one()
    {
        var good = Save(SaveKind.Own);
        Assert.False(_folder.HidesNewer);
        var bad = Save(SaveKind.Auto);
        var bytes = File.ReadAllBytes(bad.Path);
        bytes[^100] ^= 0x55;
        File.WriteAllBytes(bad.Path, bytes);
        var opened = _folder.OpenNewest([]);
        Assert.Equal(good.Path, opened?.Mark.Path);
        Assert.Equal(good.Path, _folder.Newest?.Path);
        Assert.True(_folder.HidesNewer);
        var shown = _folder.List()[^1];
        Assert.Equal((bad.Path, SaveProblem.Damaged), (shown.Path, shown.Problem));

        // The next save is good and the newest one, and the bad one is the first to go.
        Assert.Equal(Save(SaveKind.Auto).Path, _folder.Newest?.Path);
        Assert.False(_folder.HidesNewer);
        for (var i = 0; i < SaveFolder.Turning - 1; i++)
        {
            Save(SaveKind.Auto);
        }
        Assert.All(_folder.List(), save => Assert.Null(save.Problem));
    }

    [Fact]
    public void A_file_that_is_all_damage_is_told_too()
    {
        var bad = Save(SaveKind.Own);
        File.WriteAllText(bad.Path, "no save");
        Assert.Null(_folder.OpenNewest([]));
        Assert.True(_folder.HidesNewer);
    }

    // Without the second file, a power cut in the middle of the writing destroys the city.
    [Fact]
    public void A_write_that_cannot_start_leaves_the_old_file_as_it_is()
    {
        var (first, second) = (Save(SaveKind.Own), Save(SaveKind.Own));
        var before = File.ReadAllBytes(first.Path);
        Directory.CreateDirectory(first.Path + SaveFolder.Unfinished);
        Assert.ThrowsAny<Exception>(() => SaveFolder.Export(second.Path, first.Path));
        Assert.Equal(before, File.ReadAllBytes(first.Path));
    }

    [Fact]
    public void A_write_that_cannot_end_leaves_no_half_file()
    {
        var save = Save(SaveKind.Own);
        var target = Path.Combine(_path, "taken.terra");
        Directory.CreateDirectory(target);
        Assert.ThrowsAny<Exception>(() => SaveFolder.Export(save.Path, target));
        Assert.False(File.Exists(target + SaveFolder.Unfinished));
    }

    [Fact]
    public void A_huge_file_is_refused_before_the_game_reads_it()
    {
        Directory.CreateDirectory(_path);
        var target = Path.Combine(_path, "huge.terra");
        using (var stream = File.Create(target))
        {
            stream.SetLength(SaveFolder.LargestFile + 1);
        }
        var before = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal(SaveProblem.Damaged, Assert.Throws<SaveException>(() => _folder.Import(target)).Problem);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 1_000_000);
    }

    [Theory]
    [InlineData(30, "1 min")]
    [InlineData(754, "12 min")]
    [InlineData(7_500, "2 h 5 min")]
    public void The_playing_time_is_short(long seconds, string words) => Assert.Equal(words, SaveWords.Played(seconds));

    [Fact]
    public void The_hints_of_a_loaded_game_do_not_begin_again()
    {
        var hints = new Hints();
        hints.CameraMoved();
        var loaded = new Hints { State = hints.State };
        Assert.Equal(1, loaded.Current);
        loaded.State = "";
        Assert.Equal(1, loaded.Current);
    }
}

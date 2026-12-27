using System.IO.Compression;
using Terra.Play.Saves;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class SaverTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"terra-{Path.GetRandomFileName()}");
    private readonly SaveFolder _folder;
    private readonly SmallTown _town = new(16);
    private long _time = 1_800_000_000;

    // The first tick gives the city its knowledge. The opening of a city without it does the same, and changes the world.
    public SaverTests()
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

    [Fact]
    public void An_order_in_a_pause_is_not_on_the_disk_until_a_save_works()
    {
        var world = _town.World;
        using var saver = new Saver(_folder, null);
        Assert.False(saver.IsSafe(world));
        saver.Save(SaveKind.Auto, world, Next(), () => []);
        saver.Wait();
        Assert.True(saver.IsSafe(world));

        // The time stands still.
        OrderSystem.Give(world, new PlaceBuilding(BuildingType.Hut, 5, 5, 0));
        Assert.False(saver.IsSafe(world));

        // A copy in another place is not the save of this computer.
        saver.Save(SaveKind.Own, world, Next(), () => [], Path.Combine(_path, "copy.terra"));
        saver.Wait();
        Assert.False(saver.IsSafe(world));

        saver.Save(SaveKind.Own, world, Next(), () => []);
        saver.Wait();
        Assert.True(saver.IsSafe(world));
        world.Tick();
        Assert.False(saver.IsSafe(world));
    }

    [Fact]
    public void A_loaded_city_is_safe_until_somebody_deletes_its_file()
    {
        var file = _folder.Write(SaveKind.Own, _town.World, Next(), [7]).Path;
        var (_, world, mark) = SaveFolder.Open(file, []);
        using var saver = new Saver(_folder, (world.Moment, mark));
        Assert.True(saver.IsSafe(world));
        File.Delete(file);
        Assert.False(saver.IsSafe(world));
    }

    // The player can open the page of the knowledge in a pause, before the first tick.
    [Fact]
    public void An_old_city_knows_what_it_built_as_soon_as_it_is_open()
    {
        var town = new SmallTown(16);
        town.Building(BuildingType.BrickHouse, 5, 5);
        Assert.Null(KnowledgeRules.Of(town.World));
        var (_, world, _) = SaveFolder.Open(_folder.Write(SaveKind.Own, town.World, Next(), []).Path, []);
        Assert.True(KnowledgeRules.Knows(world, Piece.Bricks));
        Assert.Equal(Refusal.NotKnown, KnowledgeRules.Check(world, BuildingType.Temple, 0));
    }

    // The player started the game twice and opened the same city in both.
    [Fact]
    public void A_file_that_another_copy_of_the_game_wrote_over_is_not_safe()
    {
        var (mine, theirs) = (new SmallTown(16).World, new SmallTown(16).World);
        using var first = new Saver(_folder, null);
        first.Save(SaveKind.Auto, mine, Next(), () => []);
        first.Wait();
        Assert.True(first.IsSafe(mine));
        var file = first.FileOf(mine)!.Path;
        theirs.Tick();
        var other = new SaveFolder(_folder.Path);
        while (other.List().Any(save => save.Path == file && SaveFolder.Open(file, []).World.Now == 0))
        {
            other.Write(SaveKind.Auto, theirs, Next(), []);
        }
        Assert.False(first.IsSafe(mine));

        // Also when both took the same number at the same moment.
        first.Save(SaveKind.Auto, mine, Next(), () => []);
        first.Wait();
        var saved = first.FileOf(mine)!.Path;
        File.WriteAllBytes(saved, SaveFile.WithHeader(SaveFile.Write(theirs, Next(), []), _ => _folder.List().Single(save => save.Path == saved).Header!));
        Assert.False(first.IsSafe(mine));
    }

    // The wish and the wins do not change the world, so the moment of the file says nothing about them.
    [Fact]
    public void A_save_that_fails_does_not_count_the_new_choices_as_saved()
    {
        var path = Path.Combine(_path, "disk");
        using var saver = new Saver(new SaveFolder(path), null);
        Assert.Null(saver.Saved);
        saver.Save(SaveKind.Auto, _town.World, Next() with { Wish = "old" }, () => []);
        saver.Wait();
        Assert.Equal("old", saver.Saved?.Wish);
        saver.Save(SaveKind.Own, _town.World, Next() with { Wish = "copy" }, () => [], Path.Combine(_path, "copy.terra"));
        saver.Wait();
        Assert.Equal("old", saver.Saved?.Wish);

        // A file has the name of the folder, so the disk refuses.
        Directory.Delete(path, true);
        File.WriteAllText(path, "");
        saver.Save(SaveKind.Auto, _town.World, Next() with { Wish = "new" }, () => []);
        saver.Wait();
        Assert.Equal("old", saver.Saved?.Wish);
    }

    [Fact]
    public void A_picture_that_fails_never_costs_the_city()
    {
        using var saver = new Saver(_folder, null);
        saver.Save(SaveKind.Auto, _town.World, Next(), () => throw new InvalidOperationException("no card"));
        saver.Wait();
        Assert.True(saver.TryTake(out var done) && done.Error is null);
        Assert.True(saver.IsSafe(_town.World));
        Assert.Empty(_folder.Newest!.Picture);
    }

    [Fact]
    public void A_save_has_the_moment_of_the_order_and_not_the_moment_of_the_writing()
    {
        using var saver = new Saver(_folder, null);
        using var gate = new ManualResetEventSlim();
        var hash = _town.World.StateHash();
        saver.Save(SaveKind.Own, _town.World, Next(), () =>
        {
            gate.Wait();
            return [1];
        });
        Assert.True(saver.IsBusy);
        _town.World.Set(_town.World.Create(), new Position(1, 2));
        gate.Set();
        saver.Wait();
        Assert.False(saver.IsBusy);
        Assert.True(saver.TryTake(out var done) && done.Error is null && done.Kind == SaveKind.Own);
        Assert.Equal(hash, SaveFolder.Open(_folder.List().Single().Path, []).World.StateHash());
    }

    [Fact]
    public void A_full_disk_gives_an_error_and_the_next_save_can_work()
    {
        Directory.CreateDirectory(_path);
        File.WriteAllText(_folder.Path, "a file is where the folder should be");
        using var saver = new Saver(_folder, null);
        saver.Save(SaveKind.Auto, _town.World, Next(), () => []);
        saver.Wait();
        Assert.True(saver.TryTake(out var done) && done.Error is IOException);
        Assert.False(saver.IsSafe(_town.World));
        File.Delete(_folder.Path);
        saver.Save(SaveKind.Auto, _town.World, Next(), () => []);
        saver.Wait();
        Assert.True(saver.TryTake(out done) && done.Error is null);
        Assert.True(saver.IsSafe(_town.World));
    }
}

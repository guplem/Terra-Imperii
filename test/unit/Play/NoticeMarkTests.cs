using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Civilizations;
using Terra.Sim.Lives;
using Terra.Sim.Notices;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;
using Notice = Terra.Play.Words.Notice;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Tests;

/// <summary>How long a row stays, and what the ✕ and the pin of the player do.</summary>
public sealed class NoticeMarkTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();
    private NoticeList _list = new();

    private World? _world;

    // With no rules that run, a notice stays until the test ends it. Build all places before the first use.
    private World World => _world ??= _town.World.Copy([]);

    private Entity Tell(NoticeKind kind, Severity severity = Severity.Info, bool isNews = false, int count = 1, int place = 0)
    {
        var entity = World.Create();
        World.Set(entity, new RuleNotice(kind, severity, SmallTown.At(9, 9), place, count, World.Now, isNews ? World.Now + News.Lasts : 0));
        return entity;
    }

    private void Change(Entity entity, Func<RuleNotice, RuleNotice> change) => World.Set(entity, change(World.Get<RuleNotice>(entity)));

    // So many seconds of the player, at a speed of the time. A pause is the speed 0.
    private IReadOnlyList<Notice> Play(int seconds, int speed = 1)
    {
        for (var i = 0; i < seconds; i++)
        {
            for (var tick = 0; tick < speed * World.TicksPerSecond; tick++)
            {
                World.Tick();
            }
            _list.Update(World, English, speed == 0 ? 0 : 1);
        }
        return _list.Update(World, English);
    }

    [Theory]
    [InlineData(NoticeKind.FamilyCame, 60, 1)]
    [InlineData(NoticeKind.FamilyCame, 60, 4)]
    [InlineData(NoticeKind.FamilyLeft, 300, 1)]
    [InlineData(NoticeKind.FamilyLeft, 300, 4)]
    public void A_row_with_a_time_stays_so_long_at_each_speed(NoticeKind kind, int seconds, int speed)
    {
        Tell(kind, isNews: true);
        _list.Update(World, English);
        Assert.Single(Play(seconds - 2, speed));
        Assert.Empty(Play(4, speed));
    }

    [Fact]
    public void A_pause_takes_no_time_and_a_problem_has_no_end()
    {
        Tell(NoticeKind.FamilyCame, isNews: true);
        Tell(NoticeKind.NoHome, Severity.Warning);
        _list.Update(World, English);
        Assert.Equal(2, Play(600, speed: 0).Count);
        Assert.Equal("notice.NoHome", Assert.Single(Play(600)).Key);
    }

    [Fact]
    public void A_pinned_row_stays_for_an_hour_and_after_a_load()
    {
        var store = _town.Building(BuildingType.Store, 30, 30);
        Tell(NoticeKind.FamilyCame, isNews: true, place: store.Id);
        _list.TogglePin(_list.Update(World, English)[0]);
        Assert.True(Assert.Single(Play(3_600)).IsPinned);
        _list = new(_list.Marks);
        var row = Assert.Single(Play(1));
        Assert.True(row.IsPinned);
        Assert.Equal(store.Id, row.Target);

        // Without its place, it is about nothing.
        World.Destroy(store);
        Assert.Empty(Play(1));
    }

    [Fact]
    public void Only_a_row_with_a_time_has_a_pin()
    {
        Tell(NoticeKind.NoHome, Severity.Warning);
        _list.TogglePin(_list.Update(World, English)[0]);
        Assert.False(_list.Update(World, English)[0].IsPinned);
    }

    [Fact]
    public void A_removed_problem_comes_back_when_it_gets_worse()
    {
        var food = Tell(NoticeKind.LittleFood, Severity.Warning, count: 0);
        _list.Dismiss(_list.Update(World, English)[0]);
        Assert.Empty(Play(100));
        Change(food, notice => notice with { Count = 2 });
        Assert.Single(Play(1));
        _list.Dismiss(_list.Update(World, English)[0]);
        Change(food, notice => notice with { Severity = Severity.Danger });
        Assert.Single(Play(1));
        Assert.Contains(_list.All, notice => notice.Key == "notice.LittleFood");
    }

    [Fact]
    public void A_removed_problem_comes_back_when_it_ended_and_happens_again()
    {
        var home = Tell(NoticeKind.NoHome, Severity.Warning);
        _list.Dismiss(_list.Update(World, English)[0]);

        // A short end is no end: else the row would blink.
        World.Destroy(home);
        Play(10);
        home = Tell(NoticeKind.NoHome, Severity.Warning);
        Assert.Empty(Play(1));
        World.Destroy(home);
        Play(90);
        Tell(NoticeKind.NoHome, Severity.Warning);
        Assert.Single(Play(1));
    }

    [Fact]
    public void A_problem_that_ended_waits_a_minute_before_it_is_there_again()
    {
        var home = Tell(NoticeKind.NoHome, Severity.Warning);
        _list.Update(World, English);
        World.Destroy(home);
        Play(1);
        Tell(NoticeKind.NoHome, Severity.Warning);
        Assert.Empty(Play(20));
        Assert.Single(Play(60));
    }

    [Fact]
    public void News_that_is_removed_stays_away_until_it_happens_again()
    {
        var left = Tell(NoticeKind.FamilyLeft, isNews: true);
        _list.Dismiss(_list.Update(World, English)[0]);
        _list = new(_list.Marks);
        Assert.Empty(Play(30));
        Change(left, notice => notice with { Count = 2, Until = World.Now + News.Lasts });
        Assert.Single(Play(1));
    }

    [Fact]
    public void News_that_the_rules_take_back_goes_at_once()
    {
        var waits = Tell(NoticeKind.FamilyLeft, isNews: true);
        _list.Update(World, English);
        World.Destroy(waits);
        Assert.Empty(Play(1));
    }

    [Fact]
    public void A_missing_good_comes_back_at_most_once_in_ten_minutes()
    {
        var mill = _town.Building(BuildingType.Mill, 30, 30);
        Notice[] lack = [new("Mill needs wood", mill.Id, Key: "notice.site-waits") { Id = "site:1", Line = "Mill needs wood" }];
        Assert.True(lack[0].IsLack);
        _list.Merge(World, lack, 0);
        _list.Dismiss(lack[0]);
        for (var i = 0; i < 5; i++)
        {
            _list.Merge(World, [], 90);
            Assert.Empty(_list.Merge(World, lack, 1));
        }
        _list.Merge(World, [], 1);
        _list.Merge(World, [], 200);
        Assert.Single(_list.Merge(World, lack, 1));
    }

    [Fact]
    public void A_danger_comes_at_once_also_after_a_short_end()
    {
        var food = Tell(NoticeKind.LittleFood, Severity.Warning, count: 0);
        _list.Update(World, English);
        World.Destroy(food);
        Play(1);
        food = Tell(NoticeKind.LittleFood, Severity.Warning, count: 0);
        Play(5);
        Change(food, notice => notice with { Severity = Severity.Danger });
        Assert.Single(Play(1));
    }

    [Fact]
    public void A_removed_danger_comes_back_after_a_long_better_time()
    {
        var food = Tell(NoticeKind.LittleFood, Severity.Danger, count: 0);
        _list.Dismiss(_list.Update(World, English)[0]);
        Change(food, notice => notice with { Severity = Severity.Warning });
        Assert.Empty(Play(100));
        Change(food, notice => notice with { Severity = Severity.Danger });
        Assert.Single(Play(1));
    }

    [Theory]
    [InlineData(NoticeKind.HomesFull)]
    [InlineData(NoticeKind.FewTrees)]
    public void A_kept_row_goes_with_its_problem(NoticeKind kind)
    {
        var problem = Tell(kind);
        _list.Update(World, English);
        Assert.Single(Play(40, speed: 4));
        World.Destroy(problem);
        Assert.Empty(Play(1));
    }

    [Fact]
    public void A_new_day_of_losses_takes_the_place_of_the_old_one()
    {
        var old = Tell(NoticeKind.DiedOfHunger, Severity.Danger, isNews: true);
        _list.Update(World, English);
        Play(240, speed: 4);
        World.Destroy(old);
        Tell(NoticeKind.DiedOfHunger, Severity.Danger, isNews: true);
        Assert.Single(Play(1));
    }

    [Fact]
    public void A_pinned_row_finds_the_grave_for_ever_and_after_a_load()
    {
        var child = _town.Settler(20, 20);
        Tell(NoticeKind.Birth, isNews: true, place: child.Id);
        _list.TogglePin(_list.Update(World, English)[0]);
        var words = _list.All[0].Line;
        var grave = World.Create();
        World.Set(grave, new Grave(new Named(child.Id, default, 0), 0, World.Now, default, 0, 0, Civilization.Rome, false));
        World.Destroy(new(child.Id));
        Assert.Equal(grave.Id, Assert.Single(Play(1)).Target);
        Assert.Equal(grave.Id, Assert.Single(Play(1_000)).Target);
        _list = new(_list.Marks);
        var row = Assert.Single(Play(1));
        Assert.Equal((grave.Id, words), (row.Target, row.Line));
    }

    [Fact]
    public void A_removed_lack_comes_back_after_ten_minutes_when_it_ended_before()
    {
        var mill = _town.Building(BuildingType.Mill, 30, 30);
        Notice[] lack = [new("Mill needs wood", mill.Id, Key: "notice.site-waits") { Id = "site:1", Line = "Mill needs wood" }];
        _list.Merge(World, lack, 0);
        _list.Dismiss(lack[0]);
        _list.Merge(World, [], 90);
        Assert.Empty(_list.Merge(World, lack, 1));
        Assert.Single(_list.Merge(World, lack, 600));
    }

    [Fact]
    public void A_broken_text_of_marks_is_an_empty_one() => Assert.Equal("", new NoticeList("{not json").Marks);
}

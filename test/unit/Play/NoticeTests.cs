using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Tests;

public sealed class NoticeTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private void Tell(NoticeKind kind, Severity severity, int count = 1, long until = 0, int place = 0) =>
        World.Set(World.Create(), new RuleNotice(kind, severity, SmallTown.At(9, 9), place, count, World.Now, until));

    // The advice is for a quiet moment. It must not stay in the corner for the whole game.
    [Fact]
    public void Advice_about_full_homes_shows_two_minutes_of_each_season()
    {
        bool Shows(long since)
        {
            var notice = World.Create();
            World.Set(notice, new RuleNotice(NoticeKind.HomesFull, Severity.Info, SmallTown.At(9, 9), 0, 4, World.Now - since, 0));
            var isThere = CityWords.AllNotices(World, English).Count == 1;
            World.Destroy(notice);
            return isThere;
        }
        Assert.Equal((bool[])[true, true, false, false, true, false], ((long[])[0, 1_199, 1_200, Settlers.Day - 1, Settlers.Day, Settlers.Day + 1_300]).Select(Shows));
    }

    // A new workplace gets its people one second later.
    [Fact]
    public void A_remark_waits_a_moment_but_a_danger_does_not()
    {
        var list = new NoticeList();
        _town.Building(BuildingType.Mill, 30, 30, 0, (Good.Grain, 1));
        Tell(NoticeKind.Thirsty, Severity.Danger, 3);
        Assert.Equal(["notice.Thirsty"], list.Update(World, English).Select(notice => notice.Key));
        _town.WaitUntil(20);
        Assert.DoesNotContain("Mill: nobody works here", list.Update(World, English).Select(notice => notice.Text));
        _town.WaitUntil(40);
        Assert.Contains("Mill: nobody works here", list.Update(World, English).Select(notice => notice.Text));
        var other = _town.Building(BuildingType.Bakery, 10, 30);
        list.Update(World, English);
        World.Destroy(other);
        _town.WaitUntil(100);
        list.Update(World, English);
        _town.Building(BuildingType.Bakery, 10, 30);
        Assert.DoesNotContain("Bakery: nobody works here", list.Update(World, English).Select(notice => notice.Text));
    }

    [Fact]
    public void The_notice_about_clothes_says_what_to_build_next()
    {
        string Text() => CityWords.AllNotices(World, English).Single(notice => notice.Key == "notice.FewClothes").Text;
        Tell(NoticeKind.FewClothes, Severity.Warning, 3);
        Assert.EndsWith(English["notice.help.Sheepfold"], Text());
        _town.Building(BuildingType.Sheepfold, 10, 30);
        Assert.EndsWith(English["notice.help.Weaver"], Text());
        _town.Building(BuildingType.Weaver, 30, 30);
        Assert.DoesNotContain("Build", Text());
    }

    [Fact]
    public void Food_says_the_days_until_somebody_starves()
    {
        var person = _town.Settler(20, 20, needs: new(0, 900, 900, 900, 500, Good.Bread));
        _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 4));
        Tell(NoticeKind.LittleFood, Severity.Warning, 0);
        CityWords.AllNotices(World, English);
        WayOut.Wait(World);
        Assert.Equal("There is little food: for 1.0 days. Plough a small field", CityWords.AllNotices(World, English)[0].Text);
        World.Destroy(World.All<RuleNotice>()[0].Entity);
        Tell(NoticeKind.LittleFood, Severity.Danger, 1, place: person.Id);
        var hungry = CityWords.AllNotices(World, English)[0];
        Assert.Equal(("1 person is starving. Plough a small field", person.Id), (hungry.Text, hungry.Target));
    }

    [Fact]
    public void The_cold_and_the_missing_wood_are_one_message()
    {
        var person = _town.Settler(20, 20, needs: new(900, 900, 900, 0, 500, Good.Bread));
        var home = _town.Building(BuildingType.Hut, 30, 30, 0, (Good.Wood, 2));
        World.Set(home, new Household(1, false, 10, false, false));
        World.Set(person, new Resident(home.Id));
        Tell(NoticeKind.Freezing, Severity.Danger, 16, place: person.Id);
        Tell(NoticeKind.LittleFuel, Severity.Danger, 3);
        var notice = Assert.Single(CityWords.AllNotices(World, English));
        Assert.Equal(("16 people are freezing. The homes still need 13 logs. Build a chopping place", person.Id), (notice.Text, notice.Target));
        World.Set(person, new Mood(40, MoodReasons.None));
        Assert.Equal((40, Level.Bad), (CityState.Of(World).Mood, CityState.Of(World).Face));
    }

    // The rules wrote the missing logs some seconds ago. Now the store has them, and somebody must carry them.
    [Fact]
    public void People_who_freeze_do_not_ask_for_logs_that_the_city_has()
    {
        _town.Building(BuildingType.Store, 30, 30, 0, (Good.Wood, 45));
        Tell(NoticeKind.LittleFuel, Severity.Danger, 3);
        Assert.Empty(CityWords.AllNotices(World, English));
        Tell(NoticeKind.Freezing, Severity.Danger, 16);
        Assert.Equal("16 people are freezing. Their homes need wood", Assert.Single(CityWords.AllNotices(World, English)).Text);
        Assert.Equal(Level.Bad, CityState.Of(World).Fuel);
    }

    [Fact]
    public void A_notice_offers_a_building_only_when_nobody_builds_it()
    {
        var person = _town.Settler(20, 20);
        Tell(NoticeKind.NoHome, Severity.Warning, 2, place: person.Id);
        var notice = CityWords.AllNotices(World, English)[0];
        Assert.Equal(("2 people have no home. Build a hut", BuildingType.Hut, person.Id), (notice.Text, notice.Build, notice.Target));
        _town.Site(BuildingType.BrickHouse, 40, 40);
        notice = CityWords.AllNotices(World, English)[0];
        Assert.Equal(("2 people have no home", null), (notice.Text, notice.Build));

        // That house is not enough for so many.
        Tell(NoticeKind.NoHome, Severity.Danger, 40, place: person.Id);
        Assert.Equal(BuildingType.Hut, CityWords.AllNotices(World, English)[0].Build);
    }

    [Fact]
    public void A_camp_that_waits_for_its_own_wood_tells_the_player_to_cut_a_tree()
    {
        _town.Site(BuildingType.WoodCamp, 20, 20);
        _town.Run(1_000);
        Assert.Equal("Wood camp: it needs wood. Select people and right-click a tree", CityWords.Notices(World, English)[0].Text);
        _town.Building(BuildingType.WoodCamp, 40, 40);
        Assert.Equal("Wood camp: the site waits for wood", CityWords.Notices(World, English)[0].Text);
    }

    [Fact]
    public void The_numbers_at_the_top_have_the_color_of_the_notices()
    {
        var home = _town.Building(BuildingType.Hut, 20, 20);
        World.Set(home, new Household(4, false, 10, false, false));
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Wood, 8));
        foreach (var column in Enumerable.Range(20, 5))
        {
            _town.Settler(column, 30, needs: new(600, 900, 900, 900, 900, Good.Bread));
        }
        var state = CityState.Of(World);
        Assert.Equal((100, Level.Good, 160, Level.Good), (state.FoodDays, state.Food, state.FuelDays, state.Fuel));
        Assert.Equal((5, 5, Level.Low), (state.People, state.Beds, state.Homes));
        Tell(NoticeKind.LittleFood, Severity.Danger, 0);
        World.Set(store, Stock.Empty);
        Tell(NoticeKind.LittleFuel, Severity.Info, 5);
        Tell(NoticeKind.NoHome, Severity.Warning, 1);
        state = CityState.Of(World);
        Assert.Equal((Level.Bad, Level.Low, Level.Bad), (state.Food, state.Fuel, state.Homes));
    }

    [Theory]
    [InlineData(0, "0.0")]
    [InlineData(349, "3.4")]
    [InlineData(1_240, "12")]
    public void Days_are_short(int hundredths, string words) => Assert.Equal(words, CityWords.Days(English, hundredths));

    [Theory]
    [InlineData(1_240, "12 days")]
    [InlineData(299, "2.9 days")]
    [InlineData(199, "1.9 days")]
    [InlineData(100, "1.0 days")]
    [InlineData(99, "23 hours")]
    [InlineData(6, "1 hour")]
    [InlineData(0, "0 hours")]
    public void The_top_bar_and_the_notice_say_the_same_time(int hundredths, string words) => Assert.Equal(words, CityWords.HowLong(English, hundredths));
}

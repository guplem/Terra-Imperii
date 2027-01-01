using Terra.Play.Wishes;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Play.Tests.Wishes;

public sealed class WishListTests
{
    private const int Minute = 60 * World.TicksPerSecond;

    private static readonly Texts English = Texts.Load("en");

    [Fact]
    public void A_wish_is_a_row_about_the_person_who_asks_with_the_button_for_the_next_step()
    {
        var town = Autumn();
        var list = List();
        Look(town, list);
        var row = Assert.Single(Rows(town, list));
        var name = PersonWords.Name(town.World, English, row.Target);
        Assert.Equal(($"{name} and the neighbors want a market nearby", Severity.Info, Length.News, "wish:people:Market"), (row.Line, row.Severity, row.Length, row.Id));
        var step = NextSteps.Of(town.World, English, [row], row.Target, row.Id);
        Assert.Equal((StepKind.Build, "Build a market", BuildingType.Market), (step?.Kind, step?.Text, step?.Build));
        Assert.Equal(Refusal.None, Placement.Check(town.World, step!.Place!, Ownership.FirstCity));
    }

    [Fact]
    public void The_first_half_hour_brings_no_wish()
    {
        var town = PeopleWishTests.Quarter(4);
        var list = List();
        Look(town, list);
        Assert.Empty(Rows(town, list));
    }

    [Fact]
    public void One_wish_comes_in_ten_minutes_and_the_same_one_after_thirty()
    {
        var town = Autumn();
        var list = List();
        List<(string Id, long At)> told = [];
        for (var begin = town.World.Now; town.World.Now - begin < 60 * Minute; town.Run(50))
        {
            Calm(town);
            list.Update(town.World);
            told.AddRange(Rows(town, list).Select(row => (row.Id, row.Since!.Value)).Where(row => !told.Contains(row)));
        }
        Assert.InRange(told.Count, 4, 6);
        Assert.All(told.Zip(told.Skip(1)), pair => Assert.True(pair.Second.At - pair.First.At >= 10 * Minute));
        Assert.All(told.GroupBy(row => row.Id), same => Assert.All(same.Zip(same.Skip(1)), pair => Assert.True(pair.Second.At - pair.First.At >= 30 * Minute)));
    }

    // An old save has a wish with no time, and a pinned row holds its wish.
    [Theory]
    [InlineData("old")]
    [InlineData("pinned")]
    public void A_wish_that_waits_never_stops_the_next_ones(string first)
    {
        var town = Autumn();
        var shrine = PeopleWishes.Find(town.World).First(wish => wish.Build == BuildingType.Shrine);
        var (searches, minutes) = (0, first == "pinned" ? 45 : 11);
        var list = new WishList(first == "old" ? shrine.State : "", world =>
        {
            searches++;
            return Task.FromResult<IReadOnlyList<PeopleWish>>(first == "pinned" && searches == 1 ? [shrine] : PeopleWishes.Find(world));
        });
        HashSet<string> told = [];
        for (var i = 0; i < minutes * 6; i++)
        {
            Calm(town);
            list.Update(town.World, isPinned: id => first == "pinned" && id == "wish:people:Temple");
            told.UnionWith(Rows(town, list).Select(row => row.Id));
        }
        Assert.True(told.Count >= 2, string.Join(' ', told));
    }

    [Fact]
    public void When_the_asker_of_a_pinned_wish_dies_the_words_and_the_click_are_about_the_same_person()
    {
        var town = Autumn();
        var (list, rows) = (List(), new NoticeList());
        Look(town, list);
        var asker = Row().Target;
        rows.TogglePin(Row());
        town.World.Destroy(new(asker));
        town.World.Set(town.World.Create(), new Grave(new(asker, Sex.Female, 0), 0, town.World.Now, DeathCause.OldAge, 0, 0, Civilization.Rome, false, 1));
        var row = Row();
        Assert.True(row.IsPinned);
        Assert.NotEqual(asker, row.Target);
        Assert.StartsWith(PersonWords.Name(town.World, English, row.Target), row.Line, StringComparison.Ordinal);

        Notice Row() => rows.Update(town.World, English, 0, Rows(town, list)).Single(notice => notice.Key == WishList.Key);
    }

    // The list of the rows forgets a removed row that is not there. The wish must still wait.
    [Fact]
    public void A_removed_wish_comes_back_after_its_time_and_a_pinned_one_stays()
    {
        var town = Autumn();
        var (list, rows) = (List(), new NoticeList());
        Look(town, list);
        rows.Dismiss(Assert.Single(Shown()));
        Assert.Empty(Shown());
        Assert.Empty(Shown(400));
        for (var minute = 0; minute < 30; minute++)
        {
            town.Run(Minute);
            Calm(town);
        }
        Look(town, list);
        Look(town, list);
        var again = Shown();
        Assert.NotEmpty(again);
        rows.TogglePin(again[0]);
        Assert.Contains(again[0].Id, Shown(400).Select(row => row.Id));

        IReadOnlyList<Notice> Shown(double played = 0) => [.. rows.Update(town.World, English, played, Rows(town, list)).Where(row => row.Key == WishList.Key)];
    }

    [Fact]
    public void A_wish_goes_away_when_the_site_stands_and_the_thanks_come_once()
    {
        var town = Autumn();
        var list = List();
        Look(town, list);
        var place = Assert.Single(Rows(town, list)).Place!;
        var site = town.Site(place.Type, place.Column, place.Row);
        town.World.Set(site, place);
        Look(town, list);
        Assert.Empty(Rows(town, list));

        // The save keeps the wish until its thanks.
        list = List(list.State);
        Look(town, list);
        Assert.Empty(Rows(town, list));
        town.World.Remove<Site>(site);
        Serve(town, home => home with { HasMarket = true });
        Assert.Null(list.Update(town.World, canThank: false));
        town.Run(10);
        Look(town, list);
        var thanks = Assert.Single(Rows(town, list));
        Assert.Equal((WishList.ThanksKey, site.Id, Length.Moment), (thanks.Key, thanks.Target, thanks.Length));
        Assert.EndsWith("have a market near home now.", thanks.Line, StringComparison.Ordinal);
        list = List(list.State);
        for (var i = 0; i < 5; i++)
        {
            Assert.Null(list.Update(town.World));
            town.Run(10);
        }
    }

    // Nobody told the player, so a thank you would come from nowhere.
    [Fact]
    public void A_building_that_nobody_asked_for_brings_no_thanks()
    {
        var town = PeopleWishTests.Quarter(4);
        var market = PeopleWishes.Find(town.World).First(wish => wish.Build == BuildingType.Market);
        var list = List();
        Look(town, list);
        town.World.Set(town.Building(market.Build, market.Place.Column, market.Place.Row), market.Place);
        PeopleWishTests.Describe(town);
        for (var i = 0; i < 5; i++)
        {
            Assert.Null(list.Update(town.World));
            town.Run(10);
        }
    }

    // Each log is for the fires then.
    [Fact]
    public void With_too_little_wood_for_the_winter_nobody_asks_for_a_building()
    {
        var town = Autumn(wood: 0);
        var list = List();
        Look(town, list);
        Assert.Empty(Rows(town, list));
        town.Building(BuildingType.Store, 38, 38, 0, (Good.Wood, 200));
        Look(town, list);
        Assert.NotEmpty(Rows(town, list));
    }

    [Theory]
    [InlineData(100, true)]
    [InlineData(151, false)]
    public void The_notice_about_far_water_silences_the_wish_for_a_well(int metres, bool isTold)
    {
        var town = Autumn();
        Serve(town, home => home with { WaterMetres = metres });
        var well = PeopleWishes.Find(town.World).Where(wish => wish.Build == BuildingType.DugWell).ToArray();
        Assert.Single(well);
        var list = new WishList("", _ => Task.FromResult<IReadOnlyList<PeopleWish>>(well));
        Look(town, list);
        Assert.Equal(isTold, Rows(town, list).Length > 0);
    }

    [Fact]
    public void People_with_a_worse_trouble_ask_for_nothing()
    {
        var town = Autumn();
        var list = List();
        Look(town, list);
        town.Run(10);
        foreach (var (person, mood) in town.World.All<Mood>())
        {
            town.World.Set(person, mood with { Reasons = new(mood.Reasons.Items.Append(new(MoodCause.Cold, -35))) });
        }
        list.Update(town.World);
        Assert.Empty(Rows(town, list));
    }

    // The player builds at the good place while the search still looks at the world of a moment before.
    [Fact]
    public void When_something_takes_the_place_the_wish_gets_another_one()
    {
        var town = Autumn();
        var list = List();
        Look(town, list);
        var place = Assert.Single(Rows(town, list)).Place!;
        town.World.Set(town.Building(BuildingType.Store, place.Column, place.Row), place with { Type = BuildingType.Store });
        town.Run(200);
        Calm(town);
        Look(town, list);
        var moved = Assert.Single(Rows(town, list)).Place!;
        Assert.NotEqual(place, moved);
        Assert.Equal(Refusal.None, Placement.Check(town.World, moved, Ownership.FirstCity));
    }

    // An older save has only the wish that the player followed, and a mark when the plate was closed.
    [Theory]
    [InlineData("")]
    [InlineData("-")]
    public void The_followed_wish_of_an_old_save_is_a_row_and_still_gets_its_thanks(string mark)
    {
        var town = Autumn();
        var shrine = PeopleWishes.Find(town.World).First(wish => wish.Build == BuildingType.Shrine);
        var list = List(mark + shrine.State);
        Assert.Equal(mark + shrine.State, list.State);
        Look(town, list);
        Assert.Contains("wish:people:Temple", Rows(town, list).Select(row => row.Id));
        town.World.Set(town.Building(shrine.Build, shrine.Place.Column, shrine.Place.Row), shrine.Place);
        Serve(town, home => home with { HasTemple = true });
        Look(town, list);
        Assert.Contains(WishList.ThanksKey, Rows(town, list).Select(row => row.Key));
    }

    // Another version can write another text, or a person can change the file.
    [Theory]
    [InlineData("Nothing")]
    [InlineData("City")]
    [InlineData("people:Market")]
    [InlineData("people:Bakery|3|1,1,0|2|")]
    [InlineData("people:Market|3|1,1,9|2|")]
    [InlineData("x@people:Market;;@;5!City;5@comfort:Nothing")]
    public void A_strange_wish_of_a_save_goes_away(string kept)
    {
        var list = List(kept);
        Look(PeopleWishTests.Quarter(4), list);
        Assert.Equal("", list.State);
    }

    // The search beside the picture gives the same as the one that a test runs at once.
    [Fact]
    public async Task The_search_runs_beside_the_game()
    {
        var town = Autumn();
        var list = new WishList();
        for (var i = 0; i < 400 && Rows(town, list).Length == 0; i++)
        {
            list.Update(town.World);
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
        Assert.Single(Rows(town, list));
    }

    [Fact]
    public void A_building_that_helps_too_few_homes_does_not_hold_the_wish_for_ever()
    {
        var town = PeopleWishTests.Quarter(4);
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.Market);

        // It looks near, but the homes do not use it.
        var market = town.Building(BuildingType.Market, 12, 20);
        wish = wish.Judge(town.World).Look(town.World);
        Assert.Equal(market.Id, wish.New);
        town.World.Destroy(market);
        Assert.Equal(0, wish.Judge(town.World).Look(town.World).New);
        market = town.Building(BuildingType.Market, 12, 20);
        wish = wish.Judge(town.World).Look(town.World);
        town.Run(701);
        foreach (var (home, household) in town.World.All<Household>())
        {
            town.World.Set(home, household with { HasMarket = false });
        }
        wish = wish.Judge(town.World).Look(town.World);
        Assert.Equal((0, market.Id), (wish.New, Assert.Single(wish.Small)));
        Assert.Equal(0, wish.Judge(town.World).Look(town.World).New);
    }

    // A family can come long after the house is ready.
    [Fact]
    public void A_late_family_still_says_thank_you()
    {
        var town = PeopleWishTests.Quarter(4);
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.TimberHouse);
        var house = town.Building(BuildingType.TimberHouse, 40, 40);
        wish = wish.Judge(town.World).Look(town.World);
        for (var i = 0; i < 900; i++)
        {
            town.World.Tick();
            town.World.Remove<Household>(house);
        }
        town.World.Set(house, new Household(1, false, 0, false, false));
        wish = wish.Look(town.World);
        Assert.Equal((house.Id, true), (wish.New, wish.IsDone(town.World)));
    }

    private static WishList List(string kept = "") => new(kept, world => Task.FromResult(PeopleWishes.Find(world)));

    private static Notice[] Rows(SmallTown town, WishList list) => [.. list.Notices(town.World, English)];

    // The first moment after the first half hour, which is the first autumn.
    private static SmallTown Autumn(int wood = 200)
    {
        var town = PeopleWishTests.Quarter(4, from: 2 * Calendar.TicksPerSeason);
        if (wood > 0)
        {
            town.Building(BuildingType.Store, 38, 38, 0, (Good.Wood, wood));
        }
        return town;
    }

    // Nobody eats in this small town.
    private static void Calm(SmallTown town)
    {
        foreach (var (person, _) in town.World.All<Sim.Living.Needs>())
        {
            town.World.Set(person, Sim.Living.Needs.Fresh);
        }
        town.Run(MoodSystem.Interval + 1);
    }

    private static void Serve(SmallTown town, Func<Household, Household> change)
    {
        foreach (var (home, household) in town.World.All<Household>())
        {
            town.World.Set(home, change(household));
        }
    }

    // One look starts the search, and the next one takes the answer.
    private static void Look(SmallTown town, WishList list)
    {
        for (var i = 0; i < 3; i++)
        {
            list.Update(town.World);
            town.Run(10);
        }
        list.Update(town.World);
    }
}

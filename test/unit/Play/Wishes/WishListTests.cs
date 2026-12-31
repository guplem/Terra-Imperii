using Terra.Play.Wishes;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Moods;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests.Wishes;

public sealed class WishListTests
{
    private static readonly Texts English = Texts.Load("en");

    [Fact]
    public void The_plate_offers_two_wishes_of_the_people()
    {
        var town = PeopleWishTests.Quarter(4);
        var list = List();
        list.Update(town.World);
        Assert.False(list.IsReady);
        Look(town, list);
        Assert.True(list.IsReady);
        Assert.Equal(["people:DugWell", "people:Market"], list.Offers.Take(2).Select(wish => wish.Key));
        Assert.Equal(WishList.Most, list.Offers.Count);
        Assert.Null(list.Followed);
    }

    // The achievements have their own page.
    [Fact]
    public void With_no_wish_of_the_people_there_is_no_offer()
    {
        var town = PeopleWishTests.Quarter(1);
        var list = new WishList("", _ => Task.FromResult<IReadOnlyList<PeopleWish>>([]));
        Look(town, list);
        Assert.True(list.IsReady);
        Assert.Empty(list.Offers);
    }

    [Fact]
    public void A_wish_that_comes_true_is_told_once_and_another_one_takes_its_place()
    {
        var town = PeopleWishTests.Quarter(4);
        var list = List();
        Look(town, list);
        var well = (PeopleWish)list.Offers[0];
        list.Follow(well);
        town.World.Set(town.Building(well.Build, well.Place.Column, well.Place.Row), well.Place);
        PeopleWishTests.Describe(town);
        Assert.Equal(well.Key, list.Update(town.World)?.Key);
        Assert.Null(list.Followed);
        town.Run(10);
        Assert.Null(list.Update(town.World));
        town.Run(200);
        Look(town, list);
        Assert.Equal(["people:Market", "people:Shrine"], list.Offers.Take(2).Select(wish => wish.Key));
    }

    // The homes look around once in a minute, so a new building stands there for a while before they use it.
    // The player closed the plate, so nobody would read the thanks.
    [Fact]
    public void A_closed_plate_keeps_the_thanks_until_the_player_opens_it()
    {
        var town = PeopleWishTests.Quarter(4);
        var list = List();
        Look(town, list);
        var well = (PeopleWish)list.Offers[0];
        town.World.Set(town.Building(well.Build, well.Place.Column, well.Place.Row), well.Place);
        PeopleWishTests.Describe(town);
        for (var i = 0; i < 3; i++)
        {
            Assert.Null(list.Update(town.World, canThank: false));
            town.Run(10);
        }
        Assert.Contains(well.Key, list.Offers.Select(wish => wish.Key));
        Assert.Equal(well.Key, list.Update(town.World)?.Key);
    }

    [Fact]
    public void A_ready_building_keeps_its_wish_until_the_families_use_it()
    {
        var town = PeopleWishTests.Quarter(4);
        var list = List();
        Look(town, list);
        var well = (PeopleWish)list.Offers[0];
        list.Follow(well);
        town.World.Set(town.Building(well.Build, well.Place.Column, well.Place.Row), well.Place);
        town.Run(200);
        Look(town, list);
        var ready = Assert.IsType<PeopleWish>(list.Followed);
        Assert.Equal(well.Place, ready.Place);
        Assert.Equal((true, 0.9f), (ready.IsPossible(town.World), ready.Share(town.World)));
        Assert.Contains("it is ready", WishWords.Words(town.World, English, ready), StringComparison.Ordinal);
        PeopleWishTests.Describe(town);
        Assert.Equal(well.Key, list.Update(town.World)?.Key);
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

    [Fact]
    public void In_a_hard_time_the_wishes_are_quiet_and_come_back_later()
    {
        var town = PeopleWishTests.Quarter(4);
        var list = List();
        Look(town, list);
        var well = list.Offers[0];
        list.Follow(well);
        town.Run(10);
        var moods = town.World.All<Mood>().ToArray();
        foreach (var (person, mood) in moods)
        {
            town.World.Set(person, mood with { Reasons = new(mood.Reasons.Items.Append(new(MoodCause.Cold, -35))) });
        }
        list.Update(town.World);
        Assert.Null(list.Followed);
        Assert.Empty(list.Offers.OfType<PeopleWish>());
        Assert.Equal(well.State, list.State);

        // It comes true now, but cold people do not feast.
        var place = ((PeopleWish)well).Place;
        town.World.Set(town.Building(place.Type, place.Column, place.Row), place);
        foreach (var (home, household) in town.World.All<Household>())
        {
            town.World.Set(home, household with { WaterMetres = 5 });
        }
        for (var i = 0; i < 2; i++)
        {
            town.Run(10);
            foreach (var (person, mood) in moods)
            {
                town.World.Set(person, mood with { Reasons = new(mood.Reasons.Items.Append(new(MoodCause.Cold, -35))) });
            }
            Assert.Null(list.Update(town.World));
        }
        foreach (var (person, mood) in moods)
        {
            town.World.Set(person, mood);
        }
        town.Run(10);
        Assert.Equal(well.Key, list.Update(town.World)?.Key);
    }

    [Fact]
    public void A_wish_of_a_save_waits_for_the_end_of_a_hard_time()
    {
        var town = PeopleWishTests.Quarter(4);
        var state = StateOf(town, BuildingType.Market);
        var list = List(state);
        var moods = town.World.All<Mood>().ToArray();
        foreach (var (person, mood) in moods)
        {
            town.World.Set(person, mood with { Reasons = new(mood.Reasons.Items.Append(new(MoodCause.Cold, -35))) });
        }
        list.Update(town.World);
        list.Update(town.World);
        Assert.Equal((true, null, state), (list.IsReady, list.Followed, list.State));
        town.Run(210);
        Look(town, list);
        Assert.Equal("people:Market", list.Followed?.Key);
    }

    [Fact]
    public void A_wish_of_a_save_is_one_of_the_offers()
    {
        var town = PeopleWishTests.Quarter(4);
        var list = List(StateOf(town, BuildingType.Shrine));
        Look(town, list);
        list.Leave();
        Assert.Contains("people:Shrine", list.Offers.Select(wish => wish.Key));
    }

    // The player builds at the good place while the search still looks at the world of a moment before.
    [Fact]
    public void An_old_search_does_not_take_the_wish_away()
    {
        var town = PeopleWishTests.Quarter(4);
        var market = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.Market);
        List<TaskCompletionSource<IReadOnlyList<PeopleWish>>> searches = [];
        var list = new WishList("", _ =>
        {
            searches.Add(new());
            return searches[^1].Task;
        });
        list.Update(town.World);
        searches[0].SetResult([market]);
        town.Run(210);
        Look(town, list);
        list.Follow(Assert.Single(list.Offers.OfType<PeopleWish>()));
        town.World.Set(town.Building(BuildingType.Store, market.Place.Column, market.Place.Row), market.Place with { Type = BuildingType.Store });
        searches[1].SetResult([market]);
        Look(town, list);
        Assert.Equal("people:Market", list.Followed?.Key);
        town.Run(210);
        list.Update(town.World);
        searches[2].SetResult([]);
        Look(town, list);
        Assert.Null(list.Followed);
    }

    // The player leaves just after the building is ready, and the thanks wait for the next game.
    [Theory]
    [InlineData(BuildingType.DugWell)]
    [InlineData(BuildingType.Market)]
    [InlineData(BuildingType.TimberHouse)]
    public void A_loaded_game_still_gives_the_thanks_for_a_building_that_is_just_ready(BuildingType type)
    {
        var town = PeopleWishTests.Quarter(4);
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == type);
        var state = wish.State;
        town.World.Set(town.Building(type, wish.Place.Column, wish.Place.Row), wish.Place);
        var list = List(state);
        PeopleWish? granted = null;
        for (var i = 0; i < 130 && granted is null; i++)
        {
            granted = list.Update(town.World);
            Assert.True(granted is not null || i < 2 || list.Followed?.Key == wish.Key);
            town.Run(10);
        }
        Assert.Equal(wish.Key, granted?.Key);
    }

    // The last hut is gone, and its better home is still a site.
    [Fact]
    public void A_loaded_game_keeps_the_wish_of_a_family_without_a_hut()
    {
        var town = PeopleWishTests.Quarter(1);
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.TimberHouse);
        town.World.Destroy(new(wish.Homes[0]));
        town.Site(BuildingType.TimberHouse, 30, 30);
        var list = List(wish.State);
        Look(town, list);
        Assert.Equal(wish.Key, list.Followed?.Key);
    }

    // A save from before the houses of timber.
    [Fact]
    public void An_old_wish_for_a_brick_house_does_not_stand_beside_the_same_wish_for_timber()
    {
        var town = PeopleWishTests.Quarter(4);
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.TimberHouse) with { Build = BuildingType.BrickHouse };
        var list = List(wish.State);
        Look(town, list);
        Look(town, list);
        Assert.Equal(wish.Key, list.Followed?.Key);
        Assert.Single(list.Offers.Select(offer => WishWords.Title(English, offer)), WishWords.Title(English, wish));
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

    [Fact]
    public void In_a_pause_the_first_search_still_ends()
    {
        var town = PeopleWishTests.Quarter(4);
        var search = new TaskCompletionSource<IReadOnlyList<PeopleWish>>();
        var list = new WishList(StateOf(town, BuildingType.Market), _ => search.Task);
        list.Update(town.World);
        list.Update(town.World);
        Assert.False(list.IsReady);
        search.SetResult(PeopleWishes.Find(town.World));
        list.Update(town.World);
        Assert.Equal((true, "people:Market"), (list.IsReady, list.Followed?.Key));
    }

    [Fact]
    public void When_something_takes_the_place_the_wish_gets_another_one()
    {
        var town = PeopleWishTests.Quarter(4);
        var list = List();
        Look(town, list);
        var market = (PeopleWish)list.Offers[1];
        list.Follow(market);
        town.World.Set(town.Building(BuildingType.Store, market.Place.Column, market.Place.Row), market.Place with { Type = BuildingType.Store });
        Assert.False(market.IsPossible(town.World));
        town.Run(200);
        Look(town, list);
        var moved = Assert.IsType<PeopleWish>(list.Followed);
        Assert.NotEqual(market.Place, moved.Place);
        Assert.True(moved.IsPossible(town.World));
    }

    [Fact]
    public void A_loaded_game_goes_on_with_the_wish_that_the_player_followed()
    {
        var town = PeopleWishTests.Quarter(4);
        var kept = StateOf(town, BuildingType.Shrine);
        var list = List(kept);
        Assert.Equal(kept, list.State);
        Look(town, list);
        Assert.Equal("people:Shrine", list.Followed?.Key);
        Assert.Equal(kept, list.State);
        list.Leave();
        Assert.Equal("", list.State);
        Assert.Null(list.Followed);
    }

    // Another version can write another text, or a person can change the file.
    [Theory]
    [InlineData("Nothing")]

    // An older game offered an achievement here.
    [InlineData("City")]
    [InlineData("people:Market")]
    [InlineData("people:Bakery|3|1,1,0|2|")]
    [InlineData("people:Market|3|1,1,9|2|")]
    [InlineData("people:Market|x|y|z|")]
    public void A_strange_wish_of_a_save_goes_away(string kept)
    {
        var list = List(kept);
        Look(PeopleWishTests.Quarter(4), list);
        Assert.Equal(("", null), (list.State, list.Followed));
    }

    // The search beside the picture gives the same as the one that a test runs at once.
    [Fact]
    public async Task The_search_runs_beside_the_game()
    {
        var town = PeopleWishTests.Quarter(4);
        var list = new WishList();
        for (var i = 0; i < 400 && list.Offers.OfType<PeopleWish>().Count() < 2; i++)
        {
            list.Update(town.World);
            await Task.Delay(5, TestContext.Current.CancellationToken);
            town.Run(10);
        }
        Assert.Equal(2, list.Offers.OfType<PeopleWish>().Count());
    }

    private static string StateOf(SmallTown town, BuildingType type) => PeopleWishes.Find(town.World).First(wish => wish.Build == type).State;

    private static WishList List(string kept = "") => new(kept, world => Task.FromResult(PeopleWishes.Find(world)));

    // One look starts the search, and the next one takes the answer.
    private static void Look(SmallTown town, WishList list)
    {
        for (var i = 0; i < 2; i++)
        {
            list.Update(town.World);
            town.Run(10);
        }
        list.Update(town.World);
    }

    // The first half hour belongs to the lessons, and each log of the first late autumn is for the winter.
    [Theory]
    [InlineData(0, false)]
    [InlineData(17_990, false)]
    [InlineData(18_000, true)]
    [InlineData(22_500, false)]
    [InlineData(27_000, true)]
    public void The_wishes_have_their_time(int now, bool isTime)
    {
        var town = new SmallTown();
        town.WaitUntil(now);
        Assert.Equal(isTime, WishList.IsTime(town.World));
    }
}

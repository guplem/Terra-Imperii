using Terra.Play.Wishes;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Moods;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Wishes;

public sealed class PeopleWishTests
{
    private static readonly Texts English = Texts.Load("en");

    [Fact]
    public void Families_with_water_far_away_want_a_well_at_a_place_that_really_helps_them()
    {
        var town = Quarter(4);
        var wish = Assert.Single(PeopleWishes.Find(town.World), item => item.Build == BuildingType.DugWell);
        Assert.Equal(Refusal.None, Placement.Check(town.World, wish.Place, Ownership.FirstCity));
        Assert.DoesNotContain(MoodCause.WaterNear, Mood.Of(town.World, new(wish.Asker)).Reasons.Items.Select(reason => reason.Cause));
        Assert.Contains(PersonWords.Name(town.World, English, wish.Asker), WishWords.Words(town.World, English, wish), StringComparison.Ordinal);
        Assert.Equal(("Water near home", "0/2"), (WishWords.Title(English, wish), wish.Way(town.World).Text));

        // The rules agree: with the well at this place, each of these homes has water near.
        var site = town.Site(wish.Build, wish.Place.Column, wish.Place.Row);
        town.World.Set(site, wish.Place);
        wish = wish.Judge(town.World).Look(town.World);
        Assert.True(wish.IsPossible(town.World));
        Assert.Contains("the site waits for", WishWords.Words(town.World, English, wish), StringComparison.Ordinal);
        Assert.Equal(0, wish.Share(town.World));
        town.World.Set(site, new Stock(wish.Place.Kind.Cost));
        Assert.Equal(0.45f, wish.Share(town.World), 2);
        town.World.Remove<Site>(site);
        Describe(town);
        Assert.All(wish.Homes, home => Assert.True(town.World.Get<Household>(new(home)).WaterMetres <= MoodSystem.NearWater));
        Assert.True(wish.IsDone(town.World));
        Assert.Equal(1, wish.Share(town.World));
        Assert.DoesNotContain(PeopleWishes.Find(town.World), item => item.Build == BuildingType.DugWell);
    }

    [Theory]
    [InlineData(BuildingType.Market)]
    [InlineData(BuildingType.Shrine)]
    public void A_place_of_the_quarter_serves_the_homes_that_ask(BuildingType type)
    {
        var town = Quarter(4);
        var wish = Assert.Single(PeopleWishes.Find(town.World), item => item.Build == type);
        town.World.Set(town.Building(type, wish.Place.Column, wish.Place.Row), wish.Place);
        Assert.False(wish.IsDone(town.World));
        Describe(town);
        Assert.All(wish.Homes, home => Assert.True(town.World.Get<Household>(new(home)) is var near && (type == BuildingType.Shrine ? near.HasTemple : near.HasMarket)));
        Assert.True(wish.IsDone(town.World));
    }

    [Fact]
    public void Open_ground_is_better_than_a_place_with_trees()
    {
        var town = Quarter(4);
        var before = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.Market).Place;
        town.Tree(before.Column, before.Row);
        var after = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.Market).Place;
        Assert.NotEqual(before, after);
        Assert.DoesNotContain(new Cell(before.Column, before.Row), after.Cells());

        // With trees everywhere, they must fall first.
        for (var i = 0; i < 64 * 64; i++)
        {
            town.Tree(i % 64, i / 64);
        }
        Assert.Contains(PeopleWishes.Find(town.World), item => item.Build == BuildingType.Market);
    }

    [Fact]
    public void Two_homes_want_a_well_but_not_a_temple_only_for_them()
    {
        Assert.Equal([BuildingType.DugWell, BuildingType.TimberHouse], PeopleWishes.Find(Quarter(2).World).Select(wish => wish.Build));
    }

    [Fact]
    public void A_better_home_is_a_wish_until_one_more_family_lives_in_one()
    {
        var town = Quarter(1);
        var wish = Assert.Single(PeopleWishes.Find(town.World));
        Assert.Equal(BuildingType.TimberHouse, wish.Build);
        var house = town.Building(BuildingType.TimberHouse, 50, 50);
        Assert.False(wish.IsDone(town.World));

        // The new house is empty, so a family will move there. Nobody asks for a second one.
        Assert.Empty(PeopleWishes.Find(town.World));
        town.World.Set(new(wish.Asker), new Resident(house.Id));
        Describe(town);
        Assert.True(wish.IsDone(town.World));
        Assert.Empty(PeopleWishes.Find(town.World));
    }

    [Fact]
    public void A_lost_brick_house_does_not_make_the_next_one_worth_nothing()
    {
        var town = Quarter(4);
        var house = town.Building(BuildingType.TimberHouse, 40, 40);
        var family = town.World.All<Resident>()[0].Entity;
        town.World.Set(family, new Resident(house.Id));

        // Only until the first family lives there, because the neighbors would follow.
        while (!town.World.Has<Household>(house))
        {
            town.World.Tick();
        }
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.TimberHouse);
        town.World.Destroy(house);
        town.World.Set(family, new Resident(town.Building(BuildingType.TimberHouse, 40, 50).Id));
        Describe(town);
        Assert.True(wish.IsDone(town.World));
    }

    [Fact]
    public void A_brick_house_that_a_family_leaves_and_takes_again_is_no_gift()
    {
        var town = Quarter(4);
        var house = town.Building(BuildingType.TimberHouse, 40, 40);
        town.World.Set(house, new Household(1, false, 0, false, false));
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.TimberHouse);
        town.World.Remove<Household>(house);
        Assert.Equal(0, wish.Judge(town.World).Look(town.World).New);
        town.World.Set(house, new Household(1, false, 0, false, false));
        Assert.False(wish.Judge(town.World).Look(town.World).IsDone(town.World));
    }

    // The walk is a little shorter than the straight way between the middles.
    [Fact]
    public void A_well_that_is_near_from_door_to_door_is_the_gift()
    {
        var near = 0;
        for (var away = 24; away < 38; away++)
        {
            var town = Quarter(2);
            var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.DugWell);
            var home = town.World.Get<Building>(new(wish.Homes[0]));
            var well = town.Building(BuildingType.DugWell, home.Column, home.Row + away);

            // The door looks at the homes.
            town.World.Set(well, town.World.Get<Building>(well) with { Turn = 2 });
            Describe(town);
            if (wish.IsDone(town.World))
            {
                near++;
                Assert.Equal(well.Id, wish.Judge(town.World).Look(town.World).New);
            }
        }
        Assert.InRange(near, 1, 13);
    }

    [Fact]
    public void A_well_behind_a_river_is_no_answer()
    {
        // The well is only some metres away, but nobody can walk there.
        var town = Quarter(4, (_, r) => r is >= 26 and <= 28 ? Ground.River : Ground.Grass);
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.DugWell);
        var site = town.Site(BuildingType.DugWell, 15, 31);
        wish = wish.Judge(town.World).Look(town.World);
        Assert.Null(wish.Site(town.World));
        town.World.Remove<Site>(site);
        Assert.Equal(0, wish.Judge(town.World).Look(town.World).New);
    }

    [Fact]
    public void The_words_count_the_homes_that_lack_it_now()
    {
        var town = Quarter(3);
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.TimberHouse);
        Assert.Contains("3 homes are still simple", WishWords.Words(town.World, English, wish), StringComparison.Ordinal);
        town.World.Set(town.Building(BuildingType.Hut, 30, 30), new Household(1, false, 0, false, false));
        Assert.Contains("4 homes are still simple", WishWords.Words(town.World, English, wish), StringComparison.Ordinal);
    }

    [Fact]
    public void Homes_far_from_each_other_do_not_make_the_search_long()
    {
        var town = new SmallTown(size: 200);
        foreach (var (column, row) in ((int, int)[])[(20, 20), (170, 20), (95, 170)])
        {
            var hut = town.Building(BuildingType.Hut, column, row);
            var person = town.Person(column, row + 5);
            town.World.Set(person, Sim.Living.Needs.Fresh);
            town.World.Set(person, new Resident(hut.Id));
        }
        Describe(town);
        town.Run(MoodSystem.Interval + 1);
        var before = GC.GetAllocatedBytesForCurrentThread();
        Assert.DoesNotContain(PeopleWishes.Find(town.World), wish => wish.Build == BuildingType.DugWell);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 60_000_000);
    }

    // The last goal is a market or a temple, so the first search comes just after it is ready.
    [Theory]
    [InlineData(BuildingType.DugWell)]
    [InlineData(BuildingType.Market)]
    [InlineData(BuildingType.Shrine)]
    public void Nobody_asks_for_a_building_that_is_just_ready(BuildingType type)
    {
        var town = Quarter(4);
        var place = PeopleWishes.Find(town.World).First(item => item.Build == type).Place;
        town.World.Set(town.Building(type, place.Column, place.Row), place);
        Assert.DoesNotContain(PeopleWishes.Find(town.World), item => item.Build == type);
    }

    // The player gives the order "Replace", so the hut of the family goes away before its better home is ready.
    [Fact]
    public void A_family_whose_hut_becomes_a_brick_house_keeps_its_wish()
    {
        var town = Quarter(1);
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.TimberHouse);
        town.World.Destroy(new(wish.Homes[0]));
        Assert.False(wish.IsGone(town.World));
        var site = town.Site(BuildingType.TimberHouse, 30, 30);
        Assert.False(wish.IsGone(town.World));
        town.World.Remove<Site>(site);
        wish = wish.Judge(town.World).Look(town.World);
        Assert.Equal(site.Id, wish.New);
        Describe(town);
        Assert.True(wish.IsDone(town.World));
    }

    [Fact]
    public void A_road_beside_the_place_is_no_problem()
    {
        var town = Quarter(4);
        var before = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.Market).Place;
        for (var row = before.Row - 1; row <= before.Row + before.Rows; row++)
        {
            town.Building(BuildingType.Road, before.Column - 1, row);
            town.Building(BuildingType.Road, before.Column + before.Columns, row);
        }
        Assert.Equal(Refusal.None, Placement.Check(town.World, before, Ownership.FirstCity));
        Assert.Equal(before, PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.Market).Place);
    }

    [Theory]
    [InlineData(BuildingType.Well)]
    [InlineData(BuildingType.Market)]
    [InlineData(BuildingType.Temple)]
    [InlineData(BuildingType.BrickHouse)]
    public void Another_people_wishes_for_its_own_building(BuildingType type)
    {
        var town = Quarter(4);
        town.World.Set(town.World.All<Land>()[0].Entity, new Culture(Civilization.Egypt));
        Learn(town);
        var wish = Assert.Single(PeopleWishes.Find(town.World), item => item.Build == type);
        Assert.Equal(Civilization.Egypt, wish.Place.Builders);
        Assert.True(wish.IsPossible(town.World));
    }

    // The plate shows the place and gives the building, so such a wish would only end in a refusal.
    [Fact]
    public void Nobody_wishes_for_a_building_that_the_city_must_learn_first()
    {
        var town = Quarter(4, isSkilled: false);
        var before = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal([BuildingType.DugWell, BuildingType.Shrine], PeopleWishes.Find(town.World).Select(wish => wish.Build));

        // It must not try each place of the quarter, because all of them would be refused.
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 1_000_000);
        Learn(town);
        Assert.Contains(BuildingType.Market, PeopleWishes.Find(town.World).Select(wish => wish.Build));
    }

    [Fact]
    public void People_in_trouble_have_no_other_wish()
    {
        var town = Quarter(4);
        foreach (var (person, mood) in town.World.All<Mood>())
        {
            town.World.Set(person, mood with { Reasons = new(mood.Reasons.Items.Append(new(MoodCause.Hungry, -35))) });
        }
        Assert.Empty(PeopleWishes.Find(town.World));
    }

    [Fact]
    public void With_no_place_for_the_building_there_is_no_wish()
    {
        // The homes stand on a small island of grass.
        var town = Quarter(4, (c, r) => c is >= 9 and <= 28 && r is >= 9 and <= 17 ? Ground.Grass : Ground.River);
        Assert.DoesNotContain(PeopleWishes.Find(town.World), wish => wish.Build is BuildingType.Shrine or BuildingType.Market);
    }

    [Fact]
    public void A_neighbor_speaks_when_the_first_one_is_gone_and_with_nobody_the_wish_goes()
    {
        var town = Quarter(4);
        var wish = PeopleWishes.Find(town.World).First(item => item.Build == BuildingType.DugWell);
        town.World.Destroy(new(wish.Asker));
        Assert.NotEqual(0, wish.Speaker(town.World));
        foreach (var (person, _) in town.World.All<Citizen>())
        {
            town.World.Destroy(person);
        }
        Describe(town);
        Assert.Equal(0, wish.Speaker(town.World));
        Assert.True(wish.IsGone(town.World));
        Assert.StartsWith("A neighbor and", WishWords.Thanks(town.World, English, wish), StringComparison.Ordinal);
    }

    [Fact]
    public void Each_wish_has_words_in_each_language()
    {
        var town = Quarter(4);
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            foreach (var wish in PeopleWishes.Find(town.World))
            {
                foreach (var words in (string[])[WishWords.Title(texts, wish), WishWords.Words(town.World, texts, wish), WishWords.Thanks(town.World, texts, wish)])
                {
                    Assert.DoesNotMatch(@"wish\.|\{|\[", words);
                }
            }
        }
    }

    // Huts in a row, each with one adult, and no water near. The city knows how to build everything.
    internal static SmallTown Quarter(int huts, Func<int, int, Ground>? ground = null, bool isSkilled = true)
    {
        var town = new SmallTown(ground: ground);
        for (var i = 0; i < huts; i++)
        {
            var hut = town.Building(BuildingType.Hut, 10 + (i * 5), 12);
            var person = town.Person(10 + (i * 5), 16);
            town.World.Set(person, Sim.Living.Needs.Fresh);
            town.World.Set(person, new Resident(hut.Id));
        }

        // The first tick gives the city its knowledge.
        Describe(town);
        if (isSkilled)
        {
            Learn(town);
        }
        town.Run(MoodSystem.Interval + 1);
        return town;
    }

    [Fact]
    public void A_city_with_bricks_and_no_carpentry_wishes_for_a_brick_house()
    {
        var town = Quarter(4, isSkilled: false);
        KnowledgeRules.Teach(town.World, [Piece.Bricks]);
        Assert.Contains(BuildingType.BrickHouse, PeopleWishes.Find(town.World).Select(wish => wish.Build));
    }

    private static void Learn(SmallTown town) => KnowledgeRules.Teach(town.World, Enum.GetValues<BuildingType>()
        .Select(type => KnowledgeRules.Lacks(town.World, type)).OfType<PieceKind>().Select(kind => kind.Piece));

    // The homes look around once in a minute.
    internal static void Describe(SmallTown town)
    {
        do
        {
            town.World.Tick();
        }
        while (town.World.Now % 600 != 1);
    }
}

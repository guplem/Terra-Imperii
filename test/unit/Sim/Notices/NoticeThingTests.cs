using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Notices;

// Each notice is about one true thing, and a click finds it.
public sealed class NoticeThingTests
{
    private static Notice[] All(World world, NoticeKind kind) =>
        [.. world.All<Notice>().Select(item => item.Component).Where(notice => notice.Kind == kind)];

    private static void IsHungry(SmallTown town, Entity person, int health) =>
        town.World.Set(person, Needs.Fresh with { Food = 0, Health = health });

    [Fact]
    public void The_worst_person_shows_the_hunger_and_stays_the_one_until_the_hunger_of_that_person_is_over()
    {
        var town = new SmallTown();
        Entity[] people = [town.Settler(20, 20), town.Settler(22, 20)];
        Assert.All(people, person => town.World.Set(person, new Controlled()));
        IsHungry(town, people[0], 600);
        IsHungry(town, people[1], 400);
        town.Run(51);
        Assert.Equal((people[1].Id, 2), (All(town.World, NoticeKind.LittleFood).Single().Place, All(town.World, NoticeKind.LittleFood)[0].Count));
        IsHungry(town, people[0], 100);
        town.Run(100);
        Assert.Equal(people[1].Id, All(town.World, NoticeKind.LittleFood).Single().Place);
        town.World.Set(people[1], Needs.Fresh);
        town.Run(100);
        Assert.Equal(people[0].Id, All(town.World, NoticeKind.LittleFood).Single().Place);
    }

    [Fact]
    public void Only_the_first_wedding_of_the_city_is_news()
    {
        var (town, _) = Hamlet(3, 0);
        var (woman, man) = (town.Settler(20, 35), town.Settler(22, 35, sex: Sex.Male));
        town.Until(() => Family.Of(town.World, woman).Partner != 0, 600);
        var news = All(town.World, NoticeKind.Wedding).Single();
        Assert.Equal((woman.Id, man.Id), (news.Place, news.Then));

        // She goes away, and a click still finds him.
        Assert.Equal(woman.Id, NoticeThings.Of(town.World, news));
        town.World.Destroy(woman);
        Assert.Equal(man.Id, NoticeThings.Of(town.World, news));

        var bride = town.Settler(24, 35);
        town.Settler(26, 35, sex: Sex.Male);
        town.Until(() => Family.Of(town.World, bride).Partner != 0, 600);
        Assert.Equal(news, All(town.World, NoticeKind.Wedding).Single());
        Assert.Equal(2, CityLog.Of(town.World).Married);
    }

    [Fact]
    public void Deaths_of_one_cause_are_one_row_with_the_newest_grave_and_old_age_is_news_once()
    {
        var town = new SmallTown();
        Entity[] people = [.. Enumerable.Range(0, 5).Select(i => town.Settler(20 + i, 20))];
        Deaths.Die(town.World, people[0], DeathCause.Hunger);
        Deaths.Die(town.World, people[1], DeathCause.Cold);
        town.Run(10);
        Deaths.Die(town.World, people[2], DeathCause.Hunger);
        var hunger = All(town.World, NoticeKind.DiedOfHunger).Single();
        Assert.Equal(2, hunger.Count);
        Assert.Equal(people[2].Id, town.World.Get<Grave>(new(NoticeThings.Of(town.World, hunger))).Name.Id);
        Assert.Single(All(town.World, NoticeKind.DiedOfCold));
        Deaths.Die(town.World, people[3], DeathCause.OldAge);
        Deaths.Die(town.World, people[4], DeathCause.OldAge);
        Assert.Equal(1, All(town.World, NoticeKind.DiedOfAge).Single().Count);
    }

    [Fact]
    public void Who_leaves_the_city_is_the_thing_and_later_the_old_home_is()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 20, 30);
        var person = town.Settler(20, 26);
        News.Report(town.World, NoticeKind.FamilyLeft, Severity.Warning, SmallTown.At(20, 26), person.Id, then: home.Id);
        var news = All(town.World, NoticeKind.FamilyLeft).Single();
        Assert.Equal(person.Id, NoticeThings.Of(town.World, news));
        town.World.Destroy(person);
        Assert.Equal(home.Id, NoticeThings.Of(town.World, news));
        town.World.Destroy(home);
        Assert.Equal(0, NoticeThings.Of(town.World, news));
    }

    [Fact]
    public void Two_messengers_of_two_cities_are_two_notices_until_each_one_has_an_answer()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 30, 30);
        Entity[] guests = [Guest(1), Guest(2)];
        Assert.Equal(guests.Select(person => (person.Id, City(person))), NeighborProblems.Messengers(town.World).Select(notice => (notice.Place, notice.City)));
        Assert.All(NeighborProblems.Messengers(town.World), notice => Assert.Equal(notice.Place, NoticeThings.Of(town.World, notice)));
        town.World.Set(guests[0], town.World.Get<Journey>(guests[0]) with { Answer = Choice.Welcome });
        Assert.Equal(guests[1].Id, NeighborProblems.Messengers(town.World).Single().Place);

        Entity Guest(int number)
        {
            var person = town.Settler(28 + number, 36).For(town, town.City(number * 20, 60));
            town.World.Set(person, new Journey(Ownership.FirstCity, Purpose.Greet, 0, Stage.Wait, 0, Load.None, Load.None));
            return person;
        }
        int City(Entity person) => Ownership.Of(town.World, person);
    }

    [Fact]
    public void A_deal_shows_the_messenger_while_that_person_is_here_and_then_our_store()
    {
        var (town, city, ours, _) = Neighbors.Two([(Good.Wood, 60)], [(Good.Bread, 60)]);
        News.Report(town.World, NoticeKind.TheyBrokeADeal, Severity.Warning, Ownership.Middle(town.World, city), neighbor: city);
        var news = All(town.World, NoticeKind.TheyBrokeADeal).Single();
        Assert.Equal(ours.Id, NoticeThings.Of(town.World, news));

        // A person at home in the other city is not here.
        var person = Ownership.All<Needs>(town.World, city)[0].Entity;
        Assert.Equal(ours.Id, NoticeThings.Of(town.World, news with { Place = person.Id }));
    }

    // A city closes its doors, and that ends all trades at once.
    [Fact]
    public void Three_trades_that_end_together_are_one_notice_for_each_neighbor()
    {
        var town = new SmallTown();
        foreach (var neighbor in (int[])[5, 5, 5, 6])
        {
            News.Report(town.World, NoticeKind.TradeStopped, Severity.Info, new(0, 0), neighbor: neighbor);
        }
        Assert.Equal([5, 6], All(town.World, NoticeKind.TradeStopped).Select(news => news.City));
    }

    // Up to three carriers bring one present, and in a bad time a family leaves each minute.
    [Theory]
    [InlineData(NoticeKind.GiftCame)]
    [InlineData(NoticeKind.FamilyLeft)]
    [InlineData(NoticeKind.DiedOfHunger)]
    public void What_comes_again_within_a_day_is_one_row_and_later_it_counts_again(NoticeKind kind)
    {
        var town = new SmallTown();
        Tell(3);
        town.Run(Calendar.TicksPerDay - 100);
        Tell(4);
        Assert.Equal(7, All(town.World, kind).Single().Count);
        town.Run(200);
        Tell(1);
        Assert.Equal((1, town.World.Now), (All(town.World, kind).Single().Count, All(town.World, kind)[0].Since));

        void Tell(int count) => News.Report(town.World, kind, Severity.Info, new(0, 0), count: count);
    }

    [Theory]
    [InlineData(NoticeKind.DoorsClosed, 7)]
    [InlineData(NoticeKind.SoldiersCome, 7)]
    [InlineData(NoticeKind.Learned, 0)]
    public void With_no_store_a_click_still_finds_the_place_where_visitors_go(NoticeKind kind, int city)
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 20, 30);
        Assert.Equal(home.Id, NoticeThings.Of(town.World, new(kind, Severity.Warning, new(0, 0), 0, 1, 0, 0, city)));
    }

    [Fact]
    public void The_same_news_twice_is_two_notices()
    {
        var town = new SmallTown();
        News.Report(town.World, NoticeKind.Learned, Severity.Info, new(0, 0), pieces: new([Piece.Bricks]));
        News.Report(town.World, NoticeKind.Learned, Severity.Info, new(0, 0), pieces: new([Piece.DomeOven]));
        Assert.Equal([Piece.Bricks, Piece.DomeOven], All(town.World, NoticeKind.Learned).Select(news => news.Piece));
    }

    public static TheoryData<NoticeKind> Kinds => [.. Enum.GetValues<NoticeKind>()];

    // What a notice remembers can be gone. Then it has another true thing, or none.
    [Theory]
    [MemberData(nameof(Kinds))]
    public void No_notice_ever_shows_a_thing_that_is_gone(NoticeKind kind)
    {
        var town = new SmallTown();
        var gone = town.Settler(20, 20);
        town.World.Destroy(gone);
        Notice notice = new(kind, Severity.Info, new(0, 0), gone.Id, 1, 0, 0, 7, Then: gone.Id);
        Assert.Equal(0, NoticeThings.Of(town.World, notice));
        town.Building(BuildingType.Store, 30, 30);
        var thing = NoticeThings.Of(town.World, notice);
        Assert.True(thing == 0 || town.World.Has<Building>(new(thing)));
    }
}

using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// Each part of a deal, agreed, kept and broken. In each test, both sides give it once.
public sealed class PromiseTests
{
    private const int Day = DealTown.Day;

    private static void AssertBroken(DealTown town, bool isOurs)
    {
        Assert.Empty(town.World.All<Deal>());
        Assert.Empty(town.World.All<Promise>());
        Assert.DoesNotContain(town.World.All<Agreement>(), item => item.Component.Owed > 0);
        Assert.True(town.IsNews(isOurs ? NoticeKind.WeBrokeADeal : NoticeKind.TheyBrokeADeal));
        Assert.Equal(isOurs, Grievances.Of(town.World, town.City, 0).Any(item => item.Grievance.Cause == GrievanceCause.BrokenDeal));
        Assert.Equal(isOurs, town.Feels.Trust < 0);
        Assert.Equal((0, 0), DealsKept(town));
    }

    private static (int Ours, int Theirs) DealsKept(DealTown town) =>
        (Statistics.Of(town.World).Total[Statistic.DealsKept], Statistics.Of(town.World, town.City).Total[Statistic.DealsKept]);

    private static void AssertKept(DealTown town)
    {
        Assert.Empty(town.World.All<Deal>());
        Assert.Empty(town.World.All<Promise>());
        Assert.True(town.Feels.Points(RelationCause.KeptDeal) > 0);
        Assert.True(town.Feels.Trust > 0, town.Feels.Reasons.ToString());
        Assert.False(town.IsNews(NoticeKind.WeBrokeADeal) || town.IsNews(NoticeKind.TheyBrokeADeal));
        Assert.Equal((1, 1), DealsKept(town));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Goods_go_to_the_other_store_and_then_the_deal_is_done(bool isOurs)
    {
        var town = new DealTown();
        town.Agree(town.Side(isOurs), [DealPart.Goods(Good.Stone, 3)], DealPart.Goods(Good.Bread, 1));
        Assert.Equal(3, town.World.All<Promise>()[0].Component.Left);
        town.Until(() => town.World.All<Deal>().Count == 0, 3 * Day);
        town.Run(Day / 2);
        AssertKept(town);
        // Their mayor builds with the stone, so only our store tells it.
        Assert.Equal(40 + (3 * Market.Most(Good.Stone) * (isOurs ? -1 : 1)), town.Town.Stored(town.Ours, Good.Stone));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Goods_that_are_not_there_break_the_deal(bool isOurs)
    {
        var town = new DealTown();
        town.Agree(town.Side(isOurs), [DealPart.Goods(Good.Stone, 3)], DealPart.Goods(Good.Bread, 1));
        town.World.Set(town.Store(isOurs), new Stock(Amounts.Of((Good.Bread, 90))));
        town.Until(() => town.World.All<Deal>().Count == 0, 10 * Day);
        AssertBroken(town, isOurs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Peace_ends_a_war_opens_the_doors_and_is_over_after_a_year(bool isOurs)
    {
        var town = new DealTown();
        Wars.Begin(town.World, 0, town.City);
        Outcomes.Close(town.World, town.City, 0);
        town.Agree(town.Side(isOurs), [DealPart.Peace]);
        Assert.False(Wars.IsOn(town.World, 0, town.City));
        Assert.Equal(Stance.Open, town.Feels.Stance);
        Assert.True(DealRules.HavePeace(town.World, 0, town.City));
        town.Run(Calendar.TicksPerYear);
        Assert.True(DealRules.HavePeace(town.World, 0, town.City));
        town.Run(200);
        Assert.False(DealRules.HavePeace(town.World, 0, town.City));
        AssertKept(town);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void An_attack_breaks_the_peace_whoever_gave_it(bool isOurs, bool weGaveIt)
    {
        var town = new DealTown();
        town.Agree(town.Side(weGaveIt), [DealPart.Peace], DealPart.Goods(Good.Stone, 1));
        Incidents.Report(town.World, town.Side(!isOurs), town.Side(isOurs), SmallTown.At(20, 58), false);
        AssertBroken(town, isOurs);
        // Our people have no doors that close by themselves: the player decides.
        Assert.Equal(isOurs ? Stance.Closed : Stance.Open, town.Feels.Stance);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_house_goes_away_from_the_land_of_the_other_city(bool isOurs)
    {
        var town = new DealTown();
        var house = town.Guest(isOurs);
        town.Agree(town.Side(isOurs), [DealPart.Land(house.Id)]);
        Assert.True(town.World.Has<Demolition>(house));
        town.Until(() => town.World.All<Deal>().Count == 0, 3 * Day);
        Assert.False(town.World.Has<Building>(house));
        AssertKept(town);
    }

    [Theory, Trait("Time", "Long")]
    [InlineData(true)]
    [InlineData(false)]
    public void A_house_that_stays_breaks_the_deal(bool isOurs)
    {
        var town = new DealTown();
        var house = town.Guest(isOurs);
        town.Agree(town.Side(isOurs), [DealPart.Land(house.Id)]);
        // Somebody stops the work.
        Demolishing.Stop(town.World, house);
        town.Until(() => town.World.All<Deal>().Count == 0, 6 * Day);
        AssertBroken(town, isOurs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_host_gives_a_place_for_ever(bool isOurs)
    {
        var town = new DealTown();
        var house = town.Guest(!isOurs);
        var place = town.World.Get<Building>(house).Middle;
        var territory = new Territory();
        Assert.Equal(town.Side(isOurs), territory.Host(town.World, house));
        town.Agree(town.Side(isOurs), [DealPart.Land(house.Id)]);
        Assert.Null(territory.Host(town.World, house));
        Assert.Equal(town.Side(!isOurs), territory.At(town.World, Cell.Of(place)));
        Assert.Empty(Grievances.Of(town.World, town.City, 0));
        town.Run(Calendar.TicksPerYear + 200);
        AssertKept(town);
        Assert.Null(territory.Host(town.World, house));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_host_who_builds_there_again_takes_the_present_back(bool isOurs)
    {
        var town = new DealTown();
        var house = town.Guest(!isOurs);
        town.Agree(town.Side(isOurs), [DealPart.Land(house.Id)]);
        town.Run(100);
        Assert.Single(town.World.All<Deal>());
        var middle = Cell.Of(town.World.Get<Building>(house).Middle);
        Ownership.Give(town.World, town.Town.Building(BuildingType.Well, middle.C + 5, middle.R), town.Side(isOurs));
        town.Run(100);
        AssertBroken(town, isOurs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_teacher_walks_there_and_the_other_city_knows_it(bool isOurs)
    {
        var town = Scholars(isOurs);
        Assert.Contains(Piece.Weights, DealRules.Lessons(town.World, town.Side(isOurs), town.Side(!isOurs)));
        town.Agree(town.Side(isOurs), [DealPart.Teach(Piece.Weights)]);
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Teach), Day);
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Weights, town.Side(!isOurs)));
        town.Until(() => town.World.All<Deal>().Count == 0, Day);
        Assert.True(KnowledgeRules.Knows(town.World, Piece.Weights, town.Side(!isOurs)));
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, BuildingType.Market, town.Side(!isOurs)));
        AssertKept(town);
    }

    // The school was faster than the teacher. The word is kept, and the story of the piece stays true.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_teacher_who_comes_too_late_changes_nothing(bool isOurs)
    {
        var town = Scholars(isOurs);
        var taker = town.Side(!isOurs);
        town.Agree(town.Side(isOurs), [DealPart.Teach(Piece.Weights)]);
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Teach), Day);
        var own = Ownership.All<Needs>(town.World, taker)[0].Entity;
        Discovery.Learn(town.World, taker, Piece.Weights, Way.School, own);
        var before = KnowledgeRules.Of(town.World, taker)!.Find(Piece.Weights);
        var news = town.World.All<Notice>().Count(item => item.Component.Kind == NoticeKind.Learned);
        town.Until(() => town.World.All<Deal>().Count == 0, Day);
        Assert.Equal(before, KnowledgeRules.Of(town.World, taker)!.Find(Piece.Weights));
        Assert.Equal(news, town.World.All<Notice>().Count(item => item.Component.Kind == NoticeKind.Learned));
        AssertKept(town);
    }

    [Theory, Trait("Time", "Long")]
    [InlineData(true)]
    [InlineData(false)]
    public void A_teacher_who_never_comes_breaks_the_deal(bool isOurs)
    {
        var town = Scholars(isOurs);
        town.Agree(town.Side(isOurs), [DealPart.Teach(Piece.Weights)]);
        foreach (var (person, _) in Ownership.All<Needs>(town.World, town.Side(isOurs)).ToArray())
        {
            town.World.Set(person, new Controlled());
        }
        town.Until(() => town.World.All<Deal>().Count == 0, 6 * Day);
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Weights, town.Side(!isOurs)));
        AssertBroken(town, isOurs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_family_walks_to_its_new_home(bool isOurs)
    {
        var town = new DealTown();
        town.AddFamilies(isOurs);
        var family = Movers.Family(town.World, town.Side(isOurs), town.Side(!isOurs))!;
        Assert.Equal(3, family.Count);
        town.Agree(town.Side(isOurs), [DealPart.Family]);
        town.Until(() => town.World.All<Deal>().Count == 0, Day);
        Assert.All(family, person => Assert.Equal(town.Side(!isOurs), Ownership.Of(town.World, person)));
        Assert.Equal(3, CityLog.Of(town.World, town.Side(isOurs)).Left);
        AssertKept(town);
        town.Run(400);
        // Together again, in the free home.
        Assert.Single(family.Select(person => town.World.Get<Resident>(person).Home).Distinct());
    }

    [Theory, Trait("Time", "Long")]
    [InlineData(true)]
    [InlineData(false)]
    public void A_family_that_never_comes_breaks_the_deal(bool isOurs)
    {
        var town = new DealTown();
        town.AddFamilies(isOurs);
        Assert.NotNull(Movers.Family(town.World, town.Side(isOurs), town.Side(!isOurs)));
        town.Agree(town.Side(isOurs), [DealPart.Family]);
        foreach (var (person, _) in Ownership.All<Needs>(town.World, town.Side(isOurs)).ToArray())
        {
            town.World.Set(person, new Controlled());
        }
        town.Until(() => town.World.All<Deal>().Count == 0, 6 * Day);
        AssertBroken(town, isOurs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_shared_view_tells_the_news_each_day(bool isOurs)
    {
        var town = new DealTown();
        Sights.Begin(town.World, new Vision(true, true));
        var (giver, taker) = (town.Side(isOurs), town.Side(!isOurs));
        Assert.False(Sights.Knows(town.World, taker, giver));
        Assert.True(DealRules.CanGive(town.World, giver, taker, DealPart.View));
        town.Agree(giver, [DealPart.View]);
        Assert.True(Sights.Knows(town.World, taker, giver));
        Assert.All(Sights.Remembered(town.World, taker), known => Assert.NotEqual(taker, known.City));
        var well = town.Town.Building(BuildingType.Well, isOurs ? 24 : 98, 56);
        Ownership.Give(town.World, well, giver);
        town.Run(50);
        Assert.Equal(View.Unknown, Sights.Of(town.World, taker, well));
        town.Run(Day);
        Assert.NotEqual(View.Unknown, Sights.Of(town.World, taker, well));
        town.Run(Calendar.TicksPerYear - Day);
        AssertKept(town);
    }

    [Fact]
    public void Friends_who_share_their_view_have_no_news_to_give()
    {
        var town = new DealTown();
        Sights.Begin(town.World, new Vision(true, true));
        SharedViews.Begin(town.World, town.City, 0);
        Assert.False(DealRules.CanGive(town.World, 0, town.City, DealPart.View));
        Assert.False(DealRules.CanGive(town.World, town.City, 0, DealPart.View));
    }

    [Fact]
    public void Who_ends_a_shared_view_early_breaks_the_word()
    {
        var town = new DealTown();
        Sights.Begin(town.World, new Vision(true, true));
        var deal = town.Agree(0, [DealPart.View]);
        town.Town.Order(new EndDeal(deal.Id));
        town.Run(2);
        AssertBroken(town, true);
        var other = town.Agree(town.City, [DealPart.View]);
        OrderSystem.Give(town.World, new EndDeal(other.Id), city: town.City);
        town.Run(2);
        Assert.True(town.IsNews(NoticeKind.TheyBrokeADeal));
    }

    [Fact]
    public void The_others_hear_of_a_broken_deal()
    {
        var town = new DealTown();
        var third = town.Town.City(60, 20, "Cumae");
        town.Town.Settler(60, 20);
        Ownership.Give(town.World, town.World.All<Needs>()[^1].Entity, third);
        DealRules.Break(town.World, town.Agree(0, [DealPart.Peace]), 0);
        Assert.True(Relations.Of(town.World, third, 0).Points(RelationCause.HeardOfBrokenDeal) < 0);
        Assert.Empty(Grievances.Of(town.World, third, 0));
        Assert.Equal(0, town.Feels.Points(RelationCause.HeardOfBrokenDeal));
        Assert.True(town.Feels.Points(RelationCause.BrokenDeal) < 0);
    }

    [Fact]
    public void Nobody_is_to_blame_when_their_carriers_do_not_fetch_our_goods()
    {
        var town = new DealTown();
        town.Agree(0, [DealPart.Goods(Good.Stone, 3)], DealPart.Peace);
        foreach (var (person, _) in Ownership.All<Needs>(town.World, town.City).ToArray())
        {
            town.World.Set(person, new Controlled());
        }
        town.Run(Calendar.TicksPerYear + (6 * Day));
        Assert.Empty(town.World.All<Deal>());
        Assert.False(town.IsNews(NoticeKind.WeBrokeADeal) || town.IsNews(NoticeKind.TheyBrokeADeal));
    }

    [Fact]
    public void Closed_doors_end_the_deals_with_no_blame()
    {
        var town = new DealTown();
        town.Agree(0, [DealPart.Goods(Good.Stone, 3)]);
        Outcomes.Close(town.World, town.City, 0);
        Assert.Empty(town.World.All<Deal>());
        Assert.Empty(town.World.All<Promise>());
        Assert.Empty(Grievances.Of(town.World, town.City, 0));
    }

    // Only the giver knows the weights.
    private static DealTown Scholars(bool isOurs)
    {
        var town = new DealTown();
        town.Run(1);
        KnowledgeRules.Change(town.World, town.Side(isOurs), known => known with { Pieces = new([new(Piece.Weights, Way.School, 0, null)]) });
        KnowledgeRules.Change(town.World, town.Side(!isOurs), known => known with { Pieces = Learnings.None });
        return town;
    }
}

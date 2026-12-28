using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// Nobody gets something for nothing, and nobody gets the blame for what is not the own fault.
public sealed class FairTests
{
    private const int Day = DealTown.Day;
    private static readonly DealParts None = DealParts.None;

    private static DealParts Parts(params DealPart[] parts) => new(parts);

    private static bool IsBlamed(DealTown town) => town.IsNews(NoticeKind.WeBrokeADeal) || town.IsNews(NoticeKind.TheyBrokeADeal);

    private static void Wrong(DealTown town, int points) =>
        town.World.Set(town.World.Create(), new Grievance(town.City, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(70, 58), points, Talks.Refused, 0, 1));

    // Our messenger gets a yes, and then something happens before the way home ends.
    private static void AgreeAtTheDoor(DealTown town, DealParts gives, DealParts gets, Action happens)
    {
        Assert.Equal(Refusal.None, DealTalks.Propose(town.World, 0, town.City, gives, gets));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component is { Purpose: Purpose.Propose, Answer: not Choice.None }), Day);
        Assert.Contains(town.World.All<Journey>(), item => item.Component is { Purpose: Purpose.Propose, Answer: Choice.Accept });
        happens();
        town.Until(() => town.World.All<Journey>().All(item => item.Component.Purpose != Purpose.Propose), Day);
    }

    [Fact]
    public void A_house_that_is_gone_before_the_messenger_is_home_ends_the_deal()
    {
        var town = new DealTown();
        var house = town.Guest(true);
        AgreeAtTheDoor(town, Parts(DealPart.Goods(Good.Wood, 12)), Parts(DealPart.Land(house.Id)), () => town.World.Destroy(house));
        Assert.Empty(town.World.All<Deal>());
        Assert.False(IsBlamed(town));
    }

    [Fact]
    public void Goods_that_are_gone_before_the_messenger_is_home_end_the_deal()
    {
        var town = new DealTown();
        AgreeAtTheDoor(town, Parts(DealPart.Goods(Good.Wood, 12)), Parts(DealPart.Goods(Good.Stone, 1)), () => town.World.Set(town.Ours, Stock.Empty));
        Assert.Empty(town.World.All<Deal>());
        Assert.False(IsBlamed(town));
    }

    [Fact]
    public void Peace_costs_the_same_whoever_gives_it()
    {
        var town = new DealTown();
        Wrong(town, 40);
        Relations.Remember(town.World, town.City, 0, RelationPart.Fear, RelationCause.Threat, 40);
        Verdict Of(DealParts gives, DealParts gets) => DealJudge.Of(town.World, town.City, 0, gives, gets);
        var (given, got) = (Of(Parts(DealPart.Peace), None), Of(None, Parts(DealPart.Peace)));
        Assert.Equal((Objection.TooLittle, Objection.TooLittle), (given.Why, got.Why));
        Assert.Equal(given.Wants!.Items.Sum(part => part.Loads), got.Wants!.Items.Sum(part => part.Loads));
        Assert.Equal(Objection.TooLittle, Of(Parts(DealPart.Goods(Good.Bread, 1)), Parts(DealPart.Peace)).Why);

        // After the first peace, nothing is open and a new one has no price.
        var calm = new DealTown();
        Assert.Equal(Objection.None, DealJudge.Of(calm.World, calm.City, 0, None, Parts(DealPart.Peace)).Why);
    }

    [Fact]
    public void A_price_never_has_one_good_in_two_rows()
    {
        var town = new DealTown();
        Wrong(town, 60);
        var gets = Parts(DealPart.Tribute(Good.Stone, 1));
        var wants = DealJudge.Of(town.World, town.City, 0, Parts(DealPart.Peace), gets).Wants!;
        Assert.Equal(wants.Items.Count, wants.Items.Select(part => part.Load.Good).Distinct().Count());
        Assert.Contains(gets.Items[0], wants.Items);
    }

    [Theory, Trait("Time", "Long")]
    [InlineData(true)]
    [InlineData(false)]
    public void A_small_neighbor_keeps_the_largest_deal(bool isOurs)
    {
        (Good, int)[] rich = [(Good.Wood, 60), (Good.Bread, 90), (Good.Stone, 120)];
        var town = new DealTown(rich, rich);
        town.Agree(town.Side(isOurs), [DealPart.Goods(Good.Stone, 12)]);
        town.Until(() => town.World.All<Deal>().Count == 0, 20 * Day);
        town.Run(Day / 2);
        Assert.False(IsBlamed(town));
        Assert.True(town.IsNews(NoticeKind.DealDone));
        // Our store has no room for all, and the rest lies beside it.
        Assert.True(!isOurs || town.Town.Stored(town.Ours, Good.Stone) == 120 - (12 * Market.Most(Good.Stone)));
    }

    [Fact]
    public void Goods_that_nobody_fetched_bring_no_trust()
    {
        var town = new DealTown();
        town.Agree(0, [DealPart.Goods(Good.Stone, 3)]);
        foreach (var (person, _) in Ownership.All<Needs>(town.World, town.City).ToArray())
        {
            town.World.Set(person, new Controlled());
        }
        town.Run(6 * Day);
        Assert.Empty(town.World.All<Deal>());
        Assert.Equal(0, town.Feels.Points(RelationCause.KeptDeal));
        Assert.False(town.IsNews(NoticeKind.DealDone));
    }

    [Fact]
    public void A_deal_adds_no_trade_when_there_are_enough()
    {
        var town = new DealTown([(Good.Wood, 90), (Good.Bread, 90)], [(Good.Stone, 90), (Good.Bread, 90)]);
        var fair = DealRules.FairTrade(town.World, town.City, 0)!;
        var (gives, gets) = (Parts(DealPart.Trade(fair.Brings)), Parts(DealPart.Trade(fair.Takes)));
        Assert.Equal(Objection.None, DealJudge.Of(town.World, town.City, 0, gives, gets).Why);
        for (var i = 0; i < 3; i++)
        {
            town.World.Set(town.World.Create(), new Agreement(town.City, 0, new(Good.Bread, 1), new(Good.Bread, 1), 1, true, town.World.Now, 0, 0));
        }
        Assert.Null(DealRules.FairTrade(town.World, town.City, 0));
        Assert.NotEqual(Objection.None, DealJudge.Of(town.World, town.City, 0, gives, gets).Why);
    }

    [Fact]
    public void The_trade_of_a_broken_deal_ends_with_it()
    {
        var town = new DealTown();
        var deal = town.Agree(0, [DealPart.Trade(new(Good.Wood, 1)), DealPart.Peace], DealPart.Trade(new(Good.Stone, 1)));
        Assert.Single(town.World.All<Agreement>());
        DealRules.Break(town.World, deal, town.City);
        Assert.Empty(town.World.All<Agreement>());
    }

    [Fact]
    public void An_unfair_trade_of_each_day_costs_more_than_one_load()
    {
        var town = new DealTown();
        var gives = Parts(DealPart.Trade(new(Good.Bread, 12)));
        Assert.Equal(Objection.TooLittle, DealJudge.Of(town.World, town.City, 0, gives, Parts(DealPart.Goods(Good.Wood, 2), DealPart.Trade(new(Good.Wood, 1)))).Why);
    }

    [Fact, Trait("Time", "Long")]
    public void One_who_is_lost_on_the_way_brings_no_second_family()
    {
        var town = new DealTown();
        town.AddFamilies(true);
        var before = town.People(false);
        town.Agree(0, [DealPart.Family]);
        town.Until(() => town.People(false) > before, Day);
        foreach (var (person, _) in town.World.All<Journey>().Where(item => item.Component.Purpose == Purpose.Settle).ToArray())
        {
            OrderSystem.Stop(town.World, person);
        }
        town.Run(2 * Day);
        Assert.Empty(town.World.All<Deal>());
        Assert.InRange(CityLog.Of(town.World, 0).Left, 1, 3);
        Assert.False(IsBlamed(town));
    }

    [Theory, Trait("Time", "Long")]
    [InlineData(true)]
    [InlineData(false)]
    public void A_family_with_no_home_there_is_nobody_s_fault(bool isOurs)
    {
        var town = new DealTown();
        town.AddFamilies(isOurs);
        town.Agree(town.Side(isOurs), [DealPart.Family]);
        foreach (var (home, building) in Ownership.All<Building>(town.World, town.Side(!isOurs)).ToArray())
        {
            if (building.Role == Role.Home)
            {
                town.World.Destroy(home);
            }
        }
        town.Until(() => town.World.All<Deal>().Count == 0, 6 * Day);
        Assert.False(IsBlamed(town));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Only_who_still_owes_something_breaks_a_deal(bool isPaid)
    {
        var town = new DealTown();
        var deal = town.Agree(0, [DealPart.Goods(Good.Wood, 1)], DealPart.Tribute(Good.Stone, 1));
        if (isPaid)
        {
            town.Until(() => town.World.All<Promise>().All(item => item.Component.Giver != 0), 2 * Day);
        }
        Assert.Equal(Refusal.None, DealRules.End(town.World, deal, 0));
        Assert.Empty(town.World.All<Deal>());
        Assert.Equal(!isPaid, IsBlamed(town));
    }

    [Fact]
    public void With_fog_a_neighbor_does_not_know_what_we_can_do_or_who_lives_here()
    {
        var town = new DealTown();
        town.Run(1);
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Welcome, 20);
        Journey? Choose() => Proposals.Choose(town.World, town.City, 0, town.Feels);
        Sights.Begin(town.World, new Vision(true, true));
        town.World.Set(town.World.Create(), StoreNews.Look(town.World, town.City, 0));
        Assert.Null(Choose());

        // A friend who shares the view sees it.
        SharedViews.Begin(town.World, town.City, 0);
        Assert.NotNull(Choose());
    }

    [Fact]
    public void A_site_is_no_price_because_the_next_one_costs_nothing()
    {
        var town = new DealTown();
        var house = town.Guest(true);
        var bread = Parts(DealPart.Goods(Good.Bread, 1));
        Assert.Equal(Objection.None, DealJudge.Of(town.World, town.City, 0, bread, Parts(DealPart.Land(house.Id))).Why);
        town.World.Set(house, new Site(0));
        Assert.Equal(Objection.TooLittle, DealJudge.Of(town.World, town.City, 0, bread, Parts(DealPart.Land(house.Id))).Why);
    }

    [Fact]
    public void A_present_of_land_takes_nothing_from_a_third_city()
    {
        var town = new DealTown();
        var third = town.Town.City(66, 66, "Cumae");
        Ownership.Give(town.World, town.Town.Building(BuildingType.Well, 78, 80), third);
        town.World.Set(town.World.All<Building>()[^1].Entity, new Heir(1));
        var theirs = new Cell(79, 68);
        Assert.Equal(third, new Territory().At(town.World, theirs));
        var house = town.Guest(true);
        town.Agree(town.City, [DealPart.Land(house.Id)]);
        Assert.Equal(0, new Territory().At(town.World, Cell.Of(town.World.Get<Building>(house).Middle)));
        Assert.Equal(third, new Territory().At(town.World, theirs));
    }

    [Fact]
    public void With_fog_the_borders_tell_nothing_of_a_house_that_nobody_saw()
    {
        var town = new DealTown();
        var house = town.Guest(true);
        town.Agree(town.City, [DealPart.Land(house.Id)]);
        Sights.Begin(town.World, new Vision(true, true));

        // An old house of theirs got larger, and nobody looked there since.
        var hidden = town.Town.Building(BuildingType.Well, 84, 62).For(town.Town, town.City);
        town.World.Set(hidden, new Heir(1));
        var at = Cell.Of(town.World.Get<Building>(hidden).Middle);
        Assert.Equal(town.City, new Territory().At(town.World, at));
        Assert.NotEqual(town.City, new Territory(0).At(town.World, at));
    }
}

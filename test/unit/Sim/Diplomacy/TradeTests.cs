using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Deals;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

public sealed class TradeTests
{
    private const int Day = Calendar.TicksPerDay;

    [Fact]
    public void Each_carrier_of_a_payment_moves_real_goods_and_then_it_is_over()
    {
        var (town, city, ours, theirs) = Neighbors.Two([(Good.Stone, 40), (Good.Bread, 60)], [(Good.Bread, 90)]);
        var debt = Owe(town, city, new(Good.Bread, 6), new(Good.Stone, 2));
        town.Until(() => !town.World.Has<Agreement>(debt), 3 * Day);
        town.Until(() => town.World.All<Journey>().All(item => item.Component.Purpose != Purpose.Trade), Day);
        Assert.Equal((34, 40), (town.Stored(ours, Good.Stone), town.Total(Good.Stone)));
        Assert.True(town.Stored(theirs, Good.Stone) > 0);
        Assert.Contains(town.Stored(ours, Good.Bread), Enumerable.Range(60, 19));
    }

    // Before, a trade with carriers who always got lost stayed on the page for more than a year.
    [Fact]
    public void Goods_that_no_carrier_ever_fetches_are_forgotten_and_the_player_hears_it()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 40), (Good.Bread, 90)], [(Good.Bread, 90)]);
        var debt = Owe(town, city, Load.None, new(Good.Stone, 2));
        town.World.Set(debt, town.World.Get<Agreement>(debt) with { Until = 2 * Day });
        for (var i = 0; i < 3 * Day && town.World.Has<Agreement>(debt); i++)
        {
            foreach (var (person, _) in town.World.All<Journey>().Where(item => item.Component.Purpose == Purpose.Trade).ToArray())
            {
                OrderSystem.Stop(town.World, person);
            }
            town.Run(1);
        }
        Assert.False(town.World.Has<Agreement>(debt));
        Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.TradeStopped);
        Assert.Equal(40, town.Total(Good.Stone));
    }

    [Theory]
    [InlineData(80, true)]
    [InlineData(1, false)]
    public void A_neighbor_remembers_who_refused_to_help_but_not_who_had_nothing(int bread, bool remembers)
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, bread)], [(Good.Bread, 6)]);
        town.Meet(city);
        town.Answer(Purpose.AskForFood, Choice.Refuse, 5 * Day);
        Assert.Equal(remembers, town.Feels(city).Points(RelationCause.RefusedHelp) < 0);
    }

    [Fact]
    public void The_memory_of_help_fades_slowly()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Meet(city, new(RelationPart.Trust, RelationCause.Helped, 200), new(RelationPart.Trust, RelationCause.Gift, 200));
        town.Run((3 * Calendar.TicksPerSeason) + 500);
        Assert.True(town.Feels(city).Points(RelationCause.Helped) > town.Feels(city).Points(RelationCause.Gift));
    }

    [Fact]
    public void With_little_wood_in_autumn_a_neighbor_asks_for_it()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Wood, 60), (Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Building(BuildingType.Hut, 88, 64).For(town, city);
        town.Meet(city);
        // It offered goods for the wood already, and nobody said yes.
        Relations.Change(town.World, city, 0, relation => relation with { NextOffer = 90 * Day });
        town.Answer(Purpose.AskForWood, Choice.GiveGift, 3 * Calendar.TicksPerSeason);
        Assert.True(town.Feels(city).Points(RelationCause.Helped) > 10);
        Assert.Equal(60, town.Total(Good.Wood));
    }

    // The goods were there when the carrier left home.
    [Theory]
    [InlineData(0, true)]
    [InlineData(2, false)]
    public void Without_our_goods_the_carrier_keeps_the_load_and_at_the_third_time_nobody_comes_again(int missed, bool goesOn)
    {
        var (town, city, ours, theirs) = Neighbors.Two([(Good.Bread, 60), (Good.Stone, 33)], []);
        var debt = Owe(town, city, new(Good.Grain, 3), new(Good.Stone, 2));
        town.World.Set(debt, town.World.Get<Agreement>(debt) with { Owed = 1, Missed = missed });
        town.World.Set(theirs, new Stock(Amounts.Of((Good.Bread, 80), (Good.Grain, 30))));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Stage == Stage.Go), Day);
        town.World.Set(ours, new Stock(Amounts.Of((Good.Bread, 60))));
        town.Until(() => town.World.All<Journey>().Count == 0, Day);
        Assert.Equal(30, town.Total(Good.Grain));
        Assert.Equal(goesOn, town.World.TryGet<Agreement>(debt, out var left));
        Assert.Equal(goesOn ? 1 : 0, left?.Missed ?? 0);
    }

    // With fog, only somebody who goes there knows if the goods are there.
    [Fact]
    public void A_payment_for_which_nobody_knows_our_store_waits_and_says_why()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 60), (Good.Stone, 35)], [(Good.Bread, 90)]);
        Sights.Begin(town.World, new Vision(true, true));
        var debt = Owe(town, city, Load.None, new(Good.Stone, 2));
        town.Until(() => town.World.TryGet<Agreement>(debt, out var left) && left.Pause == Pause.WeNeedOurs, Day);
        Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.TradeWaits);
    }

    [Fact]
    public void In_winter_a_payment_waits_and_says_so()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 60), (Good.Bread, 60)], [(Good.Bread, 90)]);
        var debt = Owe(town, city, new(Good.Bread, 6), new(Good.Stone, 2));
        town.World.Set(debt, town.World.Get<Agreement>(debt) with { Next = 3 * Calendar.TicksPerSeason });
        town.Run((3 * Calendar.TicksPerSeason) + 250);
        Assert.Equal("trade.Winter", town.World.Get<Agreement>(debt).PauseKey);
    }

    [Fact]
    public void A_friend_brings_bread_when_our_people_are_hungry()
    {
        var (town, city, ours, _) = Neighbors.Two([(Good.Bread, 4)], [(Good.Bread, 80)]);
        town.Meet(city, new RelationReason(RelationPart.Trust, RelationCause.Helped, 400));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.BringGift), 4 * Day);
        town.Until(() => town.Stored(ours, Good.Bread) > 4, Day);
    }

    [Fact]
    public void A_gift_travels_on_the_back_of_one_of_our_people_and_makes_friends()
    {
        var (town, city, ours, _) = Neighbors.Two([(Good.Bread, 60), (Good.Wood, 20)], [(Good.Bread, 60)]);
        town.Meet(city);
        town.Order(DealTown.Present(city, Good.Wood));
        town.Until(() => town.Feels(city).Points(RelationCause.Gift) > 0, Day);
        Assert.Equal((18, 20), (town.Stored(ours, Good.Wood), town.Total(Good.Wood)));
        town.Until(() => town.World.All<Journey>().Count == 0, Day);
        Assert.All(town.World.All<Hands>(), item => Assert.Equal(0, item.Component.Holds(Good.Wood)));
    }

    [Fact]
    public void A_hungry_neighbor_asks_for_food_and_gets_it()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 80)], [(Good.Bread, 12)]);
        town.Meet(city);
        foreach (var (person, _) in Ownership.All<Needs>(town.World, city))
        {
            town.World.Set(person, Needs.Fresh with { Food = 450 });
        }
        town.Answer(Purpose.AskForFood, Choice.GiveGift, 5 * Day);
        Assert.True(town.Feels(city).Points(RelationCause.Helped) > 10);
    }

    [Fact]
    public void A_messenger_whom_the_player_cannot_reach_any_more_leaves_no_offer_behind()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 60), (Good.Bread, 60)], [(Good.Bread, 60), (Good.Wood, 80)]);
        town.Meet(city);
        town.YearLater();
        town.Until(() => town.World.All<Deal>().Count == 1 && town.World.All<Journey>().Count == 1, 4 * Day);
        town.World.Destroy(town.World.All<Journey>()[0].Entity);
        town.Until(() => town.World.All<Deal>().Count == 0, 400);
    }

    private static Entity Owe(SmallTown town, int city, Load brings, Load takes)
    {
        town.Meet(city);
        var debt = town.World.Create();
        town.World.Set(debt, new Agreement(city, 0, brings, takes, 3, 0, 90 * Day));
        return debt;
    }
}

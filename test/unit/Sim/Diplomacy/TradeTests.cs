using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

public sealed class TradeTests
{
    private const int Day = Calendar.TicksPerDay;

    [Fact]
    public void An_agreement_moves_real_goods_between_the_stores_again_and_again()
    {
        var (town, city, ours, theirs) = Neighbors.Two([(Good.Stone, 40), (Good.Bread, 60)], [(Good.Bread, 90)]);
        var agreement = Agree(town, city, new(Good.Bread, 6), new(Good.Stone, 2));
        town.Until(() => town.World.Get<Agreement>(agreement).Done == 2, Day);
        town.Until(() => town.Stored(theirs, Good.Stone) == 4, Day);
        Assert.Equal((36, 40), (town.Stored(ours, Good.Stone), town.Total(Good.Stone)));
        // The next trip waits when two of the three people are thirsty in the morning.
        town.Until(() => town.World.Get<Agreement>(agreement).Done == 4, 2 * Day);
        Assert.True(town.Feels(city).Trust > 0);
        Assert.True(town.Feels(city).Trade > 15);
        town.Order(new EndAgreement(agreement.Id));
        town.Run(Day);
        Assert.False(town.World.Has<Agreement>(agreement));
        Assert.Equal(32, town.Stored(ours, Good.Stone));
        Assert.True(town.Feels(city).Points(RelationCause.EndedAgreement) < 0);
    }

    [Fact]
    public void Hungry_people_get_food_from_many_carriers_and_nobody_takes_food_from_them()
    {
        var (town, city, _, theirs) = Neighbors.Two([(Good.Stone, 80)], []);
        for (var i = 0; i < 17; i++)
        {
            town.Settler(80 + i, 62).For(town, city);
        }
        town.World.Set(theirs, new Stock(Amounts.Of((Good.Bread, 80), (Good.Grain, 80))));
        var offer = Market.Offer(town.World, city, 0, 0)!;
        Assert.True(Market.IsFood(offer.Brings.Good));
        Assert.Equal(5, Market.Party(town.World, offer).Carriers);
        Assert.Equal(0, Market.Party(town.World, offer with { Brings = offer.Takes, Takes = offer.Brings }).Carriers);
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
        town.Run((3 * Day) + 500);
        Assert.True(town.Feels(city).Points(RelationCause.Helped) > town.Feels(city).Points(RelationCause.Gift));
    }

    [Fact]
    public void With_little_wood_in_autumn_a_neighbor_asks_for_it()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Wood, 60), (Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Building(BuildingType.Hut, 88, 64).For(town, city);
        town.Meet(city);
        town.Answer(Purpose.AskForWood, Choice.GiveGift, 3 * Day);
        Assert.True(town.Feels(city).Points(RelationCause.Helped) > 10);
        Assert.Equal(60, town.Total(Good.Wood));
    }

    [Fact]
    public void Offers_without_an_answer_come_less_and_less_often()
    {
        var (town, city, ours, theirs) = Neighbors.Two([(Good.Stone, 60), (Good.Bread, 60)], [(Good.Bread, 60), (Good.Wood, 80)]);
        town.Meet(city);
        town.Until(() => town.Messenger(Purpose.OfferTrade) != 0, 4 * Day);
        town.Until(() => town.World.All<Journey>().Count == 0, Day);
        var first = town.Feels(city).NextOffer - town.World.Now;
        Relations.Change(town.World, city, 0, relation => relation with { NextOffer = 0, NextAsk = 90 * Day });

        // Both want to trade again. What they used until now is luck.
        town.World.Set(ours, new Stock(Amounts.Of((Good.Stone, 60), (Good.Bread, 60))));
        town.World.Set(theirs, new Stock(Amounts.Of((Good.Bread, 60), (Good.Wood, 80))));
        town.Until(() => town.Messenger(Purpose.OfferTrade) != 0, 5 * Day);
        town.Until(() => town.World.All<Journey>().Count == 0, Day);
        Assert.True(town.Feels(city).NextOffer - town.World.Now > first);
        Assert.InRange(town.Feels(city).Trust, -8, -1);
    }

    // The goods were there when the carrier left home.
    [Theory]
    [InlineData(0, true)]
    [InlineData(2, false)]
    public void Without_our_goods_the_carrier_keeps_the_load_and_at_the_third_time_the_agreement_ends(int missed, bool goesOn)
    {
        var (town, city, ours, theirs) = Neighbors.Two([(Good.Bread, 60), (Good.Stone, 33)], []);
        var agreement = Agree(town, city, new(Good.Grain, 3), new(Good.Stone, 2));
        town.World.Set(agreement, town.World.Get<Agreement>(agreement) with { Missed = missed });
        town.World.Set(theirs, new Stock(Amounts.Of((Good.Bread, 80), (Good.Grain, 30))));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Stage == Stage.Go), Day);
        town.World.Set(ours, new Stock(Amounts.Of((Good.Bread, 60))));
        town.Until(() => town.World.All<Journey>().Count == 0, Day);
        Assert.Equal(30, town.Total(Good.Grain));
        Assert.Equal(goesOn, town.World.TryGet<Agreement>(agreement, out var left));
        Assert.Equal(goesOn ? 1 : 0, left?.Missed ?? 0);
        Assert.Equal(goesOn, town.Feels(city).Points(RelationCause.BrokenAgreement) > -3);
    }

    [Fact]
    public void The_carriers_leave_what_we_need_and_the_agreement_says_why_nobody_comes()
    {
        var (town, city, ours, _) = Neighbors.Two([(Good.Bread, 60), (Good.Stone, 35)], [(Good.Bread, 120)]);
        town.Warm(city);
        var agreement = Agree(town, city, new(Good.Bread, 6), new(Good.Stone, 2));
        town.Until(() => town.World.Get<Agreement>(agreement).Pause == Pause.WeNeedOurs, 3 * Day);
        Assert.InRange(town.Stored(ours, Good.Stone), 30, 31);
        Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.TradeWaits);
        town.Until(() => !town.World.Has<Agreement>(agreement), 9 * Day);
        Assert.Equal(0, town.Feels(city).Points(RelationCause.BrokenAgreement));
    }

    [Theory]
    [InlineData(36, false)]
    [InlineData(44, true)]
    public void Nobody_offers_a_trade_that_ends_after_some_days(int stone, bool offers)
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, stone), (Good.Bread, 60)], [(Good.Bread, 200)]);
        Assert.Equal(offers, Market.Offer(town.World, city, 0, 0) != null);
    }

    [Fact]
    public void In_winter_an_agreement_waits_and_says_so()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 60), (Good.Bread, 60)], [(Good.Bread, 90)]);
        var agreement = Agree(town, city, new(Good.Bread, 6), new(Good.Stone, 2));
        town.World.Set(agreement, town.World.Get<Agreement>(agreement) with { Next = 3 * Day });
        town.Run((3 * Day) + 250);
        Assert.Equal("trade.Winter", town.World.Get<Agreement>(agreement).PauseKey);
    }

    [Fact]
    public void An_agreement_for_which_the_neighbor_has_no_more_goods_ends_without_blame()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 40), (Good.Bread, 60)], [(Good.Bread, 80)]);
        var agreement = Agree(town, city, new(Good.Wood, 2), new(Good.Stone, 2));
        town.Until(() => !town.World.Has<Agreement>(agreement), 6 * Day);
        Assert.Equal(0, town.Feels(city).Points(RelationCause.BrokenAgreement));
    }

    [Fact]
    public void A_friend_brings_bread_when_our_people_are_hungry()
    {
        var (town, city, ours, _) = Neighbors.Two([(Good.Bread, 4)], [(Good.Bread, 80)]);
        town.Meet(city, new RelationReason(RelationPart.Trust, RelationCause.Helped, 400));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.BringGift), 4 * Day);
        town.Until(() => town.Stored(ours, Good.Bread) > 4, Day);
    }

    [Theory]
    [InlineData(0, Purpose.OfferTrade)]
    [InlineData(10 * Day, Purpose.BringGift)]
    public void A_friend_offers_much_food_to_hungry_people_who_can_pay_and_brings_a_present_after_a_refusal(long nextOffer, Purpose first)
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 4), (Good.Stone, 80)], [(Good.Bread, 80), (Good.Grain, 80)]);
        town.Meet(city, new RelationReason(RelationPart.Trust, RelationCause.Helped, 400));
        Relations.Change(town.World, city, 0, relation => relation with { NextOffer = nextOffer });
        town.Until(() => town.World.All<Journey>().Count > 0, 4 * Day);
        Assert.Equal(first, town.World.All<Journey>()[0].Component.Purpose);
    }

    [Fact]
    public void A_neighbor_offers_what_it_has_for_what_it_lacks_and_the_player_decides()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 60), (Good.Bread, 60)], [(Good.Bread, 60), (Good.Wood, 80)]);
        town.Meet(city);
        town.Until(() => town.Messenger(Purpose.OfferTrade) != 0, 4 * Day);
        var offer = town.World.Get<Agreement>(new(town.Visitor()!.Subject));
        Assert.Equal((Good.Wood, Good.Stone, false), (offer.Brings.Good, offer.Takes.Good, offer.IsAgreed));
        town.Answer(Purpose.OfferTrade, Choice.Refuse);
        Assert.Empty(town.World.All<Agreement>());
        Assert.True(town.Feels(city).NextOffer > town.World.Now);
    }

    [Fact]
    public void A_neighbor_that_does_not_trust_us_offers_no_trade()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 60), (Good.Bread, 60)], [(Good.Bread, 60), (Good.Wood, 80)]);
        town.Meet(city, new RelationReason(RelationPart.Trust, RelationCause.SentAway, -300));
        town.Run(4 * Day);
        Assert.Empty(town.World.All<Agreement>());
    }

    [Fact]
    public void A_gift_travels_on_the_back_of_one_of_our_people_and_makes_friends()
    {
        var (town, city, ours, _) = Neighbors.Two([(Good.Bread, 60), (Good.Wood, 20)], [(Good.Bread, 60)]);
        town.Meet(city);
        town.Order(new SendGift(city, Good.Wood, 2));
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
        town.Until(() => town.World.All<Agreement>().Count == 1 && town.World.All<Journey>().Count == 1, 4 * Day);
        town.World.Destroy(town.World.All<Journey>()[0].Entity);
        town.Until(() => town.World.All<Agreement>().Count == 0, 400);
    }

    private static Entity Agree(SmallTown town, int city, Load brings, Load takes)
    {
        town.Meet(city);
        var agreement = town.World.Create();
        town.World.Set(agreement, new Agreement(city, 0, brings, takes, 1, true, 0, 0, 0));
        return agreement;
    }
}

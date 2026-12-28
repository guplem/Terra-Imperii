using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// A neighbor that needs something offers a deal for it. The goods go one time, and nothing repeats.
public sealed class NeedOfferTests
{
    private const int Day = Calendar.TicksPerDay;

    [Fact]
    public void A_neighbor_with_no_stone_buys_it_one_time_and_nothing_comes_again()
    {
        var deals = new DealTown([(Good.Stone, 80), (Good.Bread, 60)], [(Good.Bread, 90), (Good.Wood, 90)]);
        var town = deals.Town;
        Relations.Change(town.World, deals.City, Ownership.FirstCity, relation => relation with { NextOffer = 0 });
        deals.Until(() => town.Messenger(Purpose.Propose) != 0, 2 * Day);
        var deal = town.World.All<Deal>().Single().Component;
        var (pays, wants) = (deal.Gives.Items.Single(), deal.Gets.Items.Single());
        Assert.Equal((DealKind.Goods, DealKind.Goods, Good.Stone), (pays.Kind, wants.Kind, wants.Load.Good));
        town.Answer(Purpose.Propose, Choice.Accept);
        Relations.Change(town.World, deals.City, Ownership.FirstCity, relation => relation with { NextOffer = 90 * Day });
        deals.Until(() => town.World.All<Deal>().Count == 0, 9 * Day);
        deals.Run(2 * Day);
        Assert.Equal(80 - wants.Whole.Amount, town.Stored(deals.Ours, Good.Stone));
        Assert.Equal(pays.Whole.Amount, town.Stored(deals.Ours, pays.Load.Good));
        Assert.Empty(town.World.All<Agreement>());
        Assert.True(deals.Feels.Trust > 0 && deals.Feels.Trade > 0);
    }

    [Fact]
    public void A_neighbor_that_needs_nothing_offers_nothing()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 80), (Good.Wood, 20), (Good.Bread, 60)], [(Good.Bread, 90), (Good.Wood, 90), (Good.Stone, 60)]);
        town.Meet(city);
        for (var i = 0; i < 3 * Day; i++)
        {
            town.Run(1);
            Assert.Empty(town.World.All<Deal>());
            Assert.Empty(town.World.All<Agreement>());
        }
    }

    [Theory]
    [InlineData(Choice.Accept)]
    [InlineData(Choice.Refuse)]
    public void A_need_brings_one_offer_in_a_season_also_soon_after_another_proposal(Choice answer)
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 90), (Good.Bread, 60)], [(Good.Bread, 60), (Good.Wood, 90)]);
        town.Meet(city);
        Proposals.Remember(town.World, city, Ownership.FirstCity);
        town.Until(() => town.Messenger(Purpose.Propose) != 0, 2 * Day);
        var first = town.World.Now;
        town.Answer(Purpose.Propose, answer);
        while (town.World.Now < first + NeedOffers.Season - (Day / 2))
        {
            town.Run(50);
            Assert.DoesNotContain(town.World.All<Journey>(), item => NeedOffers.IsNeed(item.Component));
        }
    }

    [Fact]
    public void Hungry_neighbors_buy_food_before_they_beg()
    {
        var (town, city, _, theirs) = Neighbors.Two([(Good.Bread, 200)], [(Good.Bread, 5), (Good.Wood, 90), (Good.Stone, 60)]);
        town.Meet(city);
        town.Run(Day);
        town.World.Set(theirs, new Stock(Amounts.Of((Good.Bread, 5), (Good.Wood, 90), (Good.Stone, 60))));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Host == Ownership.FirstCity && item.Component.Choices.Count > 0), Day);
        Assert.Equal((Purpose.Propose, Topic.Hungry), First(town));
        Assert.True(Market.IsFood(town.World.All<Deal>().Single().Component.Gets.Items[0].Load.Good));
    }

    // Food for hungry people is worth a second word, also after a no. A friend with no answer brings a present.
    [Theory]
    [InlineData(80, Purpose.Propose, Topic.YourHunger)]
    [InlineData(0, Purpose.BringGift, Topic.None)]
    public void A_friend_sells_food_to_hungry_people_and_gives_it_to_who_cannot_pay(int stone, Purpose purpose, Topic topic)
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 4), (Good.Stone, stone)], [(Good.Bread, 80), (Good.Grain, 80), (Good.Stone, 60)]);
        town.Meet(city, new RelationReason(RelationPart.Trust, RelationCause.Helped, 400));
        town.Until(() => town.World.All<Journey>().Count > 0, 4 * Day);
        Assert.Equal((purpose, topic), First(town));
    }

    [Fact]
    public void A_neighbor_that_does_not_trust_us_offers_nothing()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 80), (Good.Bread, 60)], [(Good.Bread, 60), (Good.Wood, 90)]);
        town.Meet(city, new RelationReason(RelationPart.Trust, RelationCause.SentAway, -300));
        for (var i = 0; i < 3 * Day; i++)
        {
            town.Run(1);
            Assert.Empty(town.World.All<Deal>());
        }
    }

    [Fact]
    public void Two_neighbors_buy_from_each_other_and_both_are_glad()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 60), (Good.Wood, 90)]);
        var caere = town.City(55, 15, "Caere");
        town.Building(BuildingType.Store, 53, 10, 0, (Good.Stone, 90), (Good.Bread, 60)).For(town, caere);
        for (var i = 0; i < 3; i++)
        {
            town.Settler(53 + i, 18).For(town, caere);
        }
        foreach (var (a, b) in ((int, int)[])[(city, caere), (caere, city)])
        {
            Relations.Change(town.World, a, b, relation => relation with { LastMessage = 0 });
        }
        town.Until(() => Relations.Of(town.World, city, caere).Trade > 0, 4 * Day);
        Assert.True(Relations.Of(town.World, caere, city).Trade > 0);
        Assert.Equal(0, Relations.Of(town.World, caere, Ownership.FirstCity).Trade);
    }

    private static (Purpose Purpose, Topic Topic) First(SmallTown town) =>
        town.World.All<Journey>().Select(item => (item.Component.Purpose, item.Component.Purpose == Purpose.Propose ? item.Component.Topic : Topic.None)).First();
}

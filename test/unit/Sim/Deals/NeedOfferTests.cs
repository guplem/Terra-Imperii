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
        var (town, city, ours, theirs) = Neighbors.Two([(Good.Stone, 80), (Good.Bread, 60)], [(Good.Bread, 60), (Good.Wood, 90)]);
        town.Meet(city);
        town.Until(() => town.Messenger(Purpose.Propose) != 0, 2 * Day);
        var deal = town.World.All<Deal>().Single().Component;
        var (pays, wants) = (deal.Gives.Items.Single(), deal.Gets.Items.Single());
        Assert.Equal((DealKind.Goods, DealKind.Goods, Good.Stone), (pays.Kind, wants.Kind, wants.Load.Good));
        town.Answer(Purpose.Propose, Choice.Accept);
        town.Until(() => town.World.All<Deal>().Count == 0 && town.World.All<Journey>().Count == 0, 4 * Day);
        Assert.Equal(80 - (wants.Loads * wants.Load.Amount), town.Stored(ours, Good.Stone));
        Assert.True(town.Stored(ours, pays.Load.Good) >= pays.Loads * pays.Load.Amount);
        Assert.Empty(town.World.All<Agreement>());
        Assert.True(town.Feels(city).Trust > 0);
        Assert.True(town.Feels(city).Trade > 0);
        Assert.NotEqual(0, town.Stored(theirs, Good.Bread));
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
}

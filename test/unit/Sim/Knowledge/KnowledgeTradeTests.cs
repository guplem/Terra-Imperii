using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Knowledge;

public sealed class KnowledgeTradeTests
{
    private const int Day = Calendar.TicksPerDay;

    // Two cities with stores that a test can fill again, and a deal between them.
    private static (SmallTown Town, int City) Partners()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 80), (Good.Bread, 80)], [(Good.Wood, 80), (Good.Bread, 80)]);
        town.Meet(city);
        town.KnowsAll(city);
        var deal = town.World.Create();
        town.World.Set(deal, new Deal(city, 0, new([DealPart.Goods(Good.Wood, 2)]), new([DealPart.Goods(Good.Stone, 2)]), DealState.Offered, 0));
        DealRules.Agree(town.World, deal, town.World.Get<Deal>(deal));
        return (town, city);
    }

    // Only a teacher brings a piece from a neighbor. There is no hidden lesson in a load of goods.
    [Fact]
    public void Carriers_bring_goods_and_no_knowledge()
    {
        var (town, city) = Partners();
        town.Until(() => town.World.All<Deal>().Count == 0, 3 * Day);
        Assert.True(KnowledgeRules.Knows(town.World, Piece.Weights, city));

        // Only what its own first buildings show, see the next test.
        Assert.All(KnowledgeRules.Of(town.World)!.Pieces.Items, item => Assert.Equal(Way.Old, item.By));
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Weights));
    }

    // The same rules for both: a computer city gets no knowledge as a gift, and it must learn before it can teach.
    [Fact]
    public void A_new_neighbor_knows_no_more_than_a_new_player()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        KnowledgeSystem.Begin(town.World);
        // Both have a store and a lined well in this small world. Only carpenters make the first, and only the pulley opens the second.
        Assert.All((int[])[Ownership.FirstCity, city], each => Assert.Equal([Piece.WellPulley, Piece.Carpentry], KnowledgeRules.Of(town.World, each)!.Pieces.Items.Select(item => item.Piece)));
        Assert.Equal(Refusal.NotKnown, KnowledgeRules.Check(town.World, BuildingType.Temple, city));
    }

    [Fact]
    public void The_school_of_a_neighbor_looks_at_its_own_bread_and_not_at_ours()
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Bread, 80)]);
        town.World.Set(town.World.Create(), new Notice(NoticeKind.LittleFood, Severity.Warning, SmallTown.At(14, 50), 0, 0, 0, 0));
        Assert.Equal((true, false), (Schools.IsShort(town.World, Good.Bread, Ownership.FirstCity), Schools.IsShort(town.World, Good.Bread, city)));
        (town, city, _, _) = Neighbors.Two([(Good.Bread, 80)], []);
        Assert.Equal((false, true), (Schools.IsShort(town.World, Good.Bread, Ownership.FirstCity), Schools.IsShort(town.World, Good.Bread, city)));
    }
}

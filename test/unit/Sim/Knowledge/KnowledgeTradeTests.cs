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

    [Fact]
    public void Real_carriers_bring_the_first_step_of_the_market()
    {
        var (town, city) = Partners();
        town.Until(() => KnowledgeRules.Of(town.World)?.Find(Piece.Weights) != null, 2 * Day);
        Assert.Equal(Discovery.Share(Books.Row(Civilization.Rome, Piece.Weights).TradeDays), KnowledgeRules.Of(town.World)!.Find(Piece.Weights)!.Progress);
        Assert.True(KnowledgeRules.Knows(town.World, Piece.Weights, city));
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, BuildingType.Market, city));
    }

    [Theory]
    [InlineData(Piece.Weights, BuildingType.Market)]
    [InlineData(Piece.Bricks, BuildingType.BrickHouse)]
    public void Some_days_of_trade_open_a_building_and_many_carriers_of_one_day_count_once(Piece piece, BuildingType opens)
    {
        var (town, city) = Partners();
        town.Run(1);

        // The wish of the player goes before the shorter ones.
        KnowledgeRules.Change(town.World, Ownership.FirstCity, known => known with { Study = piece, Pieces = new([new(Piece.Mortar, Learning.Full, Way.School, 0, null, Holders.None)]) });
        for (var day = 1; day <= Books.Row(Civilization.Rome, piece).TradeDays; day++)
        {
            Assert.Equal(Refusal.NotKnown, KnowledgeRules.Check(town.World, opens, Ownership.FirstCity));
            KnowledgeRules.Change(town.World, Ownership.FirstCity, known => known with { TradeAt = town.World.Now - Day });
            for (var carrier = 0; carrier < 7; carrier++)
            {
                Discovery.Trade(town.World, Ownership.FirstCity, city);
            }
        }
        var found = KnowledgeRules.Of(town.World)!.Find(piece)!;
        Assert.Equal((Way.Trade, true), (found.By, found.IsKnown));
        Assert.NotNull(found.Finder);
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, opens, Ownership.FirstCity));
    }

    // The same rules for both: a computer city gets no knowledge as a gift, and it must learn before it can teach.
    [Fact]
    public void A_new_neighbor_knows_no_more_than_a_new_player()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        KnowledgeSystem.Begin(town.World);
        Assert.Equal((0, 0), (KnowledgeRules.Of(town.World)!.Pieces.Items.Count, KnowledgeRules.Of(town.World, city)!.Pieces.Items.Count));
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

    [Fact]
    public void A_neighbor_teaches_only_what_it_knows()
    {
        var (town, city) = Partners();
        town.Run(1);
        KnowledgeRules.Change(town.World, city, known => known with { Pieces = Learnings.None });
        Discovery.Trade(town.World, Ownership.FirstCity, city);
        Assert.Empty(KnowledgeRules.Of(town.World)!.Pieces.Items);
    }
}

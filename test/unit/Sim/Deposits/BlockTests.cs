using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Transport;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Deposits;

/// <summary>A small pit gives small stones, and a large quarry gives blocks from the same ground.</summary>
public sealed class BlockTests
{
    private static SmallTown Rocky(int left = 1_000, int stage = SmallTown.LastStage)
    {
        var town = new SmallTown(ground: (c, _) => c >= 40 ? Ground.Stone : Ground.Grass, zones: (c, _) => c >= 40 ? (1, 60) : (0, 0), stage: stage);
        town.Deposit(1, left, heart: SmallTown.At(50, 30));
        return town;
    }

    private static int Left(SmallTown town) => town.World.All<Deposit>().Single().Component.Left;

    private static BuildingKind Kind(BuildingType type) => BuildingKinds.Of(type, Civilization.Rome);

    [Fact]
    public void Both_dig_in_the_same_zone_and_a_block_takes_three_units_of_it()
    {
        var town = Rocky();
        var pit = town.Building(BuildingType.Quarry, 44, 10, 0, (Good.StonePick, 1));
        var quarry = town.Building(BuildingType.BlockQuarry, 44, 30, 0, (Good.StonePick, 1));
        foreach (var place in (Entity[])[pit, quarry])
        {
            town.World.Set(town.Person(42, 40), new Job(place.Id, true));
        }
        town.Until(() => town.Stored(quarry, Good.Block) >= 4 && town.Stored(pit, Good.Stone) >= 4, 12_000);
        Assert.Equal(1_000 - Left(town), (3 * town.Total(Good.Block)) + town.Total(Good.Stone));
        Assert.Equal((0, 0), (town.Stored(pit, Good.Block), town.Stored(quarry, Good.Stone)));
        Assert.Equal(Refusal.NeedsStone, Placement.Check(town.World, new(BuildingType.BlockQuarry, 20, 30, 0), Ownership.FirstCity));
    }

    [Fact]
    public void The_pit_is_small_cheap_and_open_from_the_first_minute()
    {
        var (pit, quarry, hut) = (Kind(BuildingType.Quarry), Kind(BuildingType.BlockQuarry), Kind(BuildingType.Hut));
        Assert.True(pit.Width * pit.Depth <= hut.Width * hut.Depth);
        Assert.Equal((2, 4, Amounts.Of((Good.Wood, 4))), (pit.Jobs, quarry.Jobs, pit.Cost));
        var town = Rocky(stage: 0);
        town.Run(1);
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, BuildingType.Quarry, Ownership.FirstCity));
        Assert.Equal(Refusal.LaterStage, KnowledgeRules.Check(town.World, BuildingType.BlockQuarry, Ownership.FirstCity));
        StageRules.Open(town.World, 1);
        Assert.Equal(Refusal.NotKnown, KnowledgeRules.Check(town.World, BuildingType.BlockQuarry, Ownership.FirstCity));
        KnowledgeRules.Teach(town.World, [Piece.Wedges]);
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, BuildingType.BlockQuarry, Ownership.FirstCity));
    }

    [Fact]
    public void Wedges_open_the_large_quarry_and_still_make_all_digging_faster()
    {
        var town = Rocky();
        town.Run(1);
        KnowledgeRules.Teach(town.World, [Piece.Wedges]);
        Assert.Equal((120, Refusal.None), (Gains.Percent(town.World, Ownership.FirstCity, Gain.Digging), KnowledgeRules.Check(town.World, BuildingType.BlockQuarry, Ownership.FirstCity)));
    }

    // Two people of the store carry 12 blocks over 90 m. No block gets lost, with a cart and without one.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void People_bring_all_blocks_with_a_cart_and_by_hand(bool hasCart)
    {
        var town = new SmallTown();
        if (!hasCart)
        {
            Civilizations.MaizePeople.Settle(town);
        }
        var store = town.Building(BuildingType.Store, 6, 28);
        town.Run(1);
        Piles.Drop(town.World, SmallTown.At(50, 34), Good.Block, 12);
        Entity[] people = [town.Carrier(store, 12, 36), town.Carrier(store, 13, 36)];
        var (inHands, onCart) = (0, 0);
        town.Until(() =>
        {
            Assert.Equal(12, town.Total(Good.Block));
            inHands = Math.Max(inHands, people.Max(person => town.World.Get<Citizens.Hands>(person).Holds(Good.Block)));
            onCart = Math.Max(onCart, town.World.All<Carrier>().Select(item => item.Component.Holds(Good.Block)).DefaultIfEmpty().Max());
            return town.Stored(store, Good.Block) == 12;
        }, 20_000);
        Assert.Equal(hasCart ? 4 : 0, onCart);
        Assert.True(inHands == 1 || hasCart);
    }

    // Only the people of a site bring its goods. So a site with weak people would stop for ever if they left the blocks.
    [Theory]
    [InlineData(BuildingType.Temple, Good.Block, 4, 60, 42)]
    [InlineData(BuildingType.Hut, Good.Wood, 1, 72, 30)]
    public void A_site_with_only_weak_people_still_gets_ready(BuildingType type, Good good, int count, int age, int strength)
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 6, 28, 0, (Good.Wood, 30), (Good.Straw, 30), (Good.Block, 40), (Good.Bricks, 12));
        var site = town.Site(type, 20, 30);
        for (var i = 0; i < count; i++)
        {
            var person = town.Person(14 + i, 40, age, strength);
            Assert.True(Citizens.Body.MostWeight(town.World.Get<Citizens.Citizen>(person), town.World.Now) < GoodKinds.Of(good).Weight);
            town.World.Set(person, new Job(site.Id, true));
        }
        town.Until(() => Storage.IsReady(town.World, site), 48_000);
    }

    // A strong person can take the blocks at any time, so a weak one first does what is easy.
    [Fact]
    public void Who_is_weak_for_a_block_first_does_lighter_work_that_is_farther_away()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 6, 28);
        town.Run(1);
        var weak = town.Person(12, 36, 75, 10);
        town.World.Set(weak, new Job(store.Id, true));
        Piles.Drop(town.World, SmallTown.At(14, 35), Good.Block, 2);
        Piles.Drop(town.World, SmallTown.At(22, 34), Good.Straw, 4);
        town.Until(() => town.Stored(store, Good.Straw) == 4, 4_000);
        Assert.Equal((0, 2), (town.Stored(store, Good.Block), town.Total(Good.Block)));
        town.Until(() => town.Stored(store, Good.Block) == 2, 4_000);
    }

    [Fact]
    public void A_stone_temple_waits_until_its_blocks_arrive()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 6, 28, 0, (Good.Wood, 30), (Good.Stone, 60));
        var site = town.Site(BuildingType.Temple, 20, 30);
        for (var i = 0; i < 4; i++)
        {
            town.World.Set(town.Person(14 + i, 40), new Job(site.Id, true));
        }
        town.Run(6_000);
        Assert.Equal((8, 0, 60), (town.Stored(site, Good.Wood), town.Stored(site, Good.Stone), town.Total(Good.Stone)));
        Assert.True(Construction.Progress(town.World, site) < 300);
        Storage.Change(town.World, store, Good.Block, 24);
        Storage.Change(town.World, store, Good.Bricks, 12);
        town.Until(() => Storage.IsReady(town.World, site), 40_000);
        Assert.Equal((0, 60), (town.Total(Good.Block), town.Total(Good.Stone)));
    }

    [Fact]
    public void Each_quarry_stops_at_the_goal_of_its_own_good()
    {
        var town = Rocky();
        town.Building(BuildingType.Store, 6, 28, 0, (Good.Stone, 80));
        SupplyLevel Of(BuildingType type) => Supply.Of(town.World, Ownership.FirstCity, type);
        Assert.Equal((SupplyLevel.Plenty, SupplyLevel.Fine), (Of(BuildingType.Quarry), Of(BuildingType.BlockQuarry)));
        town.Building(BuildingType.Store, 6, 40, 0, (Good.Block, Kind(BuildingType.Temple).Cost[Good.Block]));
        Assert.Equal(SupplyLevel.Plenty, Of(BuildingType.BlockQuarry));
        town.Site(BuildingType.Temple, 20, 10);
        town.Site(BuildingType.Temple, 20, 20);
        Assert.Equal(SupplyLevel.Low, Of(BuildingType.BlockQuarry));
    }

    // The large quarry gives no small stones, so a city with only that one still looks for a place, asks the neighbor and buys.
    [Fact]
    public void A_large_quarry_is_no_place_for_small_stones()
    {
        var town = Rocky();
        town.Building(BuildingType.BlockQuarry, 44, 30);
        Assert.False(DigRights.HasPlace(town.World, Ownership.FirstCity, Good.Stone));
        town.Building(BuildingType.Quarry, 44, 10);
        Assert.True(DigRights.HasPlace(town.World, Ownership.FirstCity, Good.Stone));
    }

    // One temple is enough for a small town. Then its people do other work, until another site asks for blocks.
    [Fact]
    public void The_large_quarry_rests_when_nobody_plans_a_building_of_blocks()
    {
        var town = Rocky();
        town.Building(BuildingType.Store, 6, 28);
        var quarry = town.Building(BuildingType.BlockQuarry, 44, 30);
        for (var i = 0; i < 4; i++)
        {
            town.Settler(40 + i, 28);
        }
        town.Run(40);
        Assert.NotEmpty(HireSystem.Workers(town.World, quarry));
        town.Building(BuildingType.Temple, 20, 10);
        town.Building(BuildingType.WoodCamp, 10, 10);
        town.Tree(12, 18);
        Assert.Equal(SupplyLevel.Plenty, Supply.Of(town.World, Ownership.FirstCity, BuildingType.BlockQuarry));
        town.Until(() => HireSystem.Workers(town.World, quarry).Count == 0, 2_000);
        town.Site(BuildingType.Temple, 20, 40);
        Assert.Equal(SupplyLevel.Low, Supply.Of(town.World, Ownership.FirstCity, BuildingType.BlockQuarry));
    }

    // The last piece of a zone is smaller, but nobody works for nothing.
    [Fact]
    public void The_last_units_of_a_zone_still_give_a_block()
    {
        var town = Rocky(left: 4);
        var quarry = new Building(BuildingType.BlockQuarry, 44, 30, 0);
        Assert.Equal((1, 1, 0), (Digging.Take(town.World, quarry, 1), Digging.Take(town.World, quarry, 1), Digging.Take(town.World, quarry, 1)));
        Assert.Equal(0, Left(town));
    }
}

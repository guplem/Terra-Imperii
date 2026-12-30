using Terra.Play.Build;
using Terra.Play.Goods;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>What the player reads about blocks: where they come from, and how to get the quarry for them.</summary>
public sealed class BlockWordTests
{
    private static readonly Texts English = Texts.Load("en");

    private static SmallTown Rocky(int stage = SmallTown.LastStage)
    {
        var town = new SmallTown(ground: (c, _) => c >= 40 ? Ground.Stone : Ground.Grass, zones: (c, _) => c >= 40 ? (1, 100) : (0, 0), stage: stage);
        town.Deposit(1, 1_000, heart: SmallTown.At(50, 30));
        return town;
    }

    [Fact]
    public void The_panel_of_a_temple_says_where_the_blocks_come_from()
    {
        var town = Rocky();
        town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40), (Good.Stone, 60));
        var bricks = town.Building(BuildingType.Kiln, 4, 20);
        town.World.Set(bricks, new Stock(Amounts.Of((Good.Bricks, 12))));
        var site = town.Site(BuildingType.Temple, 20, 20);
        town.World.Set(town.Person(18, 20), new Terra.Sim.Work.Job(site.Id, true));
        string Tip() => GoodCounts.Site(town.World, English, site).Single(count => count.Good == Good.Block).More;
        Assert.Equal("You lack 24 blocks. Comes from: Large quarry (B, Town, Materials, then S).", Tip());
        Assert.Equal("Needs a large quarry", BuildingNow.Of(town.World, English, site.Id).Words);
        town.Building(BuildingType.BlockQuarry, 44, 30);
        Assert.Equal("You lack 24 blocks. Comes from: Large quarry.", Tip());
        Assert.Equal("Needs blocks", BuildingNow.Of(town.World, English, site.Id).Words);
    }

    [Fact]
    public void The_card_of_the_large_quarry_says_how_to_open_it()
    {
        var town = Rocky(stage: 0);
        town.Run(1);
        string Lock() => BuildingCards.Of(town.World, English, BuildingType.BlockQuarry).Block;
        Assert.Contains("Town", Lock(), StringComparison.Ordinal);
        StageRules.Open(town.World, 1);
        Assert.Contains("wedges for stone", Lock(), StringComparison.Ordinal);
        KnowledgeRules.Teach(town.World, [Piece.Wedges]);
        Assert.Equal("", Lock());
        Assert.Equal(Good.Block, BuildMenu.LacksMaterial(town.World, BuildingType.Temple));
    }

    // One temple is ready and nobody plans another one, so the words say why the large quarry rests.
    [Fact]
    public void A_large_quarry_with_no_plan_says_why_it_rests()
    {
        var town = Rocky();
        town.Building(BuildingType.Store, 4, 4);
        town.Building(BuildingType.Temple, 20, 20);
        var quarry = town.Building(BuildingType.BlockQuarry, 44, 30);
        Assert.Equal("No building needs blocks now", BuildingWords.State(town.World, English, quarry.Id));
        Assert.Equal("No building needs blocks", BuildingNow.Of(town.World, English, quarry.Id).Words);
    }

    // The quarry for the blocks is no building of Egypt. The city learned it with the temple, and its own quarry keeps its name.
    [Fact]
    public void A_city_of_Egypt_with_the_temple_of_Rome_reads_where_the_blocks_come_from()
    {
        var town = Rocky();
        Culture.Settle(town.World, Civilization.Egypt);
        town.Run(1);
        var words = English.In(Civilization.Egypt);
        var temple = new Design(BuildingType.Temple, Civilization.Rome);
        Discovery.Add(town.World, 0, Piece.Arch, Learning.Full, Way.Trade, default, () => []);
        Assert.Equal(Good.Block, BuildMenu.LacksMaterial(town.World, temple));
        var site = Construction.Found(town.World, Culture.Plan(town.World, temple, 20, 20, 0), false);
        string Tip() => GoodCounts.Site(town.World, words, site).Single(count => count.Good == Good.Block).More;
        Assert.Equal("You lack 24 blocks. Comes from: Roman large quarry (B, Town, Materials, then Z).", Tip());
        var worker = town.Person(40, 30);
        town.World.Set(worker, new Terra.Sim.Work.Job(Construction.Found(town.World, Culture.Plan(town.World, BuildingType.Quarry, 44, 10, 0), true).Id, true));
        Assert.Equal("Works in the quarry", PersonWords.Own(town.World, English, worker));
    }

    // Small stones and logs also come from the hands of anybody, so no line says that they come from one place.
    [Fact]
    public void The_words_for_small_stones_name_no_single_place()
    {
        var town = Rocky();
        var site = town.Site(BuildingType.BlockQuarry, 44, 30);
        Assert.Equal("You lack 6 stones.", GoodCounts.Site(town.World, English, site).Single(count => count.Good == Good.Stone).More);
    }

    // Three units of the ground make one block, so the panel counts blocks and not stones.
    [Fact]
    public void A_large_quarry_counts_its_ground_in_blocks()
    {
        var town = Rocky();
        var (pit, quarry) = (town.World.Get<Building>(town.Building(BuildingType.Quarry, 44, 10)), town.World.Get<Building>(town.Building(BuildingType.BlockQuarry, 44, 30)));
        Assert.Equal(("The ground still has 1000 stones", "The ground still has 334 blocks"), (DigWords.Left(town.World, English, pit), DigWords.Left(town.World, English, quarry)));
        Assert.Equal(1_000, town.World.All<Deposit>().Single().Component.Left);
    }

    // The temple of Rome needs blocks, also in a city that only learned it. So the quarry for them comes with the same lesson.
    [Fact]
    public void Who_learns_the_roman_temple_learns_the_quarry_for_its_blocks()
    {
        var opens = Books.Opens(Civilization.Egypt, PieceKinds.Of(Piece.Arch));
        Assert.Contains(new Design(BuildingType.Temple, Civilization.Rome), opens);
        Assert.Contains(new Design(BuildingType.BlockQuarry, Civilization.Rome), opens);
        Assert.DoesNotContain(BuildingType.BlockQuarry, Books.Opens(Civilization.Rome, PieceKinds.Of(Piece.Arch)).Select(design => design.Type));
        Assert.All(Texts.Languages, language => Assert.True(Texts.Load(language).Has("learned.Rome.BlockQuarry.inside")));
    }
}

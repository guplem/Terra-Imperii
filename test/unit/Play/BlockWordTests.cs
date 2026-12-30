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

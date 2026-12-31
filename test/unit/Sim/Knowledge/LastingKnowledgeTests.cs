using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Tests.Deals;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Knowledge;

/// <summary>What the imperium learned once, it knows for ever.</summary>
public sealed class LastingKnowledgeTests
{
    // No school and no market stands, so only the imperium itself can keep the piece.
    [Fact]
    public void New_people_know_all_that_the_dead_ones_learned()
    {
        var town = new SmallTown();
        var old = town.Settler(30, 30);
        town.Run(1);
        Statistics.Add(town.World, 0, Statistic.SacksMilled, Books.Row(Sim.Civilizations.Civilization.Rome, Piece.Weights).Number, old);
        Assert.True(KnowledgeRules.Knows(town.World, Piece.Weights));
        var found = KnowledgeRules.Of(town.World)!.Pieces;
        town.World.Destroy(old);
        town.Run(Calendar.TicksPerDay);
        for (var year = 0; year < 2; year++)
        {
            town.World.Destroy(town.Settler(30, 30));
            town.Settler(31, 30);
            town.Run(Calendar.TicksPerYear);
        }
        Assert.Equal($"{found}", $"{KnowledgeRules.Of(town.World)!.Pieces}");
        Assert.Equal(Refusal.None, Placement.Check(town.World, new(BuildingType.Market, 20, 20, 0), Ownership.FirstCity));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void After_a_lesson_both_cities_know_the_whole_piece_for_ever(bool isOurs)
    {
        var town = new DealTown();
        KnowledgeRules.Teach(town.World, [Piece.Weights]);
        KnowledgeRules.Change(town.World, town.Side(!isOurs), known => known with { Pieces = Learnings.None });
        town.Agree(town.Side(isOurs), [DealPart.Teach(Piece.Weights)]);
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Teach), Calendar.TicksPerDay);
        var teacher = town.World.All<Journey>().Single(item => item.Component.Purpose == Purpose.Teach).Entity;
        town.Until(() => town.World.All<Deal>().Count == 0, Calendar.TicksPerDay);
        var learned = KnowledgeRules.Of(town.World, town.Side(!isOurs))!.Find(Piece.Weights)!;
        Assert.Equal((Way.Lesson, teacher.Id), (learned.By, learned.Finder!.Person));
        foreach (var (person, _) in town.World.All<Citizen>().ToArray())
        {
            town.World.Destroy(person);
        }
        town.World.Destroy(town.Square);
        town.Town.Settler(14, 50);
        town.Run(Calendar.TicksPerYear + Calendar.TicksPerDay);
        Assert.All((int[])[Ownership.FirstCity, town.City], city => Assert.True(KnowledgeRules.Knows(town.World, Piece.Weights, city)));
    }
}

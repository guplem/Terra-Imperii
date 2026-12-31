using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Xunit;

namespace Terra.Sim.Tests.Knowledge;

// The first better buildings come from the work with wood, so a town with no school gets them too.
public sealed class CarpentryTests
{
    private static readonly BuildingType[] Opened = [BuildingType.Store, BuildingType.Farm, BuildingType.TimberHouse, BuildingType.TimberTemple];

    private static Refusal[] Answers(World world) => [.. Opened.Select(type => KnowledgeRules.Check(world, type, Ownership.FirstCity)).Distinct()];

    [Fact]
    public void Work_with_wood_teaches_carpentry_from_the_town_on_and_opens_four_buildings()
    {
        var town = new SmallTown(stage: 0);
        var cutter = town.Person(30, 30);
        town.Run(1);
        Statistics.Add(town.World, 0, Statistic.TreesCut, Books.Row(Civilization.Rome, Piece.Carpentry).Number, cutter);
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Carpentry));
        Assert.Equal([Refusal.LaterStage], Answers(town.World));
        StageRules.Open(town.World, 1);
        Assert.Equal([Refusal.NotKnown], Answers(town.World));
        Statistics.Add(town.World, 0, Statistic.TreesCut, 1, cutter);
        Assert.Equal([Refusal.None], Answers(town.World));
        Assert.Equal(Way.Practice, KnowledgeRules.Of(town.World)!.Find(Piece.Carpentry)!.By);
    }

    // The store and the farm needed no knowledge in an older version.
    [Theory]
    [InlineData(true, false, Refusal.None)]
    [InlineData(true, true, Refusal.NotKnown)] // A site is only a plan.
    [InlineData(false, false, Refusal.NotKnown)] // This version began the city, so it learns as all others.
    public void Only_a_city_of_an_older_game_knows_how_to_build_the_store_that_stands(bool isOld, bool isSite, Refusal answer)
    {
        var town = new SmallTown();
        town.Person(30, 30);
        town.Run(1);
        _ = isSite ? town.Site(BuildingType.Store, 40, 40) : town.Building(BuildingType.Store, 40, 40);
        foreach (var (mark, _) in isOld ? [.. town.World.All<BuildingsKnown>()] : Array.Empty<(Entity, BuildingsKnown)>())
        {
            town.World.Remove<BuildingsKnown>(mark);
        }
        KnowledgeSystem.Remember(town.World);
        Assert.Equal([answer], Answers(town.World));
        Assert.Single(town.World.All<BuildingsKnown>());
    }

    // Egypt builds its granary and its farm of mud bricks from the first day. From Rome it hears only what it does not have.
    [Fact]
    public void Another_people_learns_only_the_roman_house_and_temple_of_timber()
    {
        var kind = PieceKinds.Of(Piece.Carpentry);
        Assert.Equal([new(BuildingType.TimberHouse, Civilization.Rome), new(BuildingType.TimberTemple, Civilization.Rome)], Books.Opens(Civilization.Egypt, kind));
        Assert.Empty(Books.Openers(Civilization.Egypt, BuildingType.Store, Civilization.Egypt));
        Assert.Empty(Books.Openers(Civilization.Egypt, BuildingType.Farm, Civilization.Egypt));
    }
}

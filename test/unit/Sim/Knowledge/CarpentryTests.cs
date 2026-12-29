using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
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
        Discovery.Practice(town.World, cutter, Skill.Woodcutting, 1_000_000);
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Carpentry));
        Assert.Equal([Refusal.LaterStage], Answers(town.World));
        StageRules.Open(town.World, 1);
        Assert.Equal([Refusal.NotKnown], Answers(town.World));
        Discovery.Practice(town.World, cutter, Skill.Woodcutting, 1_000_000);
        Assert.Equal([Refusal.None], Answers(town.World));
        Assert.Equal(Way.Practice, KnowledgeRules.Of(town.World)!.Find(Piece.Carpentry)!.By);
    }

    // The store and the farm needed no knowledge in an older version.
    [Fact]
    public void An_old_city_with_a_store_still_knows_how_to_build_one()
    {
        var town = new SmallTown();
        town.Person(30, 30);
        town.Run(1);
        KnowledgeSystem.Remember(town.World);
        Assert.Equal([Refusal.NotKnown], Answers(town.World));
        town.Building(BuildingType.Store, 40, 40);
        KnowledgeSystem.Remember(town.World);
        Assert.Equal([Refusal.None], Answers(town.World));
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

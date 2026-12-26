using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// A tool belongs to a workplace.
public sealed class ToolTests
{
    private static bool Does(SmallTown town, Entity person, Deed deed) =>
        town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == deed;

    [Fact]
    public void A_cutter_who_moves_to_the_quarry_brings_the_axe_back_first()
    {
        var town = new SmallTown(ground: (c, _) => c > 40 ? Ground.Stone : Ground.Grass);
        var camp = town.Building(BuildingType.WoodCamp, 20, 20, 0, (Good.StoneAxe, 1));
        var quarry = town.Building(BuildingType.Quarry, 44, 20, 0, (Good.StonePick, 1));
        town.Tree(26, 26);
        var person = town.Person(22, 24);
        town.Order(new AssignJob(person.Id, camp.Id));
        town.Until(() => Does(town, person, Deed.Chop), 600);
        town.Order(new AssignJob(person.Id, quarry.Id));
        town.Until(() => Does(town, person, Deed.Dig), 1_200);
        Assert.Equal((1, 0), (town.Stored(camp, Good.StoneAxe), town.Stored(quarry, Good.StonePick)));
        Assert.True(town.World.Get<Hands>(person).HasTool);
    }

    [Fact]
    public void A_person_with_an_axe_who_is_sent_to_carry_logs_puts_the_axe_away_and_does_it()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 20, 20, 0, (Good.StoneAxe, 1));
        var store = town.Building(BuildingType.Store, 30, 30);
        town.Tree(26, 26);
        var person = town.Person(22, 24);
        town.Order(new AssignJob(person.Id, camp.Id));
        town.Until(() => Does(town, person, Deed.Chop), 600);
        var pile = Piles.Drop(town.World, SmallTown.At(36, 20), Good.Wood, 2);
        town.Order(new Send(person.Id, new(ErrandKind.Haul, store.Id, pile.Id, Good.Wood, 2)));
        town.Until(() => town.Stored(store, Good.Wood) == 2, 1_200);
        Assert.Equal(1, town.Stored(camp, Good.StoneAxe));
    }

    [Fact]
    public void A_person_with_a_load_who_is_sent_to_a_tree_puts_the_load_down_first()
    {
        var town = new SmallTown();
        var tree = town.Tree(30, 30);
        var person = town.Person(20, 20);
        town.World.Set(person, new Hands(Good.Stone, 2, Good.None));
        town.Order(new Send(person.Id, new(ErrandKind.Chop, tree.Id)));
        town.Until(() => !town.World.Has<Tree>(tree), 2_000);
        Assert.Equal(2, town.Total(Good.Stone));
    }

    [Fact]
    public void A_person_who_is_sent_with_a_tool_from_a_workplace_to_the_store_arrives()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 20, 20, 0, (Good.StoneAxe, 1));
        var store = town.Building(BuildingType.Store, 30, 30);
        var person = town.Person(22, 26);
        town.Order(new Send(person.Id, new(ErrandKind.Haul, store.Id, camp.Id, Good.StoneAxe, 1)));
        town.Until(() => town.Stored(store, Good.StoneAxe) == 1, 1_200);
    }
}

using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed class DemolitionTests
{
    private static SmallTown WithPeople(int people)
    {
        var town = new SmallTown();
        for (var i = 0; i < people; i++)
        {
            town.Person(26 + i, 40);
        }
        return town;
    }

    private static Building Only(SmallTown town) => town.World.All<Building>().Single().Component;

    [Fact]
    public void People_take_a_building_down_and_half_of_its_materials_and_all_its_goods_stay()
    {
        var town = WithPeople(3);
        var mill = town.Building(BuildingType.Mill, 30, 30, 0, (Good.Grain, 3), (Good.Flour, 2));
        town.Order(new Demolish(mill.Id));
        Assert.True(town.Until(() => !town.World.Has<Building>(mill), 2_000) > 50);
        town.Run(50);
        Assert.Equal((3, 2), (town.Total(Good.Grain), town.Total(Good.Flour)));
        Assert.Equal((4, 2, 2), (town.Total(Good.Wood), town.Total(Good.Stone), town.Total(Good.Straw)));
        Assert.All(town.World.All<Pile>(), pile => Assert.NotEqual(0, new Terra.Sim.Paths.Ways().Cost(town.World, Cell.Of(town.World.Get<Position>(pile.Entity)))));
    }

    [Fact]
    public void The_workers_of_a_demolished_workplace_leave_it_and_their_tools_go_to_a_store()
    {
        var town = WithPeople(3);
        var store = town.Building(BuildingType.Store, 20, 44);
        var farm = town.Farm(30, 30, 10);
        for (var i = 0; i < 2; i++)
        {
            Storage.Change(town.World, farm, Good.StoneFieldTools, 1);
        }
        town.Until(() => town.World.All<Hands>().Any(item => item.Component.HasTool), 600);
        town.Order(new Demolish(farm.Id));
        town.Until(() => town.Stored(store, Good.StoneFieldTools) == 2 && !town.World.Has<Building>(farm), 3_000);
        Assert.Empty(HireSystem.Workers(town.World, farm));
        Assert.Empty(town.World.All<Terra.Sim.Farming.Plot>());
    }

    [Fact]
    public void A_building_takes_no_goods_while_people_demolish_it_and_its_only_work_is_to_take_it_down()
    {
        var town = WithPeople(0);
        var store = town.Building(BuildingType.Store, 30, 30, 0, (Good.Wood, 5));
        var well = town.Building(BuildingType.Well, 40, 30);
        town.Order(new Demolish(store.Id));
        town.Order(new Demolish(well.Id));
        town.Run(1);
        Assert.Equal(0, Storage.Limit(town.World, store, Good.Wood));
        var person = town.Person(30, 34);
        town.Order(new AssignJob(person.Id, well.Id));
        town.Until(() => town.World.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.Demolish && errand.To == well.Id, 50);
        Assert.Empty(town.World.All<RefusedOrder>());
    }

    [Fact]
    public void A_demolition_can_stop_and_the_building_works_again()
    {
        var town = WithPeople(0);
        var store = town.Building(BuildingType.Store, 30, 30);
        town.Order(new Demolish(store.Id));
        town.Run(1);
        town.Order(new CancelSite(store.Id));
        town.Run(1);
        Assert.True(Storage.IsStore(town.World, store));
    }

    [Fact]
    public void A_replaced_building_makes_room_for_a_site_with_the_same_entrance()
    {
        var town = WithPeople(3);
        var hut = town.Building(BuildingType.Hut, 30, 30, 1);
        var entrance = Only(town).Entrance;
        town.Order(new Replace(hut.Id, BuildingType.Bakery));
        town.Until(() => !town.World.Has<Building>(hut), 2_000);
        Assert.Equal((BuildingType.Bakery, 1, entrance), (Only(town).Type, Only(town).Turn, Only(town).Entrance));
        Assert.Single(town.World.All<Site>());
    }

    [Fact]
    public void The_game_says_why_when_the_place_is_taken_before_the_old_building_is_down()
    {
        var town = WithPeople(3);
        var well = town.Building(BuildingType.Well, 30, 30);
        town.Order(new Replace(well.Id, BuildingType.Hut));
        town.Run(1);
        Piles.Drop(town.World, SmallTown.At(31, 29), Good.Water, 1);
        town.Until(() => !town.World.Has<Building>(well), 2_000);
        Assert.Equal(Refusal.GoodsInTheWay, town.World.All<RefusedOrder>().Single().Component.Reason);
    }

    [Fact]
    public void A_building_that_the_new_one_does_not_fit_stays_and_the_game_says_why()
    {
        var town = WithPeople(0);
        var well = town.Building(BuildingType.Well, 30, 30);
        town.Building(BuildingType.Hut, 31, 28);
        town.Know(BuildingType.Store);
        town.Order(new Replace(well.Id, BuildingType.Store));
        town.Order(new Replace(well.Id, BuildingType.Farm));
        town.Order(new Replace(well.Id, BuildingType.Quarry));
        town.Run(1);
        Assert.Equal(
            [Refusal.SomethingInTheWay, Refusal.WrongPlace, Refusal.NeedsStone],
            town.World.All<RefusedOrder>().Select(item => item.Component.Reason));
        Assert.Empty(town.World.All<Demolition>());
    }

    [Fact]
    public void An_old_demolition_comes_before_a_new_site_that_is_nearer()
    {
        var town = WithPeople(0);
        var hut = town.Building(BuildingType.Hut, 50, 50);
        town.Order(new Demolish(hut.Id));
        town.Run(3_000);
        var well = town.Site(BuildingType.Well, 12, 12);
        town.World.Set(well, new Stock(town.World.Get<Building>(well).Kind.Cost));
        var person = town.Person(10, 15);
        town.Until(() => town.World.Has<Errand>(person), 50);
        Assert.Equal(ErrandKind.Demolish, town.World.Get<Errand>(person).Kind);
    }
}

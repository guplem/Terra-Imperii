using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Homes;

public sealed class HomeTests
{
    [Fact]
    public void A_family_lives_together_and_a_home_never_has_more_people_than_beds()
    {
        var town = new SmallTown();
        for (var i = 0; i < 3; i++)
        {
            town.Building(BuildingType.Hut, 20 + (i * 6), 20);
        }
        List<Entity[]> families = [];
        for (var i = 0; i < 3; i++)
        {
            var parents = town.Couple(20 + (i * 4), 30);
            families.Add([parents.Woman, parents.Man, town.Child(20 + (i * 4), 31, 4, parents), town.Child(21 + (i * 4), 31, 6, parents)]);
        }
        for (var i = 0; i < 4; i++)
        {
            town.Settler(20 + i, 34);
        }
        town.Run(1);
        Assert.All(families, family => Assert.Single(family.Select(person => town.HomeOf(person)).Distinct()));
        Assert.Equal([5, 5, 5], town.World.All<Household>().Select(item => item.Component.People));
        // 16 people and 15 beds.
        Assert.Single(town.World.All<Needs>(), item => town.HomeOf(item.Entity) == 0);
    }

    [Fact]
    public void A_family_moves_to_a_better_home_when_it_is_ready()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var (woman, man) = town.Couple(20, 30);
        town.Run(1);
        var house = town.Building(BuildingType.BrickHouse, 30, 20);
        town.Run(Day / 50);
        Assert.Equal([house.Id, house.Id], [town.HomeOf(woman), town.HomeOf(man)]);
    }

    [Fact]
    public void A_worker_with_a_long_walk_moves_to_a_home_near_the_work()
    {
        var town = new SmallTown(120);
        town.Building(BuildingType.Hut, 10, 10);
        var person = town.Settler(10, 15);
        town.Run(1);
        var near = town.Building(BuildingType.Hut, 100, 90);
        town.Run(200);
        Assert.NotEqual(near.Id, town.HomeOf(person));
        town.World.Set(person, new Job(town.Building(BuildingType.WoodCamp, 104, 100).Id, true));
        town.Run(200);
        Assert.Equal(near.Id, town.HomeOf(person));
    }

    [Fact]
    public void Carriers_fill_the_pantry_so_the_family_eats_at_home()
    {
        var (town, _) = Hamlet(1, 2, (Good.Bread, 60), (Good.Grain, 20), (Good.Wood, 20));
        var home = town.World.All<Building>().Single(item => item.Component.Type == BuildingType.Hut).Entity;
        town.Until(() => town.Stored(home, Good.Bread) >= 12, 1_500);
        Assert.Equal(0, town.Stored(home, Good.Wood));
        // Nobody walks through the village for a few loaves.
        town.World.Set(home, new Stock(Amounts.Of((Good.Bread, 10))));
        for (var i = 0; i < 300; i++)
        {
            town.Run(1);
            Assert.DoesNotContain(town.World.All<Errand>(), item => item.Component is { Kind: ErrandKind.Haul, From: > 0 } errand && errand.To == home.Id);
        }
        // There is bread in the city, so nobody wants grain at home.
        Assert.Equal(Amounts.Of((Good.Bread, 10)), town.World.Get<Stock>(home).Held);
        var person = town.World.All<Needs>()[0].Entity;
        town.World.Set(person, town.NeedsOf(person) with { Food = 200 });
        town.Until(() => town.NeedsOf(person).Food > 600, 1_200);
        Assert.True(town.IsIn(person, home.Id));
    }

    [Fact]
    public void The_goods_of_a_site_are_already_walls_so_nobody_eats_or_burns_them()
    {
        var town = new SmallTown();
        var person = town.Settler(20, 20);
        town.World.Set(person, new Hands(Good.Bread, 1, Good.None));
        Piles.Drop(town.World, SmallTown.At(22, 20), Good.Wood, 2);
        town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 3), (Good.Wood, 5));
        var (days, logs) = (Pantry.FoodDays(town.World), Pantry.Wood(town.World));
        Assert.Equal((((4 * 150) + Needs.Fresh.Food) * 100 / Needs.FoodPerDay, 7), (days, logs));
        town.World.Set(town.Site(BuildingType.Hut, 40, 30), new Stock(Amounts.Of((Good.Bread, 9), (Good.Wood, 8))));
        Assert.Equal((days, logs), (Pantry.FoodDays(town.World), Pantry.Wood(town.World)));
    }

    [Fact]
    public void The_food_of_an_empty_home_is_for_everybody()
    {
        var town = new SmallTown();
        var empty = town.Building(BuildingType.Hut, 20, 20, 0, (Good.Bread, 20));
        town.Building(BuildingType.BrickHouse, 30, 20);
        var person = town.Settler(28, 28, needs: Needs.Fresh with { Food = 100 });
        town.Until(() => town.NeedsOf(person).Food > 500, 600);
        Assert.False(town.World.Has<Household>(empty));
        Assert.True(town.Stored(empty, Good.Bread) < 20);
    }

    [Fact]
    public void A_family_that_shares_a_home_moves_to_an_empty_one()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var (first, second) = (town.Couple(20, 28), town.Couple(24, 28));
        town.Run(1);
        Assert.Equal(town.HomeOf(first.Woman), town.HomeOf(second.Man));
        town.Building(BuildingType.Hut, 30, 20);
        town.Run(300);
        Assert.NotEqual(town.HomeOf(first.Woman), town.HomeOf(second.Woman));
        Assert.Equal(town.HomeOf(second.Man), town.HomeOf(second.Woman));
    }

    [Fact]
    public void When_no_home_is_large_enough_some_of_the_family_get_a_bed()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var parents = town.Couple(20, 28);
        for (var i = 0; i < 5; i++)
        {
            town.Child(22 + i, 28, 3, parents);
        }
        town.Run(1);
        Assert.Equal(5, town.World.All<Needs>().Count(item => town.HomeOf(item.Entity) != 0));
    }

    [Fact]
    public void A_family_leaves_a_home_that_comes_down_and_its_food_and_wood_stay_in_the_world()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 30, 30);
        var old = town.Building(BuildingType.Hut, 20, 20, 0, (Good.Bread, 3), (Good.Wood, 3));
        var (woman, _) = town.Couple(24, 28);
        town.Settler(26, 28);
        town.Run(1);
        Assert.Equal(old.Id, town.HomeOf(woman));
        var next = town.Building(BuildingType.Hut, 40, 20);
        town.Order(new Demolish(old.Id));
        Assert.True(Storage.Wants(town.World, old, Good.Bread));
        town.Run(1);
        Assert.False(Storage.Wants(town.World, old, Good.Bread));
        town.Run(100);
        Assert.Equal(next.Id, town.HomeOf(woman));
        Assert.False(town.World.Has<Household>(old));
        town.Until(() => !town.World.Has<Building>(old), 3_000);
        // Half of the wood of the walls comes back.
        Assert.Equal((3, 3 + 3), (town.Total(Good.Bread), town.Total(Good.Wood)));
        town.Until(() => town.Stored(store, Good.Bread) + town.Stored(next, Good.Bread) == 3, 3_000);
    }
}

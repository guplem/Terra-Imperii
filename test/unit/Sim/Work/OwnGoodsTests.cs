using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// Who works at a place brings what the place needs, and then does the work there.
public sealed class OwnGoodsTests
{
    private static Entity Worker(SmallTown town, Entity place, int c, int r)
    {
        var person = town.Person(c, r);
        town.World.Set(person, new Job(place.Id, true));
        return person;
    }

    private static (ErrandKind Kind, Good Good, int From, int To) Next(SmallTown town, Entity person)
    {
        town.Until(() => town.World.Has<Errand>(person), 20);
        var errand = town.World.Get<Errand>(person);
        return (errand.Kind, errand.Good, errand.From, errand.To);
    }

    [Fact]
    public void A_miller_fetches_the_far_grain_before_the_goods_of_a_near_neighbor()
    {
        var town = new SmallTown();
        var mill = town.Building(BuildingType.Mill, 8, 8);
        var weaver = town.Building(BuildingType.Weaver, 16, 8);
        var store = town.Building(BuildingType.Store, 24, 8, 0, (Good.Wool, 20));
        var farm = town.Building(BuildingType.Farm, 50, 50, 0, (Good.Grain, 20));
        var miller = Worker(town, mill, 22, 16);
        Assert.Equal((ErrandKind.Haul, Good.Grain, farm.Id, mill.Id), Next(town, miller));
        Assert.True(town.Stored(store, Good.Wool) == 20 && town.Stored(weaver, Good.Wool) == 0);
    }

    [Fact]
    public void A_miller_walks_before_the_last_grain_is_gone_and_only_for_full_hands()
    {
        var town = new SmallTown();
        var mill = town.Building(BuildingType.Mill, 8, 8, 0, (Good.Grain, 2));
        var store = town.Building(BuildingType.Store, 24, 8, 0, (Good.Grain, 30));
        var miller = Worker(town, mill, 12, 16);

        // Two sacks are there and three make a full load, so there is no room for it yet.
        Assert.Equal((ErrandKind.Craft, mill.Id), (Next(town, miller).Kind, Next(town, miller).To));
        town.Until(() => town.World.TryGet<Errand>(miller, out var errand) && errand is { Kind: ErrandKind.Haul, Good: Good.Grain, Amount: 3 }, 1_000);
        Assert.Equal(1, town.Stored(mill, Good.Grain));
        town.Until(() => town.Stored(mill, Good.Grain) == 4, 1_000);

        // One person makes flour all the time, and nobody helps.
        town.Until(() => town.Stored(mill, Good.Flour) >= 10, 6_000);
        Assert.True(town.Stored(store, Good.Grain) < 24);
    }

    [Fact]
    public void A_baker_first_brings_what_stops_the_next_bread()
    {
        var town = new SmallTown();
        var oven = town.Building(BuildingType.Oven, 8, 8, 0, (Good.Water, 4), (Good.Wood, 1));
        var well = town.Building(BuildingType.Well, 14, 8, 0, (Good.Water, 12));
        var store = town.Building(BuildingType.Store, 40, 8, 0, (Good.Flour, 9), (Good.Wood, 60));
        var baker = Worker(town, oven, 12, 16);
        Assert.Equal((ErrandKind.Haul, Good.Flour, store.Id, oven.Id), Next(town, baker));
        town.Until(() => town.Total(Good.Bread) >= 36, 9_000);
        Assert.True(town.Stored(well, Good.Water) < 12);
    }

    [Fact]
    public void A_woodcutter_fetches_the_axe_from_the_store_and_then_cuts()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 8, 8);
        var store = town.Building(BuildingType.Store, 40, 8, 0, (Good.StoneAxe, 1), (Good.Grain, 9));
        town.Building(BuildingType.Mill, 30, 20);
        town.Tree(8, 24);
        var cutter = Worker(town, camp, 38, 18);
        Assert.Equal((ErrandKind.Haul, Good.StoneAxe, store.Id, camp.Id), Next(town, cutter));
        town.Until(() => town.World.All<Tree>().Count == 0, 6_000);
    }

    [Fact]
    public void A_full_load_from_the_store_is_better_than_one_sack_from_the_near_farm()
    {
        var town = new SmallTown();
        var mill = town.Building(BuildingType.Mill, 8, 8);
        town.Building(BuildingType.Farm, 16, 8, 0, (Good.Grain, 1));
        var store = town.Building(BuildingType.Store, 26, 8, 0, (Good.Grain, 30));
        var miller = Worker(town, mill, 12, 16);
        Assert.Equal((ErrandKind.Haul, Good.Grain, store.Id, mill.Id), Next(town, miller));
    }

    [Fact]
    public void Who_makes_arms_brings_the_wool_and_the_wood_for_them()
    {
        var town = new SmallTown();
        var ground = town.Building(BuildingType.TrainingGround, 8, 8);
        town.Building(BuildingType.Store, 30, 8, 0, (Good.Wool, 20), (Good.Wood, 20));
        for (var i = 0; i < 2; i++)
        {
            Worker(town, ground, 12 + i, 18);
        }
        town.Until(() => new[] { Good.Spear, Good.Sling, Good.Shield }.All(arm => town.Stored(ground, arm) > 0), 12_000);
    }

    [Fact]
    public void Two_people_of_one_place_never_bring_more_than_it_takes()
    {
        var town = new SmallTown();
        var farm = town.Farm(8, 8, 12);
        var store = town.Building(BuildingType.Store, 30, 8, 0, (Good.StoneFieldTools, 9));
        Entity[] farmers = [Worker(town, farm, 20, 20), Worker(town, farm, 21, 20)];
        town.Until(() => farmers.All(farmer => town.World.Get<Hands>(farmer).Tool == Good.StoneFieldTools), 3_000);
        town.Run(1_000);
        Assert.Equal(7, town.Stored(store, Good.StoneFieldTools));
    }

    [Fact]
    public void The_player_asks_a_workplace_for_a_good_and_its_own_person_brings_it()
    {
        var town = new SmallTown();
        var mill = town.Building(BuildingType.Mill, 8, 8);
        var store = town.Building(BuildingType.Store, 24, 8, 0, (Good.Grain, 2));
        town.Order(new FixShelf(mill.Id, Good.Grain, 0, 2));
        var miller = Worker(town, mill, 12, 16);
        Assert.Equal((ErrandKind.Haul, Good.Grain, store.Id, mill.Id), Next(town, miller));
        Assert.Equal(2, town.World.Get<Errand>(miller).Amount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void A_baker_feeds_the_own_hungry_home_before_the_oven(int flour)
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 40, 20);
        var baker = town.Settler(22, 24, 30);
        var oven = town.Building(BuildingType.Oven, 20, 20, 0, (Good.Flour, flour), (Good.Water, 4), (Good.Wood, 3));
        town.Building(BuildingType.Store, 30, 20, 0, (Good.Flour, 20), (Good.Berries, 30));
        town.World.Set(baker, new Job(oven.Id, true));
        town.Run(101);
        var home = town.World.Get<Resident>(baker).Home;
        town.Until(() => town.World.TryGet<Errand>(baker, out var errand) && errand is { Kind: ErrandKind.Fetch, Good: Good.Berries } && errand.To == home, 600);
        town.Until(() => town.World.TryGet<Errand>(baker, out var errand) && errand.To == oven.Id, 2_000);
    }

    [Fact]
    public void A_teacher_brings_the_wood_for_the_next_lessons_and_never_leaves_a_class()
    {
        var town = new SmallTown();
        var school = town.Building(BuildingType.School, 20, 20, 0, (Good.Bread, 12), (Good.Wood, 1));
        town.Building(BuildingType.Store, 44, 20, 0, (Good.Wood, 80), (Good.Bread, 80), (Good.Berries, 80));
        town.Run(1);
        var teacher = Worker(town, school, 22, 26);
        for (var i = 0; i < 3; i++)
        {
            town.Order(new Send(town.Person(24 + i, 26).Id, new(ErrandKind.Learn, school.Id)));
        }
        town.Until(() => town.World.TryGet<Errand>(teacher, out var errand) && errand.Kind == ErrandKind.Craft, 2_000);
        town.Until(() =>
        {
            Assert.False(town.World.Get<Errand>(teacher).Kind == ErrandKind.Haul && Schools.Pupils(town.World, school).Count > 0 && town.Stored(school, Good.Wood) > 0);
            return town.Stored(school, Good.Bread) <= 9 && !town.World.Has<WorkDone>(school);
        }, 6_000);
        town.Until(() => town.Stored(school, Good.Wood) >= 2, 6_000);
    }
}

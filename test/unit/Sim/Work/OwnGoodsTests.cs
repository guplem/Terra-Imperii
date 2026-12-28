using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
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
}

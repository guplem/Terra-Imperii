using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed class PotTests
{
    [Theory]
    [InlineData(0, 15)]
    [InlineData(4, 27)]
    [InlineData(15, 60)]
    [InlineData(30, 60)]
    public void Each_pot_in_a_store_makes_room_for_three_more_bowls_of_berries(int pots, int most)
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 20, 0, (Good.Pot, pots));
        Assert.Equal(most, Storage.Limit(town.World, store, Good.Berries));
        Assert.Equal(80, Storage.Limit(town.World, store, Good.Bread));
    }

    [Fact]
    public void A_potter_makes_pots_from_clay_and_fire_and_stops_when_nobody_needs_more()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 28, 0, (Good.Clay, 60), (Good.Wood, 60));
        var potter = town.Building(BuildingType.Potter, 30, 28);
        foreach (var i in Enumerable.Range(0, 4))
        {
            town.Person(24 + i, 36);
        }
        town.Until(() => town.Stored(store, Good.Pot) == ShelfRules.MostPots, 60_000);
        Assert.Equal(SupplyLevel.Plenty, Supply.Of(town.World, 0, BuildingType.Potter));
        Assert.Equal(ShelfRules.MostPots, Storage.Limit(town.World, store, Good.Pot));
        Assert.True(town.Stored(potter, Good.Pot) <= town.World.Get<Building>(potter).Kind.OutputLimit);
    }

    [Fact]
    public void A_home_takes_one_pot_and_its_people_are_a_little_happier()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 20, 28, 0, (Good.Bread, 60), (Good.Pot, 3));
        var home = town.Building(BuildingType.Hut, 30, 28);
        var person = town.Person(26, 36);
        town.World.Set(person, Needs.Fresh);
        town.Until(() => town.World.Has<Stock>(home) && town.Stored(home, Good.Pot) == 1, 6_000);
        town.Run(200);
        Assert.Equal(1, town.Stored(home, Good.Pot));
        Assert.Contains(Mood.Of(town.World, person).Reasons.Items, reason => reason is { Cause: MoodCause.Pots, Value: > 0 and < 10 });
    }
}

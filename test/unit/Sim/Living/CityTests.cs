using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Living;

// A whole small city for a long time, with nobody at the controls.
public sealed class CityTests
{
    private static SmallTown City()
    {
        var (town, store) = Hamlet(6, 5, (Good.Bread, 60), (Good.Grain, 40), (Good.Wood, 60), (Good.StoneAxe, 12), (Good.StonePick, 12), (Good.StoneFieldTools, 12));
        town.Farm(12, 20, 60);
        town.Building(BuildingType.Mill, 38, 24);
        town.Building(BuildingType.Bakery, 42, 30);
        town.Building(BuildingType.Store, 24, 30);
        Assert.True(town.World.Has<Stock>(store));
        return town;
    }

    [Fact]
    public void A_city_with_enough_food_water_and_fuel_grows_alone_through_the_first_winter()
    {
        var town = City();
        town.Run(3 * Day);
        var before = CityLog.Of(town.World).Arrived;
        town.Run(Day);
        var log = CityLog.Of(town.World);
        Assert.True(town.People() >= 18, $"{town.People()} people, {log}");
        Assert.Equal(before, log.Arrived);
        Assert.Equal((0, 0, 0, 0), (log.DiedOfHunger, log.DiedOfThirst, log.DiedOfCold, log.Left));
    }

    [Fact]
    public void Food_leaves_the_world_only_into_a_person_and_a_loaded_city_goes_on_in_the_same_way()
    {
        var town = City();
        // No harvest and no workshop: then each loaf and each sack can only go into a person, or first into a pot.
        foreach (var (entity, building) in town.World.All<Building>())
        {
            if (building.Type is BuildingType.Mill or BuildingType.Farm)
            {
                town.World.Destroy(entity);
            }
        }
        var loaded = town.World.Copy(GameRules.Systems());
        for (var i = 0; i < Day; i++)
        {
            var (bread, grain, stew) = (town.Total(Good.Bread), town.Total(Good.Grain), town.Total(Good.Stew));
            var fed = town.World.All<Needs>();
            town.World.Tick();
            loaded.Tick();
            // A turn of the clock takes at most 5 from each of them, so a meal is easy to see.
            var gained = fed.Where(item => town.World.Has<Needs>(item.Entity))
                .Sum(item => Math.Max(0, town.NeedsOf(item.Entity).Food - item.Component.Food + 5) / 10 * 10);
            Assert.InRange(gained - ((bread - town.Total(Good.Bread)) * 150) - ((grain - town.Total(Good.Grain)) * 500) - ((stew - town.Total(Good.Stew)) * 100), -9, 9);
            Assert.Equal((12, 12, 12), (town.Total(Good.StoneAxe), town.Total(Good.StonePick), town.Total(Good.StoneFieldTools)));
        }
        Assert.True(town.Total(Good.Bread) < 60);
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
    }
}

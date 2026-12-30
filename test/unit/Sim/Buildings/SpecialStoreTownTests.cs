using Terra.Measure;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed class SpecialStoreTownTests
{
    // The large general store is away, so the food and the wood of sixty people go through the granary and the yard.
    [Fact, Trait("Time", "Long")]
    public void A_town_of_sixty_lives_for_a_year_with_a_shelter_a_granary_and_a_yard()
    {
        var world = GrownCity.Create(60);
        var middle = Cell.Of(Placement.TheLand(world).Start);
        var large = Assert.Single(Ownership.All<Building>(world, Ownership.FirstCity), item => item.Component.Type == BuildingType.Store);
        Entity Add(BuildingType type, params (Good, int)[] goods)
        {
            var store = GrownCity.Add(world, Ownership.FirstCity, middle, type);
            world.Set(store, new Stock(Amounts.Of(goods)));
            return store;
        }
        world.Destroy(large.Entity);
        Add(BuildingType.Shelter, (Good.StoneAxe, 8), (Good.StonePick, 4), (Good.StoneFieldTools, 8));
        var granary = Add(BuildingType.Granary, (Good.Bread, 80), (Good.Grain, 40), (Good.Flour, 16));
        var yard = Add(BuildingType.Yard, (Good.Wood, 60), (Good.Stone, 60));
        var (grain, wood, brought) = (0, 60, 0);
        for (var i = 0; i < Calendar.TicksPerYear; i++)
        {
            world.Tick();
            grain = Math.Max(grain, Storage.Held(world, granary, Good.Grain));
            var now = Storage.Held(world, yard, Good.Wood);
            brought += Math.Max(0, now - wood);
            wood = now;
        }
        Assert.DoesNotContain(world.All<Grave>(), item => item.Component.Cause is DeathCause.Hunger or DeathCause.Thirst or DeathCause.Cold);
        Assert.True(GrownCity.People(world) >= 58, $"{GrownCity.People(world)} people are left.");

        // A general store has room for 80. The harvest of one summer fills more of the granary.
        Assert.True(grain > 80 && brought > 10, $"{grain} grain in the granary, {brought} logs came to the yard.");
    }
}

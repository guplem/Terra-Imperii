using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Xunit;

namespace Terra.Sim.Tests.Wilds;

public class WildLandTests
{
    private const int Near = 85_000;

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(7UL)]
    [InlineData(23UL)]
    public void Each_village_begins_with_something_of_each_kind_near_it(ulong seed)
    {
        var world = NewGame.Create(GameChoices.Land(seed) with { Neighbors = [Civilization.Rome, Civilization.Rome] }, []);
        foreach (var city in Ownership.Cities(world))
        {
            var middle = Ownership.Middle(world, city);
            var near = world.All<Wild>().Where(item => Reach.Near(world.Get<Position>(item.Entity), middle, Near)).Select(item => item.Component.Type).ToArray();
            Assert.All(new[] { WildType.Greens, WildType.LooseStones, WildType.HighGrass, WildType.BerryBush, WildType.FruitTree },
                type => Assert.Contains(type, near));
        }
        var all = world.All<Wild>();
        Assert.InRange(all.Count, 150, 700);
        var trees = world.All<Tree>().Select(item => Cell.Of(world.Get<Position>(item.Entity))).ToHashSet();
        Assert.All(all, item =>
        {
            var cell = Cell.Of(world.Get<Position>(item.Entity));
            Assert.DoesNotContain(cell, trees);
            Assert.DoesNotContain(world.All<Building>(), building => building.Component.Covers(cell));
        });
    }
}

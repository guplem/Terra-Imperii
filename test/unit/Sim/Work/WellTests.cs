using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// The bucket of the lined well fills two jars, and its pulley has a counterweight. So one person draws more than twice the water, and more jars stand there.
public sealed class WellTests
{
    private static int Jars(BuildingType type, int ticks)
    {
        var town = new SmallTown();
        var well = town.Building(type, 30, 30);
        town.Person(31, 34);
        town.Person(32, 34);
        town.Run(100);
        Assert.Single(HireSystem.Workers(town.World, well));
        town.Run(ticks - 100);
        return town.Stored(well, Good.Water);
    }

    [Fact]
    public void One_person_draws_more_than_twice_the_water_in_the_same_time()
    {
        var (simple, later) = (Jars(BuildingType.DugWell, 480), Jars(BuildingType.Well, 480));
        Assert.InRange(simple, 3, 6);
        Assert.InRange(later, (simple * 2) + 1, simple * 3);
    }

    [Fact]
    public void Each_well_stops_when_its_jars_are_full() =>
        Assert.Equal((8, 12), (Jars(BuildingType.DugWell, 2_000), Jars(BuildingType.Well, 2_000)));

    // The ring of stones is in the middle, so the person stands on the ground between it and the way.
    [Theory]
    [InlineData(BuildingType.DugWell, 0)]
    [InlineData(BuildingType.DugWell, 2)]
    [InlineData(BuildingType.Well, 1)]
    [InlineData(BuildingType.Well, 3)]
    public void Who_draws_water_stands_before_the_well_and_not_in_it(BuildingType type, int turn)
    {
        var town = new SmallTown();
        var well = town.Building(type, 30, 30, turn);
        for (var i = 0; i < 4; i++)
        {
            town.Person(27 + (i * 3), 36);
        }
        var seen = 0;
        for (var i = 0; i < 1_500; i++)
        {
            town.Run(1);
            foreach (var (person, doing) in town.World.All<Doing>().Where(item => item.Component.Act.Deed == Deed.DrawWater))
            {
                var (aside, ahead) = town.World.Get<Building>(well).Walls.Into(town.World.Get<Position>(person));
                Assert.True(ahead >= 1_200, $"The person stands {ahead} mm before the middle and {aside} mm beside it.");
                seen++;
            }
        }
        Assert.True(seen > 100, $"{seen}");
    }
}

using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// The bucket of the later well fills two jars. So one person draws twice the water, and more jars stand there.
public sealed class WellTests
{
    private static int Jars(BuildingType type, int ticks)
    {
        var town = new SmallTown();
        var well = town.Building(type, 30, 30);
        town.Person(31, 34);
        town.Person(32, 34);
        town.Run(ticks);
        Assert.Single(HireSystem.Workers(town.World, well));
        return town.Stored(well, Good.Water);
    }

    [Fact]
    public void One_person_draws_twice_the_water_in_the_same_time()
    {
        var (simple, later) = (Jars(BuildingType.DugWell, 480), Jars(BuildingType.Well, 480));
        Assert.InRange(simple, 3, 6);
        Assert.Equal(simple * 2, later);
    }

    [Fact]
    public void Each_well_stops_when_its_jars_are_full() =>
        Assert.Equal((8, 12), (Jars(BuildingType.DugWell, 2_000), Jars(BuildingType.Well, 2_000)));
}

using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Xunit;

namespace Terra.Sim.Tests.Living;

public sealed class WinterTests
{
    // A careless player has problems, and always a way out. So the winter makes people ill, and there is time to build a home.
    [Fact]
    public void Healthy_people_with_no_home_are_ill_after_the_winter_and_nobody_dies_of_cold()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 30, 30);
        town.Building(BuildingType.Well, 36, 31);
        town.WaitUntil((3 * Calendar.TicksPerSeason) - 10);
        town.Couple(28, 35);
        town.Couple(32, 35);
        var worst = Needs.Full;
        var isTold = false;
        while (town.World.Now < Calendar.TicksPerYear)
        {
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 60))));
            town.Run(50);
            worst = Math.Min(worst, town.World.All<Needs>().Min(item => item.Component.Health));
            isTold |= town.World.All<Notice>().Any(item => item.Component.Kind is NoticeKind.Homeless or NoticeKind.Freezing);
        }
        Assert.Equal(4, town.People());
        Assert.InRange(worst, 150, 800);
        Assert.True(isTold);
    }
}

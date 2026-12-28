using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Lives;
using Terra.Sim.Saves;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// Before format 42, no city counted its weddings. A wedding of a neighbor must not hide the first one of the player.
public sealed class OldWeddingTests
{
    // Who left took the wedding away, so nobody knows if the next one is the first.
    [Fact]
    public void A_city_that_lost_people_is_silent_about_its_first_wedding()
    {
        var town = new SmallTown();
        CityLog.Change(town.World, Ownership.FirstCity, old => old with { Left = 2 });
        Assert.Equal(1, CityLog.Of(Opened(town.World)).Married);
    }

    [Theory]
    [InlineData(false, 0, 1)]
    [InlineData(true, 1, 0)]
    public void Each_city_counts_its_own_old_weddings(bool isOurs, int ours, int theirs)
    {
        var town = new SmallTown();
        var city = town.City(20, 60);
        var (one, other) = (town.Settler(20, 20), town.Settler(21, 20));
        if (!isOurs)
        {
            town.World.Set(one, new Owner(city));
            town.World.Set(other, new Owner(city));
        }
        LifeBook.Married(town.World, one, other);
        foreach (var log in (int[])[Ownership.FirstCity, city])
        {
            CityLog.Change(town.World, log, old => old with { Born = 3 });
        }
        var opened = Opened(town.World);
        Assert.Equal((ours, theirs), (CityLog.Of(opened).Married, CityLog.Of(opened, city).Married));
    }

    private static World Opened(World world)
    {
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        saved.DropField(typeof(CityLog).FullName!, nameof(CityLog.Married));
        SaveSteps.All[42 - 2](saved);
        return saved.Build([]);
    }
}

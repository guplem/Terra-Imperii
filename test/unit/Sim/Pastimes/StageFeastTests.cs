using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Pastimes;

/// <summary>The evening of a new stage: everybody stands around one place in the open and cheers.</summary>
public sealed class StageFeastTests
{
    private const int Day = Calendar.TicksPerDay;

    // A town in the last minutes before the sunset, and its feast is this evening.
    private static (SmallTown Town, Entity[] People) Eve()
    {
        var town = new SmallTown();
        town.WaitUntil(Clock.NightStart - 100);
        town.World.Set(Culture.Home(town.World, Ownership.FirstCity)!.Value, new StageReached(1, 0, Clock.NightStart));
        town.Building(BuildingType.Well, 34, 28);
        for (var i = 0; i < 4; i++)
        {
            town.Building(BuildingType.Hut, 12 + (i * 8), 14);
        }
        Entity[] people = [.. Enumerable.Range(0, 12).Select(i => town.Settler(20 + (2 * i), 40))];
        return (town, people);
    }

    private static Entity[] Cheering(SmallTown town) => [.. town.World.All<Doing>().Where(item => item.Component.Act.Deed == Deed.Celebrate).Select(item => item.Entity)];

    [Fact]
    public void Everybody_comes_and_each_one_has_an_own_place_around_the_middle()
    {
        var (town, people) = Eve();
        town.Until(() => Cheering(town).Length >= people.Length - 2, Day / 9);
        var middle = StageRules.Reached(town.World)!.Feast!;
        Position[] places = [.. Cheering(town).Select(person => town.World.Get<Position>(person))];
        Assert.All(places, place => Assert.InRange(Reach(place, middle), 1_900, 7_000));
        Assert.All(places, place => Assert.All(places.Where(other => other != place), other => Assert.True(Reach(place, other) > 900)));

        // The night is for sleep. Nobody stands there when it is over.
        town.Run(Day / 7);
        Assert.Empty(Cheering(town));
        Assert.DoesNotContain(town.World.All<Visit>(), item => item.Component.Deed == Deed.Celebrate);
    }

    [Fact]
    public void It_is_on_the_first_evening_that_is_not_in_winter()
    {
        Assert.Equal(Clock.NightStart, StageFeast.Date(0));
        Assert.Equal(Day + Clock.NightStart, StageFeast.Date(Clock.NightStart - 10));
        Assert.Equal((4 * Day) + Clock.NightStart, StageFeast.Date((3 * Day) + 50));
    }

    [Fact]
    public void Another_evening_is_as_always()
    {
        var (town, _) = Eve();
        town.World.Set(Culture.Home(town.World, Ownership.FirstCity)!.Value, new StageReached(1, 0));
        for (var i = 0; i < 20; i++)
        {
            town.Run(50);
            Assert.Empty(Cheering(town));
        }
    }

    private static long Reach(Position one, Position other) =>
        (long)Math.Sqrt(Math.Pow(one.X - (double)other.X, 2) + Math.Pow(one.Z - (double)other.Z, 2));
}

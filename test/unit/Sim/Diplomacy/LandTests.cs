using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// What counts as a wrong on the land of a neighbor.
public sealed class LandTests
{
    private const int Day = Calendar.TicksPerDay;
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30), (Good.Stone, 10), (Good.Bricks, 30)];
    private static readonly (Good, int)[] Fed = [(Good.Bread, 60)];

    [Fact]
    public void A_promise_with_a_new_building_in_the_same_place_is_no_promise()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var hut = town.Building(BuildingType.Hut, 78, 60);

        // Free beds, so the new house begins at once in each season.
        for (var i = 0; i < 4; i++)
        {
            town.Building(BuildingType.Hut, 24, 40 + (i * 12));
        }
        town.Until(() => town.Messenger(Purpose.Complain) != 0, 2 * Day);
        town.Know(BuildingType.BrickHouse);
        town.Order(new Replace(hut.Id, BuildingType.BrickHouse));
        town.Run(1);
        Assert.NotNull(town.World.Get<Demolition>(hut).Next);
        town.Order(new AnswerMessenger(town.Messenger(Purpose.Complain), Choice.TakeAway));
        town.Run(1);
        Assert.Null(town.World.Get<Demolition>(hut).Next);
    }

    [Fact]
    public void A_house_that_replaces_a_hut_is_the_same_wrong_and_no_return_of_the_land()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var hut = town.Building(BuildingType.Hut, 78, 60);
        town.Run(250);
        town.Know(BuildingType.BrickHouse);
        town.Order(new Replace(hut.Id, BuildingType.BrickHouse));
        town.Until(() => !town.World.Has<Building>(hut), 2 * Day);
        town.Run(250);
        Assert.Equal(0, town.Feels(city).Points(RelationCause.LandReturned));
        Assert.NotEqual((0, hut.Id), (Wrong(town, city).Place, Wrong(town, city).Place));
    }

    [Fact]
    public void To_cancel_a_new_site_on_their_land_earns_nothing()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        for (var i = 0; i < 6; i++)
        {
            var site = town.Site(BuildingType.Hut, 78, 60);
            town.Run(250);
            Assert.Single(Grievances.Of(town.World, city, 0));
            town.Order(new CancelSite(site.Id));
            town.Run(250);
        }
        Assert.Equal(0, town.Feels(city).Trust);
        Assert.Empty(Grievances.Of(town.World, city, 0));
    }

    // The new building is seen and the old claim moves to it in the same look. Both must not count.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_building_in_the_place_of_others_is_one_wrong_and_not_two(int before)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var old = Enumerable.Range(0, before).Select(i => town.Building(BuildingType.Well, 79 + (i * 2), 61)).ToArray();
        town.Until(() => Grievances.Of(town.World, city, 0).Count == before, 400);
        foreach (var building in old)
        {
            town.World.Destroy(building);
        }
        var next = town.Building(BuildingType.Store, 78, 60);
        town.Run(600);
        Assert.Equal(next.Id, Assert.Single(Grievances.Of(town.World, city, 0)).Grievance.Place);
        Assert.Equal(0, town.Feels(city).Points(RelationCause.LandReturned));
    }

    [Fact]
    public void A_few_trees_bring_no_complaint()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        for (var i = 0; i < 4; i++)
        {
            Grievances.CutTree(town.World, city, 0, SmallTown.At(70, 60));
        }
        for (var i = 0; i < 2 * Day + 1_800; i += 50)
        {
            town.Run(50);
            Assert.DoesNotContain(town.World.All<Journey>(), item => item.Component.Purpose == Purpose.ComplainOfTrees);
        }
        Assert.True(Wrong(town, city).Points > 0);
    }

    [Fact]
    public void Many_trees_bring_a_complaint()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        for (var i = 0; i < 12; i++)
        {
            Grievances.CutTree(town.World, city, 0, SmallTown.At(70, 60));
        }
        town.Answer(Purpose.ComplainOfTrees, Choice.Pay);
        Assert.Equal(Talks.Settled, Wrong(town, city).Talks);
        Grievances.CutTree(town.World, city, 0, SmallTown.At(70, 60));
        Assert.Equal(Talks.None, Wrong(town, city).Talks);
    }

    private static Grievance Wrong(SmallTown town, int city) => Grievances.Of(town.World, city, Ownership.FirstCity).Single().Grievance;
}

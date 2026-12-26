using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Living;
using Xunit;

namespace Terra.Play.Tests.Living;

// Rome begins with mud and straw, and Egypt in its own way. It is here for the same reason as `RealPlaceTests`.
public sealed class ForeignNeighborTests
{
    [Theory]
    [InlineData(Civilization.Egypt)]
    [InlineData(Civilization.Rome)]
    public void A_neighbor_lives_and_grows_for_five_years(Civilization people)
    {
        var world = NewGame.Create(GameChoices.Land(5) with { Neighbors = [people] }, GameRules.Systems());
        var city = Ownership.Cities(world)[1];
        var atStart = Ownership.All<Needs>(world, city).Count;
        for (var i = 0; i < 5 * Calendar.TicksPerYear; i++)
        {
            world.Tick();
        }
        Assert.InRange(Ownership.All<Needs>(world, city).Count, 3 * atStart, 200);

        // Each step of its food stands, and a place where its people pray.
        var roles = Ownership.All<Building>(world, city).Where(item => Storage.IsReady(world, item.Entity)).Select(item => item.Component.Role).ToHashSet();
        Assert.Superset([.. PeopleKinds.Of(people).FoodChain, Role.Water, Role.Temple, Role.Store], roles);
    }
}

using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Cities.Planning;

public sealed class TrainingPlaceTests
{
    // Each skill and each character does the same here: only the quarrel says it.
    [Fact]
    public void Only_a_city_with_an_open_quarrel_builds_a_training_ground()
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.Stone, 20)]);
        Assert.Empty(CityPlannerTests.Decide(town, CityPlannerTests.Plans(), city));
        town.World.Set(town.World.Create(), new Relation(city, Ownership.FirstCity, RelationReasons.None, Stance.Closed, 0, LastMessage: 0));
        town.World.Set(town.World.Create(), new Grievance(city, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(60, 55), 40, Talks.Failed, -24_000, 3));
        Assert.Equal(BuildingType.TrainingGround, Assert.IsType<PlaceBuilding>(Assert.Single(CityPlannerTests.Decide(town, CityPlannerTests.Plans(), city))).Type);
    }

    // A hamlet can only defend itself, and later its clearing is no reason to go without the better place.
    [Theory]
    [InlineData(0, false, BuildingType.TrainingClearing)]
    [InlineData(0, true, null)]
    [InlineData(1, true, BuildingType.TrainingGround)]
    public void A_city_with_an_open_quarrel_builds_the_best_place_to_train_of_its_stage(int stage, bool hasClearing, BuildingType? wanted)
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.Stone, 20), (Good.Straw, 20)]);
        town.World.Set(new Entity(city), new StageReached(stage, 0));
        if (hasClearing)
        {
            town.Building(BuildingType.TrainingClearing, 98, 60).For(town, city);
        }
        town.World.Set(town.World.Create(), new Relation(city, Ownership.FirstCity, RelationReasons.None, Stance.Closed, 0, LastMessage: 0));
        town.World.Set(town.World.Create(), new Grievance(city, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(60, 55), 40, Talks.Failed, -24_000, 3));
        Assert.Equal(wanted is { } type ? [type] : [], CityPlannerTests.Decide(town, CityPlannerTests.Plans(), city).OfType<PlaceBuilding>().Select(order => order.Type));
    }
}

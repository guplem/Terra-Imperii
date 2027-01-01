using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Notices;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Terrain;
using Xunit;

namespace Terra.Sim.Tests;

public sealed class VillageTests
{
    [Fact]
    public void The_first_people_stand_outside_and_their_buildings_do_not_touch()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var world = Lands.World(seed);
            var buildings = world.All<Building>().Select(item => item.Component).ToArray();
            Assert.Equal(4, buildings.Length);
            Assert.Equal(buildings.Sum(building => building.Cells().Count()), buildings.SelectMany(building => building.Cells()).Distinct().Count());
            foreach (var (person, _) in world.All<Citizen>())
            {
                var cell = Cell.Of(world.Get<Position>(person));
                Assert.DoesNotContain(buildings, building => building.Covers(cell));
            }
        }
    }

    // The least that lives for ever and grows, measured for #528. The growth begins when the player begins.
    [Fact]
    public void Each_city_of_Rome_begins_with_two_families_two_huts_and_little_bread()
    {
        var world = NewGame.Create(GameChoices.Land(7) with { Neighbors = [Civilization.Rome] }, []);
        Assert.Equal(2, Ownership.Cities(world).Count);
        foreach (var city in Ownership.Cities(world))
        {
            Assert.Equal([Role.Home, Role.Home, Role.Store, Role.Farm], Ownership.All<Building>(world, city).Select(item => item.Component.Role).Order());
            Assert.Equal(30, Assert.Single(Ownership.All<Field>(world, city)).Component.Cells.Count);
            Assert.Equal((48, 48), (Pantry.Count(world, city, Good.Bread), GoodKinds.Foods.Append(Good.Grain).Sum(food => Pantry.Count(world, city, food))));

            var people = Ownership.All<Citizen>(world, city);
            var mothers = people.Where(item => item.Component.Sex == Sex.Female && Family.Of(world, item.Entity).Partner != 0).ToArray();
            Assert.Equal((6, 2), (people.Count, mothers.Length));
            Assert.All(mothers, mother => Assert.Single(people, child => Family.Of(world, child.Entity).Mother == mother.Entity.Id));
        }
    }

    // The bread lasts until the first harvest, so a new game begins with no warning about food.
    [Fact]
    public void A_new_game_begins_with_no_notice()
    {
        foreach (var land in (ulong[])[1, 7, 18])
        {
            var world = NewGame.Create(GameChoices.Land(land), GameRules.Systems());
            while (world.Now < 30 * 60 * World.TicksPerSecond)
            {
                world.Tick();
                Assert.DoesNotContain(world.All<Notice>(), item => item.Component.Severity != Severity.Info);
            }
        }
    }

    // Wood and stone for the first buildings only. Egypt has food for the first days too.
    [Theory]
    [InlineData(Civilization.Rome)]
    [InlineData(Civilization.Egypt)]
    public void Each_city_begins_with_only_what_its_first_days_need(Civilization people)
    {
        var world = NewGame.Create(GameChoices.Land(7) with { People = people, Neighbors = [people] }, []);
        foreach (var city in Ownership.Cities(world))
        {
            int Count(Good good) => Pantry.Count(world, city, good);
            Assert.Equal(people == Civilization.Rome ? (16, 12, 6, 0, 0, 48) : (24, 0, 24, 24, 0, 60), (Count(Good.Wood), Count(Good.Straw), Count(Good.Stone), Count(Good.Grain), Count(Good.Flour), Count(Good.Bread)));

            // One axe and two field tools. People make all others.
            Assert.Equal((1, 2, 3), (Count(Good.StoneAxe), Count(Good.WoodFieldTools), GoodKinds.Tools.Sum(Count)));

            // The stone brings water and bread, also with no quarry. A temple must wait for one.
            int Stones(BuildingType type) => Culture.PeopleOf(world, city).Of(type).Cost[Good.Stone];
            // Rome begins with less. It has the stones of its first well, and free hands gather the others.
            Assert.InRange(Stones(Culture.PeopleOf(world, city).First(Role.Water)), 1, Count(Good.Stone));
            Assert.InRange(Culture.PeopleOf(world, city).FoodChain.Append(Role.Water).Select(Culture.PeopleOf(world, city).First).Sum(Stones), 1, people == Civilization.Rome ? 24 : Count(Good.Stone));
            var temple = Culture.PeopleOf(world, city).Of(BuildingType.Temple).Cost;
            Assert.True(temple[Good.Stone] + temple[Good.Block] > Count(Good.Stone) + Count(Good.Block));
            Assert.Equal(0, Stones(BuildingType.Quarry));
        }
        Assert.Equal(2, Ownership.Cities(world).Count);
    }

    // The first place that a farm fits on this land has no soil beside it. The second neighbor stood there with a farm and no field.
    [Fact]
    public void Each_neighbor_begins_with_a_whole_field()
    {
        var world = NewGame.Create(GameChoices.Land(18) with { Neighbors = [Civilization.Rome, Civilization.Rome] }, GameRules.Systems());
        Assert.Equal(3, world.All<Field>().Count);
        Assert.All(world.All<Field>(), farm => Assert.Equal(30, farm.Component.Cells.Count));
    }
}

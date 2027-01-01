using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Tests.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Herding;

public class WildHerdTests
{
    private const int Year = Calendar.TicksPerYear;

    [Fact]
    public void The_young_of_a_deer_come_in_spring_and_those_of_rabbits_in_each_warm_season()
    {
        var town = new SmallTown(96);
        var (deer, rabbits) = (WildHerds.Add(town.World, HerdType.Deer, SmallTown.At(30, 30), 2, 0), WildHerds.Add(town.World, HerdType.Rabbits, SmallTown.At(70, 70), 2, 0));
        int Count(Entity herd) => Herds.Count(town.World.Get<WildHerd>(herd));
        town.WaitUntil(Calendar.TicksPerSeason + 100);
        Assert.Equal((4, 5), (Count(deer), Count(rabbits)));
        town.WaitUntil(Year + 100);
        Assert.Equal(5, Count(deer));
        Assert.InRange(Count(rabbits), 4, HerdKinds.Of(HerdType.Rabbits).Most);

        // They never fill the land.
        town.WaitUntil((8 * Year) + 100);
        Assert.Equal(HerdKinds.Of(HerdType.Deer).Most, Count(deer));
        Assert.Equal(HerdKinds.Of(HerdType.Rabbits).Most, Count(rabbits));
    }

    [Fact]
    public void A_land_with_no_animals_gets_new_ones_from_the_edge_of_the_map()
    {
        var town = new SmallTown(96);
        town.Tree(40, 40);
        town.WaitUntil(Calendar.FourDays - 100);
        Assert.Empty(town.World.All<WildHerd>());
        town.WaitUntil(Calendar.FourDays + 10);
        Assert.Equal([HerdType.Deer, HerdType.Rabbits, HerdType.WildPigs], town.World.All<WildHerd>().Select(item => item.Component.Type).Order());
        Assert.All(town.World.All<WildHerd>(), item =>
        {
            var at = Cell.Of(Herds.At(item.Component, town.World.Now));
            Assert.True(Math.Min(Math.Min(at.C, at.R), Math.Min(95 - at.C, 95 - at.R)) < 9, $"{at}");
        });
    }

    [Fact]
    public void A_herd_runs_from_a_person_who_comes_too_near_and_never_through_water()
    {
        var town = new SmallTown(96, (c, _) => c is > 60 and < 66 ? Ground.River : Ground.Grass);
        var herd = WildHerds.Add(town.World, HerdType.Deer, SmallTown.At(50, 50), 6, 0);
        var person = town.Puppet(44, 50);
        for (var i = 0; i < 3_000; i++)
        {
            town.Run(1);
            var at = Herds.At(town.World.Get<WildHerd>(herd), town.World.Now);
            Assert.True(at.X < 61 * Land.CellSize, $"{at}");
            if (i % 200 == 0)
            {
                town.World.Set(person, new Position(at.X - 4_000, at.Z));
            }
        }
        Assert.False(Reach.Near(SmallTown.At(50, 50), Herds.At(town.World.Get<WildHerd>(herd), town.World.Now), 20_000));
    }

    // A spear or an animal outside the map would stop the game.
    [Fact]
    public void No_animal_ever_stands_outside_the_map()
    {
        var town = new SmallTown(40);
        var herd = WildHerds.Add(town.World, HerdType.Deer, SmallTown.At(20, 20), 8, 0);
        for (var i = 0; i < 40; i++)
        {
            var before = town.World.Get<WildHerd>(herd);
            WildHerds.Scare(town.World, herd, new(before.To.X - (i % 3 * 900) - 500, before.To.Z + (i % 5 * 700) - 1_000), town.World.Now, OpenLand.Of(town.World));
            var now = town.World.Get<WildHerd>(herd);
            Assert.All(Herds.Numbers(now), animal => Assert.True(Placement.TheLand(town.World).Has(Cell.Of(Herds.Spot(now, animal, now.Until + (i * 97))))));
        }
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(7UL)]
    [InlineData(23UL)]
    public void Each_village_begins_with_animals_near_it_and_they_stand_on_free_ground(ulong seed)
    {
        var world = NewGame.Create(GameChoices.Land(seed) with { Neighbors = [Civilization.Rome, Civilization.Rome] }, []);
        var herds = world.All<WildHerd>().Select(item => item.Component).ToArray();
        foreach (var city in Ownership.Cities(world))
        {
            var middle = Ownership.Middle(world, city);
            var near = herds.Where(herd => Reach.Near(herd.Home, middle, 150_000)).Select(herd => herd.Type).ToArray();
            Assert.Contains(HerdType.Deer, near);
            Assert.DoesNotContain(herds, herd => herd.Type == HerdType.WildPigs && Reach.Near(herd.Home, middle, 100_000));
            Assert.True(near.Count(type => type == HerdType.Rabbits) >= 2, $"{city}: {string.Join(' ', near)}");
        }
        Assert.Contains(herds, herd => herd.Type == HerdType.WildPigs);
        Assert.InRange(herds.Length, 14, 40);
        Assert.All(herds, herd =>
        {
            Assert.DoesNotContain(world.All<Building>(), building => Reach.Near(building.Component.Middle, herd.Home, 20_000));
            Assert.Equal(Ground.Grass, world.All<Land>().Single().Component.GroundAt(herd.Home.X, herd.Home.Z));
        });
    }

    [Fact, Trait("Time", "Long")]
    public void Ten_years_with_four_camps_leave_animals_in_the_land()
    {
        var town = new SmallTown(96);
        var store = town.Building(BuildingType.Store, 44, 44, 0, (Good.StoneSpear, 8));
        foreach (var (c, r) in new[] { (34, 34), (58, 34), (34, 58), (58, 58) })
        {
            town.Building(BuildingType.HuntersCamp, c, r);
        }
        foreach (var (type, c, r) in new[] { (HerdType.Deer, 20, 20), (HerdType.Deer, 76, 76), (HerdType.Rabbits, 20, 76), (HerdType.Rabbits, 76, 20), (HerdType.WildPigs, 48, 14) })
        {
            WildHerds.Add(town.World, type, SmallTown.At(c, r), 4, 0);
        }
        for (var i = 0; i < 12; i++)
        {
            town.Person(40 + i, 42);
        }
        var eaten = 0;
        for (var i = 0; i < 40; i++)
        {
            town.Run(Calendar.TicksPerDay);
            eaten += town.Stored(store, Good.Meat);
            town.World.Set(store, new Stock(town.World.Get<Stock>(store).Held.With(Good.Meat, -town.Stored(store, Good.Meat))));
            Assert.All(town.World.All<WildHerd>(), item => Assert.True(Herds.Count(item.Component) >= 2));
        }
        Assert.True(eaten > 200, $"{eaten}");
        Assert.True(town.World.All<WildHerd>().Count >= 4);
    }
}

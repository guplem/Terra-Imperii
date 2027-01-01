using System.Runtime.CompilerServices;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Trails;
using Xunit;

namespace Terra.Sim.Tests.Civilizations;

public sealed class CivilizationTests
{
    private static SmallTown Egyptian()
    {
        var town = new SmallTown();
        Culture.Settle(town.World, Civilization.Egypt);
        return town;
    }

    // The numbers were the same before and after the civilizations came. The culture, the history, the choices, what a store calls, the nearest store of a home, the lives of
    // the people and the news of a wedding stay out of them, so only another start or another rule changes them. The second number changed one
    // time with the coins, because the chest takes the number of an entity, and each person after it has the next one.
    // It changed again with #599, because a falling tree keeps who cut it and a notice can have several pieces. Without these two components it stayed the same.
    // Both changed with #528, because Rome begins with less.
    // The second one changed with #533, because the budget, the purses and the near stores have other fields. Without these three it stayed the same.
    [Fact]
    public void Rome_plays_as_before_the_civilizations()
    {
        var world = NewGame.Create(GameChoices.Land(12), GameRules.Systems());
        ulong WithoutCulture()
        {
            var copy = world.Copy([]);
            foreach (var (entity, _) in copy.All<Culture>())
            {
                copy.Remove<Culture>(entity);
            }
            foreach (var (entity, _) in copy.All<CityKnowledge>())
            {
                copy.Remove<CityKnowledge>(entity);
                copy.Remove<BuildingsKnown>(entity);
            }
            foreach (var (store, _) in copy.All<Terra.Sim.Work.StoreCall>())
            {
                copy.Remove<Terra.Sim.Work.StoreCall>(store);
            }
            foreach (var (home, _) in copy.All<Terra.Sim.Homes.NearStore>())
            {
                copy.Remove<Terra.Sim.Homes.NearStore>(home);
            }
            foreach (var (person, _) in copy.All<Life>())
            {
                copy.Remove<Life>(person);
            }
            foreach (var (land, _) in copy.All<Land>())
            {
                copy.Remove<StageReached>(land);
                copy.Remove<CityHistory>(land);
                copy.Remove<GameChoices>(land);
                copy.Remove<GoodsLog>(land);
                copy.Remove<WornGround>(land);
            }
            foreach (var (chest, _) in copy.All<Terra.Sim.Money.Chest>())
            {
                copy.Remove<Terra.Sim.Money.Chest>(chest);
            }
            return copy.StateHash();
        }
        Assert.Equal(Civilization.Rome, Culture.Of(world));
        Assert.Single(world.All<Culture>());
        Assert.Equal(12834799626014447188UL, WithoutCulture());
        for (var i = 0; i < 1_500; i++)
        {
            world.Tick();
        }
        Assert.Equal(6685463555223927558UL, WithoutCulture());
    }

    [Fact]
    public void A_city_with_no_culture_is_Roman() => Assert.Equal(Civilization.Rome, Culture.Of(new SmallTown(8).World));

    [Fact]
    public void Each_city_builds_in_its_own_way()
    {
        var world = NewGame.Create(GameChoices.Land(12) with { Neighbors = [Civilization.Egypt] }, GameRules.Systems());
        var city = Assert.Single(world.All<City>()).Entity.Id;
        Assert.Equal((Civilization.Rome, Civilization.Egypt), (Culture.Of(world), Culture.Of(world, city)));

        // Its mayor also builds with orders.
        for (var i = 0; i < 2 * Calendar.TicksPerDay && Ownership.All<Building>(world, city).Count <= 5; i++)
        {
            world.Tick();
        }
        Assert.True(Ownership.All<Building>(world, city).Count > 5, "The neighbor built nothing.");
        Assert.All(world.All<Building>(), item => Assert.Equal(Culture.OfThing(world, item.Entity), item.Component.Builders));
    }

    [Fact]
    public void An_Egyptian_village_has_Egyptian_buildings_that_do_not_touch()
    {
        foreach (var world in new[] { NewGame.Create(GameChoices.Land(12) with { People = Civilization.Egypt }, GameRules.Systems()), NewGame.Create(GameChoices.At("latium") with { People = Civilization.Egypt }, GameRules.Systems()) })
        {
            var buildings = world.All<Building>().Select(item => item.Component).ToArray();
            Assert.Equal(Civilization.Egypt, Culture.Of(world));
            Assert.All(buildings, building => Assert.Equal(Civilization.Egypt, building.Builders));
            Assert.Equal(buildings.Sum(building => building.Cells().Count()), buildings.SelectMany(building => building.Cells()).Distinct().Count());
        }
    }

    [Fact]
    public void Each_order_and_each_exchange_builds_in_the_way_of_the_city()
    {
        var town = Egyptian();
        town.Order(new PlaceBuilding(BuildingType.Well, 10, 10, 0));
        town.Order(new PlaceFarm(30, 30, 0, Farming.Farms.Suggest(town.World, Culture.Plan(town.World, BuildingType.Farm, 30, 30, 0), 20)));
        town.Order(new PlaceRoad(new([new(5, 5)])));
        town.Run(1);
        Assert.Equal(3, town.World.All<Building>().Count);
        Assert.All(town.World.All<Building>(), item => Assert.Equal(Civilization.Egypt, item.Component.Builders));

        // A Roman house in an Egyptian city, such as one that the city took over.
        var foreign = town.Building(BuildingType.Hut, 45, 45);
        Materials(town);
        town.Know(BuildingType.BrickHouse);
        town.Order(new Replace(foreign.Id, BuildingType.BrickHouse));
        town.Run(1);
        Assert.Equal(Civilization.Rome, town.World.Get<Building>(foreign).Builders);
        Assert.Equal(Civilization.Egypt, town.World.Get<Demolition>(foreign).Next!.Builders);
    }

    [Fact]
    public void Another_civilization_can_need_a_larger_site_for_the_same_work()
    {
        var (roman, egyptian) = (BuildingKinds.Of(BuildingType.Temple, Civilization.Rome), BuildingKinds.Of(BuildingType.Temple, Civilization.Egypt));
        Assert.Equal((5, 6), (roman.Width, roman.Depth));
        Assert.Equal((5, 8), (egyptian.Width, egyptian.Depth));
        Assert.Equal(roman, egyptian with { Depth = 6, Cost = roman.Cost });
        var town = Egyptian();
        var well = new Building(BuildingType.Well, 20, 20, 1) { Builders = Civilization.Egypt };
        Assert.Equal((3, 4), (well.Columns, well.Rows));
        Construction.Found(town.World, well, true);
        Assert.Equal(Refusal.SomethingInTheWay, Placement.Check(town.World, Culture.Plan(town.World, BuildingType.Hut, 21, 23, 0), Ownership.FirstCity));
    }

    [Fact]
    public void A_villa_comes_in_the_place_of_a_house_and_the_entrance_stays()
    {
        var town = Egyptian();
        var house = Construction.Found(town.World, Culture.Plan(town.World, BuildingType.Hut, 30, 30, 0), true);
        var entrance = town.World.Get<Building>(house).Entrance;
        Materials(town);
        town.Know(BuildingType.BrickHouse);
        town.Order(new Replace(house.Id, BuildingType.BrickHouse));
        town.Run(1);
        var villa = town.World.Get<Demolition>(house).Next!;
        Assert.Equal((entrance, 7, 9), (villa.Entrance, villa.Columns, villa.Rows));
    }

    // A home waits until all of the new one is in the city.
    private static void Materials(SmallTown town) => town.Building(BuildingType.Store, 10, 45, 0, [.. GoodKinds.All.Where(good => good != Good.None).Select(good => (good, 80))]);

    [Fact]
    public void The_hash_knows_who_built_a_building()
    {
        var building = new Building(BuildingType.Well, 1, 2, 0);
        Assert.DoesNotContain("Rome", $"{building}");
        Assert.NotEqual($"{building}", $"{building with { Builders = Civilization.Egypt }}");
    }

    [Fact]
    public void A_save_keeps_the_civilization()
    {
        var world = NewGame.Create(GameChoices.Land(3) with { People = Civilization.Egypt }, []);
        var loaded = SaveFile.Read(SaveFile.Write(world, new SaveHeader { City = 1 }, []), []);
        Assert.Equal(Civilization.Egypt, Culture.Of(loaded));
        Assert.Equal(world.StateHash(), loaded.StateHash());
    }

    [Fact]
    public void A_city_of_the_first_format_is_Roman()
    {
        var file = Path.Combine(Here(), "..", "Saves", "format-1-town.terra");
        var world = SaveFile.Read(File.ReadAllBytes(file), []);
        Assert.Equal(Civilization.Rome, Culture.Of(world));
        Assert.All(world.All<Building>(), item => Assert.Equal(Civilization.Rome, item.Component.Builders));
    }

    private static string Here([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;
}

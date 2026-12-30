using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Civilizations.Peoples;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Goods;

/// <summary>
/// A field with a chest, a shelter and a timber house are only names and rows, which the project file adds. No other rule knows
/// them. So Rome can grow in steps: see "Add a building" in docs/architecture.md.
/// </summary>
public sealed class NewBuildingTests
{
    // Romans with all buildings of today and the three new ones.
    private static readonly Civilization Builders = (Civilization)210;

    // Romans who know only the new farm and the new store.
    private static readonly Civilization Beginners = (Civilization)211;

    static NewBuildingTests()
    {
        PeopleKinds.Add(Builders, People(type => type is not (BuildingType.FieldChest or BuildingType.Shelter)));
        PeopleKinds.Add(Beginners, People(type => type is not (BuildingType.FieldChest or BuildingType.Shelter or BuildingType.Farm or BuildingType.Store or BuildingType.Hut or BuildingType.TimberHouse or BuildingType.BrickHouse)));
    }

    private static PeopleKind People(Func<BuildingType, bool> knows)
    {
        BuildingList all = [];
        foreach (var type in Rome.Kind.Buildings.Concat([BuildingType.SmallFarm, BuildingType.SmallStore, BuildingType.LongHouse]).Where(knows))
        {
            all.Add(type);
        }
        return new(all, Rome.Kind.Towns, Rome.Kind.Book, [.. Rome.Kind.Carriers]);
    }

    [Fact]
    public void A_role_has_many_buildings_and_the_simplest_comes_first()
    {
        var people = PeopleKinds.Of(Builders);
        Assert.Equal([BuildingType.Hut, BuildingType.TimberHouse, BuildingType.LongHouse, BuildingType.BrickHouse], people.All(Role.Home));
        Assert.Equal([BuildingType.SmallFarm, BuildingType.Farm, BuildingType.EstateFarm], people.All(Role.Farm));
        Assert.Equal((BuildingType.SmallStore, BuildingType.SmallFarm), (people.First(Role.Store), people.First(Role.Farm)));
        Assert.Equal([Role.Farm, Role.Mill, Role.Kitchen], people.FoodChain);
    }

    [Fact]
    public void A_computer_city_begins_with_the_simple_buildings_and_grows_with_the_better_ones()
    {
        // On some lands, such as 10 and 15, the huts already give all the beds that the city wants. Then it needs no better home.
        var (world, city) = Play(Builders, 4, land: 13);
        Assert.True(Count(world, city, BuildingType.TimberHouse) + Count(world, city, BuildingType.LongHouse) + Count(world, city, BuildingType.BrickHouse) > 0, "No better home.");
        Assert.True(Count(world, city, BuildingType.SmallFarm) > 0 && Count(world, city, BuildingType.Farm) + Count(world, city, BuildingType.EstateFarm) > 0, "Not both kinds of farms.");
        Assert.True(Ownership.All<Needs>(world, city).Count > 20);
        Assert.True(Ownership.All<Building>(world, city).Where(item => item.Component.Kind.Home is { Beds: >= 6 })
            .Any(item => world.Has<Household>(item.Entity)), "Nobody lives in a better home.");
    }

    [Fact]
    public void A_city_lives_with_only_the_new_farm_store_and_home()
    {
        var (world, city) = Play(Beginners, 2);
        Assert.True(Ownership.All<Needs>(world, city).Count > 15);
        Assert.True(Count(world, city, BuildingType.LongHouse) > 3);
        Assert.Contains(Ownership.All<Building>(world, city), item => item.Component.Type == BuildingType.SmallStore && Storage.IsStore(world, item.Entity));
    }

    [Fact]
    public void A_choice_of_the_work_counts_for_each_building_of_the_role()
    {
        var town = new SmallTown();
        Culture.Settle(town.World, Builders);
        town.Order(new ChooseImportance(BuildingType.Farm, Importance.High));
        town.Run(1);
        Assert.Equal(Importance.High, Importances.Of(town.World, Ownership.FirstCity, BuildingType.SmallFarm));
        Assert.Equal(Importance.Normal, Importances.Of(town.World, Ownership.FirstCity, BuildingType.Mill));
    }

    [Fact]
    public void An_order_and_a_save_keep_the_kind_of_the_farm()
    {
        var town = new SmallTown();
        var field = Farms.Suggest(town.World, Culture.Plan(town.World, BuildingType.SmallFarm, 20, 20, 0), 20);
        town.Order(new PlaceFarm(20, 20, 0, field, BuildingType.SmallFarm));
        var loaded = SaveFile.Read(SaveFile.Write(town.World, new() { Version = "1.0.0" }, []), GameRules.Systems());

        // A save has no name for the people of a test, so they come after it.
        Culture.Settle(loaded, Builders);
        loaded.Tick();
        Assert.Equal(BuildingType.SmallFarm, Assert.Single(loaded.All<Building>()).Component.Type);
        Culture.Settle(town.World, Builders);
        town.Run(1);

        // A mill has no field.
        town.Order(new PlaceFarm(40, 40, 0, field, BuildingType.Mill));
        town.Run(1);
        Assert.Single(town.World.All<Building>());
    }

    private static int Count(World world, int city, BuildingType type) => Ownership.All<Building>(world, city).Count(item => item.Component.Type == type);

    private static (World World, int City) Play(Civilization people, int years, ulong land = 3)
    {
        var world = NewGame.Create(GameChoices.Land(land) with { Neighbors = [new(people, RivalSkill.Hard)] }, GameRules.Systems());
        for (var i = 0; i < years * Calendar.TicksPerYear; i++)
        {
            world.Tick();
        }
        return (world, Ownership.Cities(world)[^1]);
    }
}

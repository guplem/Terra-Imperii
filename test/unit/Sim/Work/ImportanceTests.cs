using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// The importance steers only who comes alone. A camp and a quarry share the hands of a small town with enough food.
public sealed class ImportanceTests
{
    private readonly SmallTown _town = new(ground: (c, r) => c > 40 && r > 40 ? Ground.Stone : Ground.Grass);
    private readonly Entity _camp;

    public ImportanceTests()
    {
        _town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 10), (Good.Bread, 800));
        _camp = _town.Building(BuildingType.WoodCamp, 10, 10, 0, (Good.StoneAxe, 3));
        for (var i = 0; i < 30; i++)
        {
            _town.Tree(8 + (i % 10 * 2), 18 + (i / 10 * 2));
        }
    }

    private World World => _town.World;

    private Entity Quarry() => _town.Building(BuildingType.Quarry, 44, 44, 0, (Good.StonePick, 3));

    private int[] Workers(Entity place) => [.. HireSystem.Workers(World, place).Select(worker => worker.Id)];

    private Entity[] People(int count) => [.. Enumerable.Range(0, count).Select(i => _town.Settler(20 + i, 28))];

    private void Choose(BuildingType type, Importance importance)
    {
        _town.Order(new ChooseImportance(type, importance));
        _town.Run(40);
        Assert.Empty(World.All<RefusedOrder>());
    }

    [Fact]
    public void A_low_importance_sends_nobody_away_without_a_reason()
    {
        People(6);
        _town.Run(40);
        var before = Workers(_camp);
        Assert.Equal(3, before.Length);
        Choose(BuildingType.WoodCamp, Importance.Low);
        Assert.Equal(before, Workers(_camp));
    }

    [Fact]
    public void The_people_of_an_unimportant_work_go_first_but_nobody_with_a_pin()
    {
        People(6);
        _town.Run(40);
        var sent = Workers(_camp)[0];
        _town.Order(new AssignJob(sent, _camp.Id));
        Choose(BuildingType.WoodCamp, Importance.Low);
        var quarry = Quarry();
        _town.Run(100);
        Assert.Equal(2, Workers(quarry).Length);
        Assert.Contains(sent, Workers(_camp));
        Assert.Equal(new Job(_camp.Id, true), World.Get<Job>(new(sent)));
    }

    [Fact]
    public void The_free_places_of_an_important_work_fill_first()
    {
        var quarry = Quarry();
        Choose(BuildingType.Quarry, Importance.High);
        People(6);
        _town.Run(40);
        Assert.Equal(2, Workers(quarry).Length);
    }

    [Fact]
    public void An_important_work_calls_people_but_leaves_one_in_each_other_place_and_takes_nobody_with_a_pin()
    {
        People(6);
        _town.Run(40);
        var before = Workers(_camp);
        _town.Order(new AssignJob(before[0], _camp.Id));
        var quarry = Quarry();
        Choose(BuildingType.Quarry, Importance.High);
        _town.Run(60);
        Assert.Equal(2, Workers(quarry).Length);
        Assert.Contains(before[0], Workers(_camp));
    }

    // An important work took the second cutter, and the cold called the same person back in the next moment.
    [Fact]
    public void Nobody_goes_to_and_fro_between_an_important_work_and_the_wood_of_cold_homes()
    {
        for (var i = 0; i < 8; i++)
        {
            World.Set(_town.Building(BuildingType.Hut, 5 + (i * 6), 60), new Household(4, false, 0, false, false));
        }
        var quarry = Quarry();
        People(7);
        Choose(BuildingType.Quarry, Importance.High);

        var (before, changes) = (Workers(quarry), 0);
        for (var i = 0; i < 40; i++)
        {
            _town.Run(10);
            var now = Workers(quarry);
            changes += now.Except(before).Count();
            before = now;
        }
        Assert.InRange(changes, 0, 1);
        Assert.NotEmpty(Workers(_camp));
    }

    [Fact]
    public void A_new_place_gets_its_first_person_from_an_important_one()
    {
        var quarry = Quarry();
        Choose(BuildingType.Quarry, Importance.High);
        People(7);
        _town.Until(() => Workers(quarry).Length == 2, 200);
        var pit = _town.Building(BuildingType.ClayPit, 20, 44);
        _town.Until(() => Workers(pit).Length == 1, 200);
        Assert.NotEmpty(Workers(quarry));
    }

    // Practice needs nobody, so it is no reason to leave.
    [Fact]
    public void Nobody_leaves_an_unimportant_work_for_one_that_needs_nobody()
    {
        People(4);
        _town.Until(() => Workers(_camp).Length == 3, 200);
        Choose(BuildingType.WoodCamp, Importance.Low);
        _town.Building(BuildingType.TrainingGround, 20, 44);
        _town.Run(200);
        Assert.Equal(3, Workers(_camp).Length);
    }

    // Without the hunger, an important quarry fills all its places.
    [Theory]
    [InlineData(800, 3)]
    [InlineData(0, 2)]
    public void In_a_hunger_only_the_food_can_matter_most(int bread, int diggers)
    {
        var town = new SmallTown(ground: (c, r) => c > 40 && r > 40 ? Ground.Stone : Ground.Grass);
        town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, bread), (Good.Wood, 60));
        town.Building(BuildingType.School, 10, 10, 0, (Good.Bread, 8), (Good.Wood, 8));
        town.Building(BuildingType.ClayPit, 10, 30);
        var quarry = town.Building(BuildingType.BlockQuarry, 44, 44, 0, (Good.StonePick, 3));
        town.Order(new ChooseImportance(BuildingType.BlockQuarry, Importance.High));
        town.Run(20);
        for (var i = 0; i < 7; i++)
        {
            town.Settler(20 + i, 28);
        }
        town.Run(40);
        Assert.Equal(diggers, HireSystem.Workers(town.World, quarry).Count);
    }

    // Nobody stands in a store with nothing to carry, however important it is.
    [Fact]
    public void An_important_store_gets_only_the_people_who_have_something_to_carry()
    {
        var quarry = Quarry();
        People(6);
        Choose(BuildingType.Store, Importance.High);
        _town.Run(100);
        var stores = World.All<Building>().Where(item => item.Component.Type == BuildingType.Store).ToArray();
        Assert.All(stores, store => Assert.InRange(Workers(store.Entity).Length, 0, StoreWork.Wanted(World, store.Entity)));
        Assert.NotEmpty(Workers(quarry));
    }

    // A site waits for stone. Nobody would tell the player why, so one person still digs it.
    [Fact]
    public void An_unimportant_quarry_still_gives_the_stone_of_a_site()
    {
        var quarry = Quarry();
        Choose(BuildingType.Quarry, Importance.Low);
        for (var i = 0; i < 3; i++)
        {
            _town.Site(BuildingType.BrickHouse, 2 + (i * 12), 50);
        }
        People(3);
        _town.Until(() => Workers(quarry).Length == 1, 400);
    }

    // Nobody wants a hungry city, only fewer hands in a good time.
    [Theory]
    [InlineData(800, Importance.Low)]
    [InlineData(0, Importance.Normal)]
    public void Hunger_goes_before_the_choice_of_the_player(int bread, Importance counts)
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, bread));
        town.Settler(20, 20);
        town.Order(new ChooseImportance(BuildingType.Farm, Importance.Low));
        town.Run(1);
        Assert.Equal(counts, Supply.ImportanceNow(town.World, Ownership.FirstCity, BuildingType.Farm));

        // The berries count too. In a young village they are the only food.
        var gatherers = Culture.PeopleOf(town.World).First(Role.Gather);
        town.Order(new ChooseImportance(gatherers, Importance.Low));
        town.Run(1);
        Assert.Equal(counts, Supply.ImportanceNow(town.World, Ownership.FirstCity, gatherers));
    }
}

using Terra.Measure;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Civilizations;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// The work follows what the city needs.
public sealed class SupplyTests
{
    private const int Day = Calendar.TicksPerDay;

    /// <summary>Three cutters with a forest beside the camp, and a store. Nobody can cross the river.</summary>
    internal static (SmallTown Town, Entity Camp, Entity Store) Forest(int logs)
    {
        var town = new SmallTown(ground: (_, r) => r is 54 or 55 ? Ground.River : Ground.Grass);
        var store = town.Building(BuildingType.Store, 30, 30, 0, (Good.Wood, logs));
        var camp = town.Building(BuildingType.WoodCamp, 40, 40, 0, (Good.StoneAxe, 3));
        for (var i = 0; i < 80; i++)
        {
            town.Tree(38 + (i % 10), 46 + (i / 10));
        }
        for (var i = 0; i < 4; i++)
        {
            town.Person(36 + i, 38);
        }
        return (town, camp, store);
    }

    private static int Workers(SmallTown town, Entity place) => HireSystem.Workers(town.World, place).Count;

    [Fact]
    public void A_camp_stops_when_the_city_has_plenty_and_its_people_go_to_other_work()
    {
        var (town, camp, store) = Forest(0);
        town.Run(Day);
        Assert.Equal(0, Workers(town, camp));
        Assert.InRange(town.Total(Good.Wood), 40, 47);
        Assert.Equal(town.Total(Good.Wood), town.Stored(store, Good.Wood));
        Assert.Empty(town.World.All<Pile>());

        // A new site asks for logs, so the camp works again.
        town.Building(BuildingType.Market, 10, 10);
        town.Site(BuildingType.Market, 20, 14);
        town.Until(() => town.World.All<Errand>().Any(item => item.Component.Kind == ErrandKind.Chop), 600);
    }

    [Fact]
    public void The_choice_of_the_player_changes_how_much_wood_the_city_keeps()
    {
        int Logs(Effort effort)
        {
            var (town, _, _) = Forest(0);
            town.Order(new ChooseEffort(BuildingType.WoodCamp, effort));
            town.Run(Day);
            Assert.Empty(town.World.All<RefusedOrder>());
            return town.Total(Good.Wood);
        }
        Assert.InRange(Logs(Effort.Less), 20, 26);
        Assert.InRange(Logs(Effort.More), 70, 87);
    }

    [Fact]
    public void Nobody_cuts_a_tree_for_a_log_that_finds_no_shelf()
    {
        var (town, _, _) = Forest(80);
        town.Order(new ChooseEffort(BuildingType.WoodCamp, Effort.More));
        town.Run(1_000);
        Assert.Equal(80, town.Total(Good.Wood));
    }

    [Fact]
    public void A_quarry_stops_when_the_city_has_plenty_of_stone()
    {
        var town = new SmallTown(ground: (c, r) => c > 40 && r > 40 ? Ground.Stone : Ground.Grass);
        town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 60));
        town.Building(BuildingType.Quarry, 44, 44, 0, (Good.StonePick, 3));
        for (var i = 0; i < 4; i++)
        {
            town.Person(40 + i, 38);
        }
        town.Run(1_500);
        Assert.Equal(60, town.Total(Good.Stone));
        town.Order(new ChooseEffort(BuildingType.Quarry, Effort.More));
        town.Run(1_500);
        Assert.True(town.Total(Good.Stone) > 60);
    }

    /// <summary>Eight people, so six of them have a job. Without hunger, the farm and the camp share them.</summary>
    private static (SmallTown Town, Entity Farm, Entity[] Camps) FarmAndCamps(int bread)
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, bread));
        town.Building(BuildingType.Well, 36, 31);
        Entity[] camps = [town.Building(BuildingType.WoodCamp, 44, 10), town.Building(BuildingType.WoodCamp, 44, 20)];
        for (var i = 0; i < 40; i++)
        {
            town.Tree(52 + (i % 8), 10 + (i / 8 * 2));
        }
        for (var i = 0; i < 8; i++)
        {
            town.Settler(28 + i, 36);
        }
        return (town, town.Farm(12, 20, 40), camps);
    }

    [Fact]
    public void With_little_food_the_new_hands_fill_the_farm_first()
    {
        var (town, farm, camps) = FarmAndCamps(0);
        town.Run(20);
        Assert.Equal(3, Workers(town, farm));
        Assert.True(camps.All(camp => Workers(town, camp) > 0));

        // With enough bread, the camps get their share.
        (town, farm, camps) = FarmAndCamps(80);
        town.Run(20);
        Assert.InRange(Workers(town, farm), 1, 2);
    }

    [Fact]
    public void People_practice_with_weapons_only_when_no_other_work_needs_them()
    {
        var (town, _, _) = FarmAndCamps(80);
        var ground = town.Building(BuildingType.TrainingGround, 20, 6);
        town.Run(200);
        Assert.Equal(0, Workers(town, ground));

        // The player can want it all the same.
        town.Order(new ChooseEffort(BuildingType.TrainingGround, Effort.More));
        town.Run(600);
        Assert.InRange(Workers(town, ground), 1, 4);
    }

    [Fact]
    public void When_the_food_runs_low_people_leave_the_camp_for_the_farm_but_not_the_ones_whom_the_player_sent()
    {
        var (town, farm, camps) = FarmAndCamps(80);
        town.Run(20);
        foreach (var worker in HireSystem.Workers(town.World, camps[0]))
        {
            town.Order(new AssignJob(worker.Id, camps[0].Id));
        }
        town.Run(20);
        var sent = HireSystem.Workers(town.World, camps[0]);
        var store = town.World.All<Building>().First(item => item.Component.Type == BuildingType.Store).Entity;
        town.World.Set(store, new Stock(Amounts.Empty));
        foreach (var (person, needs) in town.World.All<Needs>())
        {
            town.World.Set(person, needs with { Food = 300 });
        }
        town.Run(60);
        Assert.Equal(3, Workers(town, farm));
        Assert.Equal(sent, HireSystem.Workers(town.World, camps[0]));
    }

    [Fact]
    public void Less_of_a_work_leaves_one_person_there_and_the_others_do_something_else()
    {
        var (town, camp, _) = Forest(0);
        town.Run(20);
        Assert.Equal(3, Workers(town, camp));
        town.Order(new ChooseEffort(BuildingType.WoodCamp, Effort.Less));
        town.Run(20);
        Assert.Equal(1, Workers(town, camp));
        town.Order(new ChooseEffort(BuildingType.WoodCamp, Effort.Normal));
        town.Run(20);
        Assert.Equal(3, Workers(town, camp));
        Assert.Empty(town.World.All<WorkChoice>());
    }

    [Fact]
    public void More_of_a_work_takes_the_hands_before_the_other_places()
    {
        // Stone and lessons are not short, so both places are equal without a choice.
        int Diggers(Effort effort)
        {
            var town = new SmallTown(ground: (c, r) => c > 40 && r > 40 ? Ground.Stone : Ground.Grass);
            town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 10), (Good.Wood, 20));
            town.Building(BuildingType.WoodCamp, 10, 10);
            town.Tree(12, 18);
            var quarry = town.Building(BuildingType.Quarry, 44, 44);
            for (var i = 0; i < 6; i++)
            {
                town.Person(20 + i, 30);
            }
            town.Order(new ChooseEffort(BuildingType.Quarry, effort));
            town.Run(20);
            return Workers(town, quarry);
        }
        Assert.Equal(2, Diggers(Effort.Normal));
        Assert.Equal(3, Diggers(Effort.More));
    }

    [Fact]
    public void A_camp_with_no_tree_of_ours_is_empty_also_when_the_neighbor_has_a_forest()
    {
        var town = new SmallTown(100);
        var neighbor = town.World.Create();
        town.World.Set(neighbor, new City("Tusca", SmallTown.At(80, 50)));
        var camp = town.Building(BuildingType.WoodCamp, 38, 50);
        Construction.Found(town.World, new(BuildingType.Store, 80, 50, 0), true, neighbor.Id);
        town.Tree(70, 54);
        var woods = new Woods(new());
        Assert.False(woods.HasTree(town.World, camp));
        town.Tree(48, 60);
        Assert.True(woods.HasTree(town.World, camp));
    }

    [Fact]
    public void An_old_pile_far_away_comes_home_within_two_days_although_there_is_always_a_chore_near_the_store()
    {
        var town = new SmallTown(200);
        town.Building(BuildingType.Store, 10, 10);
        town.Person(12, 18);
        var far = Piles.Drop(town.World, SmallTown.At(180, 180), Good.Wood, 1);
        for (var i = 0; i < 2 * Day && town.World.Has<Pile>(far); i++)
        {
            if (i % 200 == 0)
            {
                Piles.Drop(town.World, SmallTown.At(16 + (i / 200 % 9), 20), i % 400 == 0 ? Good.Stone : Good.Grain, 1);
            }
            town.World.Tick();
        }
        Assert.False(town.World.Has<Pile>(far));
    }

    // The town of the report had 80 to 97 people, 815 spare logs in the open field and almost empty stores.
    [Fact, Trait("Time", "Long")]
    public void A_town_of_ninety_people_carries_its_mountain_of_logs_home_and_cuts_no_more()
    {
        var world = GrownCity.Create(90);
        var city = Ownership.FirstCity;
        foreach (var (entity, stock) in Ownership.All<Stock>(world, city))
        {
            world.Set(entity, new Stock(stock.Held.With(Good.Wood, -stock.Held[Good.Wood])));
        }
        var door = Ownership.All<Building>(world, city).First(item => item.Component.Type == BuildingType.WoodCamp).Component.Entrance;
        var ways = new Ways();
        for (var i = 0; Supply.Spare(world, city, Good.Wood) < 815; i++)
        {
            var cell = new Cell(door.C - 30 + (i % 20 * 3), door.R - 30 + (i / 20 * 3));
            if (ways.CanReach(world, door, cell) && !world.All<Building>().Any(item => item.Component.Covers(cell)))
            {
                Piles.Drop(world, cell.Center, Good.Wood, 4, city);
            }
        }
        var start = Supply.Spare(world, city, Good.Wood);
        for (var i = 0; i < Day; i++)
        {
            world.Tick();
            // Only a site can ask for a tree less.
            Assert.DoesNotContain(Ownership.All<Errand>(world, city), item => item.Component.Kind == ErrandKind.Chop && !world.Has<Felling>(new(item.Component.To)) && world.Has<Tree>(new(item.Component.To)));
        }
        Assert.True(Supply.Spare(world, city, Good.Wood) <= start);
        var stores = Ownership.All<Building>(world, city).Where(item => Storage.IsStore(world, item.Entity)).ToArray();
        Assert.All(stores, store => Assert.InRange(Storage.Room(world, store.Entity, Good.Wood), 0, 10));
    }

    [Fact, Trait("Time", "Long")]
    public void A_town_of_ninety_people_without_wood_cuts_what_it_needs_and_leaves_no_pile_for_two_days()
    {
        var world = GrownCity.Create(90);
        foreach (var (entity, stock) in Ownership.All<Stock>(world, Ownership.FirstCity))
        {
            world.Set(entity, new Stock(stock.Held.With(Good.Wood, -stock.Held[Good.Wood])));
        }
        var (most, oldest) = (0, 0L);
        for (var i = 0; i < 3 * Day; i++)
        {
            world.Tick();
            if (i % 100 == 0)
            {
                most = Math.Max(most, Supply.Spare(world, Ownership.FirstCity, Good.Wood));
                oldest = Math.Max(oldest, Ownership.All<Pile>(world, Ownership.FirstCity).Select(item => world.Now - item.Component.Since).DefaultIfEmpty(0).Max());
            }
        }
        Assert.InRange(most, 100, 150);
        Assert.InRange(oldest, 1, 2 * Day);
    }

    // They have no mill and no bakery. The cooks of the market make the food, so they come with the farmers before the wood.
    [Fact]
    public void A_people_that_cooks_in_the_market_sends_its_hungry_hands_there()
    {
        var town = new SmallTown();
        MaizePeople.Settle(town);
        var market = Construction.Found(town.World, Culture.Plan(town.World, BuildingType.Market, 20, 20, 0), true);
        town.Building(BuildingType.Store, 30, 40, 0, (Good.Grain, 20), (Good.Water, 10));
        town.Building(BuildingType.WoodCamp, 40, 40);
        for (var i = 0; i < 3; i++)
        {
            town.Person(30 + i, 30);
        }
        Assert.Equal(SupplyLevel.Low, Supply.Of(town.World, Ownership.FirstCity, BuildingType.Market));
        Assert.Equal(SupplyLevel.Fine, Supply.Of(town.World, Ownership.FirstCity, BuildingType.Mill));
        town.Order(new ChooseEffort(BuildingType.Market, Effort.More));
        town.Run(20);
        Assert.Empty(town.World.All<RefusedOrder>());
        Assert.Equal(1, Workers(town, market));
    }
}

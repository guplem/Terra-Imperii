using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Cities.Planning;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

// A granary, a yard and an armory keep one kind of goods, and much more of it than a general store.
public sealed class SpecialStoreTests
{
    private static readonly BuildingType[] Special = [BuildingType.Granary, BuildingType.Yard, BuildingType.Armory];

    private static int Room(SmallTown town, Entity store, Good good) => Storage.Capacity(town.World, store, good);

    [Fact]
    public void A_special_store_keeps_its_own_goods_and_more_of_them_than_a_general_one()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 4, 4);
        var warehouse = town.Building(BuildingType.Warehouse, 4, 20);
        foreach (var (type, own, most) in new (BuildingType, Good[], int)[]
        {
            (BuildingType.Granary, [Good.Grain, Good.Bread, Good.Flour, Good.Berries, Good.Greens, Good.Meat, Good.Pot], 200),
            (BuildingType.Yard, [Good.Wood, Good.Stone, Good.Straw, Good.Clay, Good.Block, Good.Bricks, Good.Ore, Good.Charcoal, Good.Metal], 150),
            (BuildingType.Armory, [Good.StoneAxe, Good.StonePick, Good.WoodSpear, Good.Spear, Good.Sling, Good.Shield, Good.HardenedSpear], 40),
        })
        {
            var special = town.Building(type, 20 + (12 * Array.IndexOf(Special, type)), 4);
            foreach (var good in GoodKinds.All)
            {
                Assert.True(Room(town, special, good) == (own.Contains(good) || (type == BuildingType.Armory && GoodKinds.IsTool(good)) || (type == BuildingType.Armory && GoodKinds.IsArm(good)) ? most : 0), $"{type}: {good}");
                Assert.True(Room(town, special, good) == 0 || Room(town, special, good) > Math.Max(Room(town, store, good), Room(town, warehouse, good)), $"{type}: {good}");
            }
        }

        // The general store is as before.
        Assert.Equal((80, 80, 16, 80, 0, 0), (Room(town, store, Good.Wood), Room(town, store, Good.Grain), Room(town, store, Good.StoneAxe), Room(town, store, Good.Clothes), Room(town, store, Good.Spear), Room(town, store, Good.Water)));
    }

    // Else a player who builds the right store would pay for a promise.
    [Fact]
    public void A_special_store_costs_less_than_a_general_one_of_the_same_stage()
    {
        var people = PeopleKinds.Of(Civilization.Rome);
        int Price(BuildingType type) => GoodKinds.All.Sum(good => people.Of(type).Cost[good] * GoodKinds.Of(good).Price);
        Assert.True(Price(BuildingType.Yard) < Price(BuildingType.Shelter) && people.Of(BuildingType.Yard).Work < people.Of(BuildingType.Shelter).Work);
        Assert.True(Price(BuildingType.Granary) < Price(BuildingType.Store) && people.Of(BuildingType.Granary).Work < people.Of(BuildingType.Store).Work);
    }

    [Fact]
    public void The_yard_comes_with_the_village_and_the_others_with_the_town_and_carpentry()
    {
        var world = NewGame.Create(GameChoices.Land(3), GameRules.Systems());
        world.Tick();
        Assert.Equal([Refusal.LaterStage, Refusal.None, Refusal.LaterStage], Special.Select(type => KnowledgeRules.Check(world, type, Ownership.FirstCity)));
        StageRules.Open(world, 1);
        Assert.Equal([Refusal.NotKnown, Refusal.None, Refusal.NotKnown], Special.Select(type => KnowledgeRules.Check(world, type, Ownership.FirstCity)));
        KnowledgeRules.Teach(world, [Piece.Carpentry]);
        Assert.All(Special, type => Assert.Equal(Refusal.None, KnowledgeRules.Check(world, type, Ownership.FirstCity)));
    }

    [Fact]
    public void Only_Rome_has_them_and_no_special_store_is_the_first_store_of_a_people()
    {
        Assert.All(Special, type => Assert.True(PeopleKinds.Of(Civilization.Rome).Builds(type) && !PeopleKinds.Of(Civilization.Egypt).Builds(type)));
        var people = PeopleKinds.Of(Civilization.Rome);
        Assert.Equal([BuildingType.Shelter, BuildingType.Store, BuildingType.Warehouse], people.All(Role.Store).Take(3));
        Assert.Equal([BuildingType.Shelter, BuildingType.Store, BuildingType.Warehouse], people.Alike(BuildingType.Shelter));
        Assert.All(Special, type => Assert.Equal([type], people.Alike(type)));
    }

    // The people of a store bring only what it keeps.
    [Fact]
    public void The_people_of_a_yard_bring_wood_and_stone_and_leave_the_grain()
    {
        var town = new SmallTown();
        var yard = town.Building(BuildingType.Yard, 20, 20);
        Piles.Drop(town.World, SmallTown.At(30, 34), Good.Wood, 2);
        Piles.Drop(town.World, SmallTown.At(34, 34), Good.Grain, 2);
        Piles.Drop(town.World, SmallTown.At(26, 34), Good.Stone, 2);
        town.Carrier(yard, 24, 30);
        town.Until(() => town.Stored(yard, Good.Wood) == 2 && town.Stored(yard, Good.Stone) == 2, 2_000);
        town.Run(1_000);
        Assert.Equal(2, town.World.All<Pile>().Single().Component.Amount);
        Assert.Equal(0, town.Stored(yard, Good.Grain));
        Assert.Equal((150, 150, 0), (Storage.Limit(town.World, yard, Good.Wood), Storage.Limit(town.World, yard, Good.Stone), Storage.Limit(town.World, yard, Good.Grain)));
    }

    // A yard has no meal. Else a family beside it would wait for bread that nobody can bring there.
    [Fact]
    public void A_family_looks_for_the_nearest_store_with_food()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 44, 44, 0, (Good.Bread, 60));
        town.Building(BuildingType.Yard, 10, 20);
        var hut = town.Building(BuildingType.Hut, 10, 10);
        var person = town.Person(12, 16);
        town.World.Set(person, Needs.Fresh);
        town.Run(700);
        Assert.Equal(store.Id, town.World.Get<NearStore>(hut).Store);
        Assert.All(town.World.All<StoreNeed>(), need => Assert.Equal(0, need.Component.Homes));

        var granary = town.Building(BuildingType.Granary, 20, 10);
        town.Run(700);
        Assert.Equal(granary.Id, town.World.Get<NearStore>(hut).Store);

        // The wood of this home still counts in a store that has wood.
        Assert.Equal(1, town.World.All<StoreNeed>().Where(item => item.Component.Least[Good.Wood] > 0 && item.Component.Homes > 0).Count(item => item.Entity != granary));
    }

    // A granary has no wood, so it takes no part of the goal away from the stores that do.
    [Fact]
    public void Only_the_stores_that_keep_a_good_share_its_goal()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 4, 4);
        var before = Supply.Part(town.World, store, Good.Wood);
        town.Building(BuildingType.Granary, 20, 4);
        Assert.Equal((before, true), (Supply.Part(town.World, store, Good.Wood), before > 0));
        var yard = town.Building(BuildingType.Yard, 30, 4);
        Assert.Equal((before / 2, before / 2), (Supply.Part(town.World, store, Good.Wood), Supply.Part(town.World, yard, Good.Wood)));
    }

    // All homes are near the granary, and both stores with wood lie far away.
    [Fact]
    public void A_granary_beside_all_homes_has_no_part_of_the_wood()
    {
        var town = new SmallTown();
        Entity[] yards = [town.Building(BuildingType.Yard, 4, 4), town.Building(BuildingType.Yard, 14, 4)];
        var granary = town.Building(BuildingType.Granary, 24, 4);
        var need = new StoreNeed(Amounts.Empty, 5, 1, false, false);
        town.World.Set(granary, need);
        Array.ForEach(yards, yard => town.World.Set(yard, need with { People = 0, Homes = 0 }));
        Assert.Equal(0, Supply.Part(town.World, granary, Good.Wood));
    }

    [Fact]
    public void An_armory_takes_the_arms_that_a_training_ground_has_on_top_of_its_own_rack()
    {
        var town = new SmallTown();
        var ground = town.Building(BuildingType.TrainingGround, 4, 4, 0, (Good.Spear, 10), (Good.Shield, 3));
        town.Run(500);
        Assert.Equal(10, town.Stored(ground, Good.Spear));
        var armory = town.Building(BuildingType.Armory, 24, 4);
        town.Carrier(armory, 22, 12);
        town.Until(() => town.Stored(armory, Good.Spear) == 6, 4_000);
        town.Run(1_000);
        Assert.Equal((4, 6, 3, 0), (town.Stored(ground, Good.Spear), town.Stored(armory, Good.Spear), town.Stored(ground, Good.Shield), town.Stored(armory, Good.Shield)));
    }

    [Fact]
    public void An_armory_lets_the_city_make_more_arms_and_the_player_can_ask_for_many()
    {
        var town = new SmallTown();
        var ground = town.Building(BuildingType.TrainingGround, 4, 4, 0, (Good.Spear, 4), (Good.Sling, 4), (Good.Shield, 4));
        Assert.Equal((4, 8), (Storage.ArmsWanted(town.World, 0, Good.Spear), AskRules.RoomToMake(town.World, ground, Good.Spear)));
        var armory = town.Building(BuildingType.Armory, 24, 4);
        Assert.Equal((12, 8), (Storage.ArmsWanted(town.World, 0, Good.Spear), AskRules.RoomToMake(town.World, ground, Good.Spear)));

        // The clearing of old times made this one, and the ground makes better ones.
        Assert.Equal(0, Racks.Wanted(town.World, 0, Good.HardenedSpear));

        // The rack is empty again, so the room in the armory counts.
        town.World.Set(ground, new Stock(Amounts.Empty));
        town.World.Set(armory, new Stock(Amounts.Of((Good.Spear, 20))));
        Assert.Equal(12, AskRules.RoomToMake(town.World, ground, Good.Spear));
        town.Order(new FixShelf(armory.Id, Good.Spear, 0, 25));
        town.Run(1);
        Assert.Equal(29, Storage.ArmsWanted(town.World, 0, Good.Spear));
        Assert.Equal(25, Storage.Limit(town.World, armory, Good.Spear));
    }

    [Fact]
    public void A_soldier_takes_the_best_arms_from_an_armory()
    {
        var town = new SmallTown();
        var armory = town.Building(BuildingType.Armory, 24, 4, 0, (Good.Spear, 1), (Good.Shield, 1), (Good.HardenedSpear, 1));
        var soldier = town.Person(20, 20);
        town.Order(new StartDuty(soldier.Id, DutyKind.Defend, 0, new([new(20, 20)])));
        town.Until(() => town.World.Get<Hands>(soldier) is { Weapon: Good.Spear, HasShield: true }, 3_000);
        Assert.Equal((0, 0, 1), (town.Stored(armory, Good.Spear), town.Stored(armory, Good.Shield), town.Stored(armory, Good.HardenedSpear)));
    }

    // The ground that people take down is like each other place: its arms are for the others.
    [Fact]
    public void A_training_ground_that_goes_away_gives_its_arms_to_the_other_one()
    {
        var town = new SmallTown();
        var old = town.Building(BuildingType.TrainingGround, 30, 30, 0, (Good.Spear, 4));
        var ground = town.Building(BuildingType.TrainingGround, 30, 44);
        for (var i = 0; i < 4; i++)
        {
            town.World.Set(town.Person(26 + i, 40), new Job(ground.Id, false));
        }
        town.Order(new Demolish(old.Id));
        town.Run(2);
        Assert.Equal((0, true), (Racks.Stay(town.World, old, Good.Spear), Storage.Offers(town.World, old, Good.Spear)));
        town.Until(() => town.Stored(ground, Good.Spear) == 4, 3_000);
    }

    [Fact]
    public void Only_a_store_that_keeps_logs_can_be_full_of_them()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Granary, 30, 30);
        town.Building(BuildingType.Armory, 40, 30);
        Piles.Drop(town.World, SmallTown.At(20, 20), Good.Wood, 1);
        Assert.Equal(SupplyLevel.Low, Supply.Of(town.World, 0, BuildingType.WoodCamp));
    }

    // A goods heap of a store that goes away must find its way to the stores that are left.
    [Fact]
    public void The_goods_of_a_demolished_yard_and_armory_lie_there_until_another_store_takes_them()
    {
        var town = new SmallTown();
        var yard = town.Building(BuildingType.Yard, 30, 30, 0, (Good.Wood, 30), (Good.Block, 12));
        var armory = town.Building(BuildingType.Armory, 40, 30, 0, (Good.Spear, 9), (Good.StoneAxe, 3));
        for (var i = 0; i < 3; i++)
        {
            town.Person(26 + i, 40);
        }
        town.Order(new Demolish(yard.Id));
        town.Order(new Demolish(armory.Id));
        town.Until(() => !town.World.Has<Building>(yard) && !town.World.Has<Building>(armory), 4_000);
        town.Run(50);
        Assert.Equal((12, 9, 3), (town.Total(Good.Block), town.Total(Good.Spear), town.Total(Good.StoneAxe)));
        Assert.True(town.Total(Good.Wood) >= 30);
        var (newYard, newArmory) = (town.Building(BuildingType.Yard, 20, 50), town.Building(BuildingType.Armory, 40, 50));
        town.Carrier(newYard, 22, 46);
        town.Carrier(newArmory, 42, 46);
        town.Until(() => (town.Stored(newYard, Good.Block), town.Stored(newArmory, Good.Spear), town.Stored(newArmory, Good.StoneAxe)) == (12, 9, 3), 6_000);
        Assert.Equal(12, town.Stored(newYard, Good.Block));
        Assert.Equal((9, 3), (town.Stored(newArmory, Good.Spear), town.Stored(newArmory, Good.StoneAxe)));
    }

    [Fact]
    public void A_computer_city_wants_a_yard_when_it_grows_and_an_armory_only_with_soldiers()
    {
        var (town, _, _, _) = Neighbors.Two([(Good.Wood, 60), (Good.Stone, 20), (Good.Straw, 20)], []);
        KnowledgeRules.Teach(town.World, [Piece.Carpentry]);
        BuildingType? Next(Wish wish) => CityPlannerTests.Decide(town, CityPlannerTests.Plans(wish)).OfType<PlaceBuilding>().SingleOrDefault()?.Type;
        Assert.Equal(BuildingType.Yard, Next(new(Role.Store, 50) { Keeps = GoodGroup.Building }));
        Assert.Equal(BuildingType.Granary, Next(new(Role.Store, 50) { Keeps = GoodGroup.Food }));
        Assert.Null(Next(new(Role.Store, 50)));
        Wish armory = new(Role.Store, 50) { Keeps = GoodGroup.Arms, After = Role.Training };
        Assert.Null(Next(armory));
        town.Building(BuildingType.TrainingClearing, 40, 20);
        Assert.Equal(BuildingType.Armory, Next(armory));
    }
}

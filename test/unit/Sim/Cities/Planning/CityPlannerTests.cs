using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Civilizations;
using Terra.Sim.Tests.Living;
using Terra.Sim.Trails;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Cities.Planning;

// Our city has a store with two people, and a well. See Neighbors.Two.
public sealed class CityPlannerTests
{
    private static readonly Wish Temple = new(Role.Temple, 90);
    private static readonly Wish LateTemple = new(Role.Temple, 90) { From = 50 };
    private static readonly Wish Beds = new(Want.Beds, 10);
    private static readonly Wish Shelves = new(Role.Store, 10) { PeopleForOne = 1 };

    private static SmallTown Town(params (Good, int)[] goods) => Neighbors.Two(goods, []).Town;

    private static Plans Plans(params Wish[] wishes) => With(wishes);

    private static Plans With(Wish[] wishes, int daysAhead = 0, int forgets = 0, int sites = 1, int moreFood = 0, int houses = 0, int roads = 0) => new()
    {
        Wishes = wishes,
        WoodReserve = 0,
        DaysAhead = daysAhead,
        Forgets = forgets,
        Sites = sites,
        MoreFoodBelow = moreFood,
        BetterHomesFrom = houses,
        RoadFrom = roads,
    };

    /// <summary>One look at the city, and the orders that come from it.</summary>
    private static Order[] Decide(SmallTown town, Plans plans, int city = Ownership.FirstCity)
    {
        var ways = new Ways();
        var before = town.World.All<PendingOrder>().Count;
        new CityPlanner(town.World, city, new Mayor("test") { DigsCanals = true }, plans, ways, new Woods(ways), new Territory()).Decide();
        return [.. town.World.All<PendingOrder>().Skip(before).Select(item => item.Component.Order)];
    }

    private static Building Placed(SmallTown town, Plans plans)
    {
        var order = Assert.IsType<PlaceBuilding>(Assert.Single(Decide(town, plans)));
        return Culture.Plan(town.World, order.Type, order.Column, order.Row, order.Turn);
    }

    private static int Fear(SmallTown town, Fear fear, int daysAhead)
    {
        var woods = new Woods(new Ways());
        return new Prospect(town.World, Ownership.FirstCity, new Mayor("test"), With([], daysAhead: daysAhead), woods).Of(fear);
    }

    [Theory]
    [InlineData(Good.Bread, 26, Sim.Cities.Planning.Fear.Hunger)]
    [InlineData(Good.Wood, 45, Sim.Cities.Planning.Fear.Cold)]
    public void Only_a_city_that_looks_ahead_fears_the_next_winter_in_spring(Good good, int amount, Fear fear)
    {
        var town = Town((good, amount));
        town.Building(BuildingType.Hut, 30, 50);
        town.Building(BuildingType.Hut, 30, 58);
        Assert.Equal(0, Fear(town, fear, 0));
        Assert.InRange(Fear(town, fear, 3), 1, 100);
    }

    [Fact]
    public void A_city_saves_its_stone_for_the_wish_on_top()
    {
        var town = Town((Good.Wood, 60), (Good.Stone, 20));
        // Without a quarry, nobody would ever bring the rest. So the gods get a shrine.
        Assert.Equal(BuildingType.Shrine, Placed(town, Plans(Shelves, Temple)).Type);
        town.Building(BuildingType.Quarry, 60, 20);
        Assert.Empty(Decide(town, Plans(Shelves, Temple)));
        Assert.Equal(BuildingType.Temple, town.World.All<CityPlan>()[0].Component.Goal);
        // The hut needs only wood, and there is enough for both.
        Assert.Equal(BuildingType.Hut, Placed(town, Plans(Beds, Temple)).Type);
        Assert.Equal(BuildingType.Temple, Placed(Town((Good.Wood, 60), (Good.Stone, 40)), Plans(Shelves, Temple)).Type);
    }

    [Fact]
    public void A_little_more_need_does_not_change_the_plan_but_a_large_one_does()
    {
        var town = Town((Good.Wood, 60), (Good.Stone, 2));
        town.Building(BuildingType.Quarry, 60, 20);
        Decide(town, Plans(Temple));
        Decide(town, Plans(Temple, new(Role.Store, 95) { PeopleForOne = 1 }));
        Assert.Equal(BuildingType.Temple, town.World.All<CityPlan>()[0].Component.Goal);
        Decide(town, Plans(Temple, new(Role.Store, 150) { PeopleForOne = 1 }));
        Assert.Equal(BuildingType.Store, town.World.All<CityPlan>()[0].Component.Goal);
    }

    [Fact]
    public void A_forgetful_city_does_nothing_and_a_busy_one_waits()
    {
        var town = Town((Good.Wood, 60), (Good.Stone, 40));
        Assert.Empty(Decide(town, With([Beds], forgets: 100)));
        town.Site(BuildingType.Hut, 40, 50);
        Assert.Empty(Decide(town, Plans(Temple)));
        Assert.Single(Decide(town, With([Temple], sites: 2)));
        // Only the first camp does not wait. When no forest is near, nothing else takes its turn.
        Assert.Empty(Decide(town, Plans(new Wish(Want.Wood, 10), Temple)));
        var forest = Town((Good.Wood, 60), (Good.Stone, 40));
        forest.Site(BuildingType.Hut, 40, 50);
        forest.Tree(40, 70);
        Assert.Equal(BuildingType.WoodCamp, Placed(forest, Plans(new Wish(Want.Wood, 10), Temple)).Type);
    }

    // A trade can take the stone that a site still needs. One city waited eight years for it and built no home.
    [Fact]
    public void A_site_that_waits_for_goods_that_nobody_has_stops_the_other_work_only_for_a_day()
    {
        var town = Town((Good.Wood, 60));
        var site = town.Site(BuildingType.Temple, 40, 50);
        Assert.Empty(Decide(town, Plans(Beds)));
        town.World.Set(site, new Site(-Calendar.TicksPerDay));
        Assert.Equal(BuildingType.Hut, Placed(town, Plans(Beds)).Type);
        // With its stone in the store, it is work like any other.
        var rich = Town((Good.Wood, 60), (Good.Stone, 60));
        rich.World.Set(rich.Site(BuildingType.Temple, 40, 50), new Site(-Calendar.TicksPerDay));
        Assert.Empty(Decide(rich, Plans(Beds)));
    }

    [Fact]
    public void A_home_stands_near_the_well_and_in_a_row_with_the_next_one()
    {
        var town = Town((Good.Wood, 60));
        town.Building(BuildingType.Well, 40, 30);
        var first = Placed(town, Plans(Beds));
        Assert.InRange(Math.Max(Math.Abs(first.Column - 40), Math.Abs(first.Row - 30)), 0, 22);
        town.Building(BuildingType.Hut, first.Column, first.Row, first.Turn);
        var second = Placed(town, Plans(new Wish(Want.Beds, 10) { PeopleForOne = 1 }));
        Assert.Equal(first.Turn, second.Turn);
        Assert.True(first.Turn % 2 == 0 ? first.Row == second.Row : first.Column == second.Column);
    }

    [Fact]
    public void A_path_that_many_feet_wore_becomes_a_road()
    {
        var town = Town((Good.Wood, 60), (Good.Stone, 60));
        town.Building(BuildingType.Hut, 40, 53, 1);
        var store = town.World.All<Building>()[0].Component;
        var row = store.Entrance.R;
        var patches = Enumerable.Range(0, 4).Select(i => new WornPatch(
            WornPatch.NumberOf(new(i * WornPatch.Side, row)),
            [.. Enumerable.Range(0, WornPatch.Side * WornPatch.Side).Select(place => place / WornPatch.Side == row % WornPatch.Side ? 800 : 0)])).ToArray();
        Assert.Empty(Decide(town, With([], roads: 300)));
        town.World.Set(town.World.Create(), new WornGround(patches));
        Assert.Empty(Decide(town, Plans()));
        var road = Assert.IsType<PlaceRoad>(Assert.Single(Decide(town, With([], roads: 300))));
        Assert.InRange(road.Cells.Count, 10, 40);
        Assert.InRange(road.Cells.Count(cell => cell.R == row), road.Cells.Count * 3 / 4, road.Cells.Count);
    }

    [Fact]
    public void A_people_without_a_mill_builds_its_own_kitchen()
    {
        var town = Town((Good.Wood, 60), (Good.Stone, 60));
        MaizePeople.Settle(town);
        Assert.Equal(BuildingType.Market, Placed(town, Plans(new Wish(Want.Meals, 50), new Wish(Want.Craft, 60))).Type);
    }

    [Fact]
    public void A_city_with_little_food_puts_more_hands_to_the_food_until_there_is_enough()
    {
        var plans = With([], moreFood: 500);
        var hungry = Decide(Town((Good.Bread, 1)), plans).Cast<ChooseEffort>().ToArray();
        Assert.All(hungry, order => Assert.Equal(Effort.More, order.Effort));
        Assert.Contains(hungry, order => BuildingKinds.RoleOf(order.Type) == Role.Farm);
        Assert.Empty(Decide(Town((Good.Bread, 80)), plans));
    }

    [Fact]
    public void A_hut_becomes_a_house_only_when_enough_stone_stays_for_the_later_wishes()
    {
        // The first holy place is a shrine. It needs 4 stones, and the house 12.
        Assert.Empty(Improve(14, LateTemple));
        Assert.IsType<Replace>(Assert.Single(Improve(16, LateTemple)));
        Assert.IsType<Replace>(Assert.Single(Improve(14)));

        static Order[] Improve(int stone, params Wish[] wishes)
        {
            var town = Town((Good.Wood, 60), (Good.Stone, stone));
            town.Building(BuildingType.Hut, 40, 40);
            town.Building(BuildingType.Hut, 40, 48);
            return Decide(town, With(wishes, houses: 1));
        }
    }

    [Fact]
    public void A_city_that_wants_beds_learns_the_better_home_too()
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60)]);
        Learned(town);
        var study = Decide(town, Plans(Beds), city).OfType<Study>().Single();
        Assert.Equal(KnowledgeRules.Lacks(town.World, new(BuildingType.BrickHouse), city)!.Piece, study.Piece);
    }

    [Fact]
    public void A_proud_city_wants_its_temple_earlier_than_a_greedy_one()
    {
        var wishes = Plans(new Wish(Role.Temple, 45) { From = 10, Taste = Trait.Proud }, new Wish(Role.Market, 50));
        Assert.Equal((BuildingType.Market, BuildingType.Temple), (First(greed: 100), First(greed: 0)));

        BuildingType First(int greed)
        {
            var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.Stone, 60)]);
            town.World.Set(new Entity(city), new Character(50, greed, 50));
            for (var i = 0; i < 3; i++)
            {
                town.Settler(84 + i, 60).For(town, city);
            }
            return Assert.IsType<PlaceBuilding>(Assert.Single(Decide(town, wishes, city))).Type;
        }
    }

    [Theory]
    [InlineData(RivalSkill.Easy, "easy")]
    [InlineData(RivalSkill.VeryHard, "very-hard")]
    public void The_choice_of_the_game_says_how_well_each_neighbor_plans(RivalSkill skill, string name)
    {
        var world = NewGame.Create(GameChoices.Land(1) with { Neighbors = [new(Civilization.Rome, skill, Trait.Proud), new(Civilization.Egypt, skill, Trait.Proud)] }, GameRules.Systems());
        var cities = Ownership.Cities(world);
        Assert.Equal(3, cities.Count);
        Assert.All(cities.Skip(1), city => Assert.EndsWith(name, Mayors.Of(world, city)!.Name, StringComparison.Ordinal));
        Assert.All(cities.Skip(1), city => Assert.InRange(Character.Of(world, city).Greed, 0, 20));
        Assert.Null(Mayors.Of(world, Ownership.FirstCity));
        var city = cities[1];
        // A city from before the skills is a normal one.
        world.Remove<Leadership>(new(city));
        Assert.EndsWith("normal", Mayors.Of(world, city)!.Name, StringComparison.Ordinal);
    }

    // The land gives a field too little rain, and water never climbs a hill.
    [Theory]
    [InlineData(5_000, true)]
    [InlineData(15_000, false)]
    public void A_city_digs_to_a_dry_field_or_waits_a_day_when_there_is_no_way(int hill, bool digs)
    {
        var town = new SmallTown(80, (c, _) => c < 4 ? Ground.River : Ground.Grass, (c, _) => c is > 20 and < 24 ? hill : 5_000, climate: new(20, 10, 20, 20, 0, 1));
        var city = town.City(60, 40);
        town.Building(BuildingType.Store, 62, 60, 0).For(town, city);
        town.Settler(60, 45).For(town, city);
        town.Farm(50, 30, 40).For(town, city);
        Assert.Equal(digs, Decide(town, Plans(), city).SingleOrDefault() is PlaceCanal);
        Assert.Equal(digs ? TypeList.None : new([BuildingType.Canal]), town.World.TryGet<CityPlan>(new(city), out var plan) ? plan.NoPlace : TypeList.None);
    }

    // Without a wish, no computer city ever builds it. See "Add a wish of a computer city" in docs/architecture.md.
    [Fact]
    public void Each_building_of_each_people_has_a_wish()
    {
        // Paving, canals and guards are no wish: the planner has rules for the first two, and the relation asks for the third. No city
        // of the computer needs a bridge yet. Its free hands gather what a site waits for, so it needs no camp for it.
        BuildingType[] others = [BuildingType.GatherersCamp, BuildingType.Road, BuildingType.Canal, BuildingType.Footbridge, BuildingType.StoneBridge, BuildingType.TrainingClearing, BuildingType.TrainingGround];
        foreach (var people in Enum.GetValues<Civilization>().Select(PeopleKinds.Of))
        {
            foreach (var wishes in Mayors.Skills.Select(mayor => mayor.Plans!.Wishes))
            {
                Assert.Empty(people.Buildings.Except(wishes.SelectMany(wish => WishTypes.Of(people, wish)).SelectMany(people.Alike)).Except(others));
            }
        }
    }

    // The hut is open for everybody, and the brick house is not.
    [Fact]
    public void A_city_builds_huts_until_it_knows_bricks()
    {
        var town = Learned(Town((Good.Wood, 90), (Good.Stone, 90)));
        Assert.Equal(BuildingType.Hut, Build(Decide(town, With([Beds], houses: 1))));
        KnowledgeRules.Teach(town.World, [Piece.Bricks]);
        Assert.Equal(BuildingType.BrickHouse, Build(Decide(town, With([Beds], houses: 1))));

        static BuildingType Build(Order[] orders) => Assert.Single(orders.OfType<PlaceBuilding>()).Type;
    }

    [Theory]
    [InlineData(Trait.Proud, Piece.Arch)]
    [InlineData(Trait.Open, Piece.Weights)]
    public void The_character_says_what_a_city_wants_to_learn_first(Trait trait, Piece piece)
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60)]);
        Learned(town).World.Set(new Entity(city), Character.Usual.With(trait));
        var wishes = Plans(new Wish(Role.Temple, 50) { From = 40, Taste = Trait.Proud }, new Wish(Role.Market, 50) { From = 40, Taste = Trait.Open });
        Assert.Equal(piece, Assert.IsType<Study>(Assert.Single(Decide(town, wishes, city))).Piece);
        // It follows one wish to its end.
        town.Run(2);
        Assert.Equal(piece, KnowledgeRules.Of(town.World, city)!.Study);
        Assert.Empty(Decide(town, wishes, city));
    }

    [Fact]
    public void A_city_with_no_closed_wish_learns_what_its_character_likes()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        Learned(town).World.Set(new Entity(city), Character.Usual.With(Trait.Careful));
        Assert.Equal(Realm.Earth, PieceKinds.Of(Assert.IsType<Study>(Assert.Single(Decide(town, Plans(), city))).Piece).Realm);
    }

    // The clothes need the wool, and one wish for the good asks for both workplaces.
    [Fact]
    public void A_wish_for_a_good_builds_each_step_of_its_chain()
    {
        var town = Town((Good.Wood, 60), (Good.Stone, 40));
        var wish = Plans(new Wish(Good.Clothes, 20));
        var first = Placed(town, wish);
        Assert.Equal(BuildingType.Sheepfold, first.Type);
        town.Building(first.Type, first.Column, first.Row, first.Turn);
        Assert.Equal(BuildingType.Weaver, Placed(town, wish).Type);
    }

    // A new good, such as a tile, needs no wish when a building costs it.
    [Fact]
    public void The_workplaces_of_a_good_come_before_the_building_that_costs_it()
    {
        var builders = (Civilization)212;
        PeopleKinds.Add(builders, new(
            new()
            {
                BuildingType.Hut,
                BuildingType.Sheepfold,
                BuildingType.Weaver,
                { BuildingType.Temple, shared => shared with { Cost = Amounts.Of((Good.Wood, 5), (Good.Clothes, 4)) } },
            },
            ["Cloth Hill"],
            []));
        var town = Town((Good.Wood, 60));
        Culture.Settle(town.World, builders);
        Assert.Equal(BuildingType.Sheepfold, Placed(town, Plans(Temple, Beds)).Type);
        var rich = Town((Good.Wood, 60), (Good.Clothes, 4));
        Culture.Settle(rich.World, builders);
        Assert.Equal(BuildingType.Temple, Placed(rich, Plans(Temple, Beds)).Type);
    }

    [Fact]
    public void A_city_changes_one_home_at_a_time()
    {
        var town = Town((Good.Wood, 200), (Good.Stone, 200));
        for (var i = 0; i < 4; i++)
        {
            town.Building(BuildingType.Hut, 40, 40 + (8 * i));
        }
        Assert.IsType<Replace>(Assert.Single(Decide(town, With([], houses: 1, sites: 3))));
        town.Run(1);
        Assert.Empty(Decide(town, With([], houses: 1, sites: 3)).OfType<Replace>());
    }

    // Wood has no recipe, so its maker is a camp with a tree that its people reach. An empty camp brings nothing.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_city_saves_wood_only_while_a_camp_has_trees(bool hasTree)
    {
        var town = Town((Good.Wood, 11), (Good.Stone, 4));
        town.Building(BuildingType.WoodCamp, 40, 60);
        if (hasTree)
        {
            town.Tree(40, 70);
        }
        var orders = Decide(town, Plans(new Wish(Role.Store, 50) { PeopleForOne = 1 }, Beds)).OfType<PlaceBuilding>().Select(order => order.Type);
        Assert.Equal(hasTree ? [] : [BuildingType.Shelter], orders);
        Assert.Equal(hasTree, town.World.TryGet<CityPlan>(town.World.All<Land>()[0].Entity, out var plan) && plan.IsSaving && plan.Goal == BuildingType.Store);
    }

    // Each skill and each character does the same here: only the quarrel says it.
    [Fact]
    public void Only_a_city_with_an_open_quarrel_builds_a_training_ground()
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.Stone, 20)]);
        Assert.Empty(Decide(town, Plans(), city));
        town.World.Set(town.World.Create(), new Relation(city, Ownership.FirstCity, RelationReasons.None, Stance.Closed, 0, LastMessage: 0));
        town.World.Set(town.World.Create(), new Grievance(city, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(60, 55), 40, Talks.Failed, -24_000, 3));
        Assert.Equal(BuildingType.TrainingGround, Assert.IsType<PlaceBuilding>(Assert.Single(Decide(town, Plans(), city))).Type);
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
        Assert.Equal(wanted is { } type ? [type] : [], Decide(town, Plans(), city).OfType<PlaceBuilding>().Select(order => order.Type));
    }

    private static SmallTown Learned(SmallTown town)
    {
        KnowledgeSystem.Begin(town.World);
        return town;
    }
}

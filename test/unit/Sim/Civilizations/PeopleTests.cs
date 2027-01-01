using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Work;
using Terra.Sim.Wilds;
using Xunit;

namespace Terra.Sim.Tests.Civilizations;

public sealed class PeopleTests
{
    public static TheoryData<Civilization> All => [.. Enum.GetValues<Civilization>(), MaizePeople.Civilization];

    [Theory]
    [MemberData(nameof(All))]
    public void Each_people_can_build_its_first_village_and_make_its_food(Civilization civilization)
    {
        // The runner keeps only the number of a people, so this test asks for the people of the tests itself.
        _ = MaizePeople.Kind;
        var people = PeopleKinds.Of(civilization);

        // The first village and the mayor use these. A people without one of them needs a new rule.
        Assert.All(
            (Role[])[Role.Home, Role.Store, Role.Wood, Role.Stone, Role.Farm, Role.Water, Role.Road],
            role => Assert.True(people.All(role).Count > 0, $"{role}"));
        Assert.Equal(Role.Farm, people.FoodChain[0]);
        Assert.NotEmpty(people.Towns);

        // Somebody makes each good that a building or its work needs. A wood camp cuts trees, the land gives straw to free hands, and a city starts with its tools.
        foreach (var type in people.Buildings)
        {
            var kind = people.Of(type);

            // The work on a site goes on with the share of the goods that came, so nothing is free. A canal needs only hands.
            Assert.True(kind.Cost.Total > 0 || type == BuildingType.Canal, $"{type} is free.");
            Assert.All(
                GoodKinds.All.Where(good => good != Good.Wood && (kind.Cost[good] > 0 || kind.Recipe?.In[good] > 0)),
                good => Assert.True(people.Maker(good) is not null || WildKinds.Goods.Contains(good), $"Nobody makes {good} for {type}."));
        }
    }

    [Fact]
    public void The_way_from_the_field_to_the_bread_comes_from_the_recipes()
    {
        Assert.Equal([Role.Farm, Role.Mill, Role.Kitchen], PeopleKinds.Of(Civilization.Rome).FoodChain);
        Assert.Equal([Role.Farm, Role.Market], MaizePeople.Kind.FoodChain);

        // People who bake nothing eat the grain, and nobody praises their bread.
        var town = new SmallTown(8);
        Culture.Settle(town.World, MaizePeople.GrainEaters);
        Assert.Equal([Role.Farm], Culture.PeopleOf(town.World).FoodChain);
        Assert.DoesNotContain(AchievementKinds.Of(town.World, Branch.Crafts), kind => kind.Achievement == Achievement.OwnBread);
    }

    // The top bar and the first stores show only these.
    [Fact]
    public void A_people_uses_only_what_it_can_make_or_spend()
    {
        Assert.All(GoodKinds.All.Where(good => !GoodKinds.IsArm(good)), good => Assert.True(PeopleKinds.Of(Civilization.Rome).Uses(good), $"{good}"));
        Assert.Equal([Good.Flour, Good.Wool, Good.Clothes, Good.Straw, Good.Clay, Good.Pot, Good.Block, Good.Bricks, Good.Ore, Good.Charcoal, Good.Metal], GoodKinds.All.Where(good => !GoodKinds.IsArm(good) && !MaizePeople.Kind.Uses(good)));
    }

    [Fact]
    public void A_people_never_builds_what_is_not_in_its_list()
    {
        var town = new SmallTown();
        MaizePeople.Settle(town);
        var store = town.Building(BuildingType.Store, 40, 40);
        foreach (var type in MaizePeople.Lacks)
        {
            town.Order(new PlaceBuilding(type, 10, 10, 0));
            town.Order(new Replace(store.Id, type));
        }
        town.Run(1);
        Assert.Equal(2 * MaizePeople.Lacks.Length, town.World.All<RefusedOrder>().Count);
        Assert.All(town.World.All<RefusedOrder>(), item => Assert.Equal(Refusal.NotOfThisPeople, item.Component.Reason));
        town.Order(new PlaceBuilding(BuildingType.Hut, 10, 10, 0));
        town.Run(1);
        Assert.Equal(Amounts.Of((Good.Wood, 6)), town.World.Get<Building>(Assert.Single(town.World.All<Site>()).Entity).Kind.Cost);
    }

    [Fact]
    public void The_people_of_the_city_that_builds_decide_and_not_those_of_the_player()
    {
        var town = new SmallTown();
        var city = town.City(40, 40);
        Culture.Settle(town.World, MaizePeople.Civilization, city);
        var mill = new Building(BuildingType.Mill, 10, 10, 0);
        Assert.Equal(Refusal.None, Placement.Check(town.World, mill, Ownership.FirstCity));
        Assert.Equal(Refusal.NotOfThisPeople, Placement.Check(town.World, mill, city));
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.Mill, 10, 10, 0), 0, city);
        town.Run(1);
        Assert.Empty(town.World.All<Building>());
    }

    // A site that waits for bread would stop all other work of the neighbor.
    [Theory]
    [InlineData(29, 0)]
    [InlineData(60, 1)]
    public void The_mayor_pays_each_good_of_a_price(int bread, int farms)
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.Stone, 40), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, bread)]);
        Culture.Settle(town.World, MaizePeople.GrainEaters, city);
        town.World.Set(new Entity(city), new Leadership(RivalSkill.VeryHard));
        town.Tree(70, 80);
        var most = 0;
        for (var i = 0; i < 4_000; i++)
        {
            town.World.Tick();
            most = Math.Max(most, Ownership.All<Building>(town.World, city).Count(item => item.Component.Type == BuildingType.Farm));
        }
        Assert.Equal(farms, Math.Min(1, most));
    }

    [Fact]
    public void The_knowledge_shows_the_loaves_of_the_place_where_the_people_cook() =>
        Assert.Equal((5, 6), (Gains.Shown(Gain.Bread, 100, MaizePeople.Civilization), Gains.Shown(Gain.Bread, 120, MaizePeople.Civilization)));

    [Fact]
    public void A_neighbor_has_the_name_of_a_town_of_its_people()
    {
        foreach (var civilization in All.Select(row => row.Data))
        {
            var world = NewGame.Create(GameChoices.Land(12) with { Neighbors = [civilization] }, []);
            Assert.Contains(world.All<City>().Single().Component.Name, PeopleKinds.Of(civilization).Towns);
        }
        Assert.Empty(PeopleKinds.Of(Civilization.Rome).Towns.Intersect(PeopleKinds.Of(Civilization.Egypt).Towns));
    }

    // The player builds what the first goals ask for. The mayor of the neighbor does all alone.
    [Fact, Trait("Time", "Long")]
    public void A_people_with_another_way_to_make_food_lives_for_three_years_in_both_cities()
    {
        var world = NewGame.Create(GameChoices.Land(12) with { People = MaizePeople.Civilization, Neighbors = [MaizePeople.Civilization] }, GameRules.Systems());
        var city = world.All<City>().Single().Entity.Id;
        Assert.All((int[])[Ownership.FirstCity, city], each => Assert.All(
            Ownership.All<Stock>(world, each), item => Assert.Equal(0, item.Component.Held[Good.Flour])));
        // Their kitchen is the market, and the market waits for the weights. A real people always knows its kitchen.
        KnowledgeSystem.Begin(world);
        KnowledgeRules.Teach(world, [Piece.Weights], city);
        var start = Cell.Of(Placement.TheLand(world).Start);
        void Put(BuildingType type, int east, int south) => Village.Put(world, type, new(start.C + east, start.R + south), 0);
        Put(BuildingType.Well, 4, 2);
        Put(BuildingType.Market, 3, -18);
        Put(BuildingType.WoodCamp, -20, 14);
        Put(BuildingType.Hut, -14, 6);
        Put(BuildingType.Hut, 9, 9);
        for (var i = 0; i < 3 * Calendar.TicksPerYear; i++)
        {
            world.Tick();
        }
        foreach (var each in (int[])[Ownership.FirstCity, city])
        {
            var log = CityLog.Of(world, each);
            Assert.True(Ownership.All<Needs>(world, each).Count >= 14, $"{Ownership.All<Needs>(world, each).Count} people in {each}, {log}");
            Assert.Equal((0, 0, 0), (log.DiedOfHunger, log.DiedOfThirst, log.DiedOfCold));
            var buildings = Ownership.All<Building>(world, each);
            Assert.DoesNotContain(buildings, item => MaizePeople.Lacks.Contains(item.Component.Type));
            Assert.Contains(buildings, item => item.Component.Type == BuildingType.Market && Storage.IsReady(world, item.Entity));
        }
    }

    [Fact]
    public void A_branch_is_complete_without_the_achievements_that_a_people_cannot_get()
    {
        var town = new SmallTown();
        MaizePeople.Settle(town);
        town.Person(30, 30);
        var crafts = AchievementKinds.Of(town.World, Branch.Crafts).Select(kind => kind.Achievement).ToArray();
        Assert.Equal([Achievement.FirstCamp, Achievement.OwnBread, Achievement.AllCrafts, Achievement.PavedRoads, Achievement.Master], crafts);
        Assert.DoesNotContain(AchievementKinds.Of(town.World, Branch.Welfare), kind => kind.Achievement == Achievement.GoodLife);
        foreach (var achievement in crafts.Except([Achievement.OwnBread, Achievement.AllCrafts]))
        {
            town.World.Set(town.World.Create(), new Earned(achievement, 1));
        }
        foreach (var (type, i) in new[] { BuildingType.Farm, BuildingType.Market, BuildingType.WoodCamp, BuildingType.Quarry, BuildingType.Well }.Select((type, i) => (type, i)))
        {
            Assert.Empty(town.World.All<Won>());
            town.World.Set(town.Person(30 + i, 34), new Job(town.Building(type, 8 * i, 10).Id, true));
            if (type == BuildingType.Market)
            {
                Assert.True(AchievementKinds.Of(Achievement.OwnBread).Look(town.World).IsDone);
            }
        }
        Assert.Equal(new Progress(5, 5), AchievementKinds.Of(Achievement.AllCrafts).Look(town.World));
        town.Until(() => town.World.All<Won>().Count > 0, AchievementSystem.Interval);
        Assert.Equal(Branch.Crafts, Assert.Single(town.World.All<Won>()).Component.Branch);
    }
}

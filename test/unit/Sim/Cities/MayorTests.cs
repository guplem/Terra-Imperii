using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Sim.Tests.Cities;

// Our city is on a small land, and a mayor can lead it too.
public sealed class MayorTests
{
    private static readonly (Good, int)[] Rich = [(Good.Wood, 60), (Good.Stone, 40), (Good.Tool, 9), (Good.Bread, 60)];

    private static World Play(Func<int, Mayor?>? leaders, int ticks, (Good, int)[]? ours = null, Action<World>? prepare = null)
    {
        var (town, _, _, _) = Neighbors.Two(ours ?? Rich, Rich);
        // Enough for the whole test: a camp without a tree goes away again.
        for (var i = 0; i < 12; i++)
        {
            town.Tree(16 + (2 * (i % 4)), 78 + (2 * (i / 4)));
            town.Tree(66 + (2 * (i % 4)), 78 + (2 * (i / 4)));
        }
        prepare?.Invoke(town.World);
        var world = town.World.Copy(GameRules.Systems(leaders));
        for (var i = 0; i < ticks; i++)
        {
            world.Tick();
        }
        return world;
    }

    private static int Camps(World world, int city) =>
        Ownership.All<Building>(world, city).Count(item => item.Component.Type == BuildingType.WoodCamp);

    [Fact]
    public void A_mayor_leads_the_first_city_only_when_somebody_asks_for_it()
    {
        var usual = Play(null, Mayors.Now.Interval);
        Assert.Equal((0, 1), (Camps(usual, Ownership.FirstCity), Camps(usual, Ownership.Cities(usual)[1])));
        var led = Play(city => city == Ownership.FirstCity ? Mayors.Now : null, Mayors.Now.Interval);
        Assert.Equal((1, 0), (Camps(led, Ownership.FirstCity), Camps(led, Ownership.Cities(led)[1])));
    }

    [Fact]
    public void Another_row_of_numbers_leads_in_another_way()
    {
        var careful = Play(_ => new Mayor("careful") { WoodReserve = 1_000 }, 4_000);
        Assert.Equal(1, Camps(careful, Ownership.FirstCity));
        // It keeps all its wood for camps, so nothing else begins.
        Assert.Equal(3, Ownership.All<Building>(careful, Ownership.FirstCity).Count);
    }

    [Fact]
    public void A_mayor_digs_to_a_dry_field_around_the_land_of_another_city()
    {
        var town = new SmallTown(80, (c, _) => c < 4 ? Ground.River : Ground.Grass, climate: new(20, 10, 20, 20, 0, 1));
        var city = town.City(60, 40);
        town.Building(BuildingType.Store, 62, 60, 0, Rich).For(town, city);
        town.Building(BuildingType.Well, 66, 50).For(town, city);
        town.Settler(60, 45).For(town, city);
        town.Farm(50, 30, 40).For(town, city);
        town.Building(BuildingType.Store, 24, 30);
        var world = town.World.Copy(GameRules.Systems());
        for (var i = 0; i < 2_000; i++)
        {
            world.Tick();
        }
        var canal = world.All<Building>().Where(item => item.Component.Type == BuildingType.Canal).Select(item => item.Component.Entrance).ToArray();
        Assert.True(canal.Length > 40);
        var territory = new Territory();
        Assert.All(canal, cell => Assert.NotEqual(Ownership.FirstCity, territory.At(world, cell)));
    }

    // Our goods lie in the middle of the way to the river, and nobody of that city sees them.
    [Fact]
    public void A_mayor_plans_a_canal_without_the_hidden_goods_and_goes_around_them_after_the_refusal()
    {
        var town = new SmallTown(80, (c, _) => c < 4 ? Ground.River : Ground.Grass, climate: new(20, 10, 20, 20, 0, 1));
        var city = town.City(60, 40);
        town.Building(BuildingType.Store, 62, 60, 0, Rich).For(town, city);
        town.Building(BuildingType.Well, 66, 50).For(town, city);
        town.Settler(60, 45).For(town, city);
        town.Farm(50, 30, 40).For(town, city);
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        CellList Plan() => CanalRoute.ToDryFields(town.World, city, asKnown: true).First();
        var way = Plan();
        var pile = town.World.Create();
        town.World.Set(pile, way[4].Center);
        town.World.Set(pile, new Pile(Good.Wood, 3, 0));
        Assert.Equal(way, Plan());
        Assert.Equal((Refusal.None, Refusal.GoodsInTheWay), (Canals.Check(town.World, way, city, asKnown: true), Canals.Check(town.World, way, city)));

        var world = town.World.Copy(GameRules.Systems());
        for (var i = 0; i < 2_000; i++)
        {
            world.Tick();
        }
        Assert.Contains(world.All<Building>(), item => item.Component.Type == BuildingType.Canal);
    }

    // Land 236215: the village stood on thin soil. Its one field fed half of the people, and the city stayed at 7.
    [Theory]
    [InlineData("mayor-2", 20, 1)]
    [InlineData("mayor-3", 20, 2)]
    [InlineData("mayor-4", 20, 2)]
    [InlineData("mayor-3", 60, 1)]
    [InlineData("mayor-5-very-hard", 20, 2)]
    [InlineData("mayor-5-very-hard", 60, 1)]
    public void A_mayor_begins_another_farm_when_the_soil_of_the_first_one_feeds_too_few(string name, int fertility, int farms)
    {
        var town = new SmallTown(80);
        var city = Village(town, 10);
        foreach (var (plot, of) in town.World.All<Plot>())
        {
            town.World.Set(plot, of with { Fertility = fertility });
        }
        Assert.Equal(farms, Farms(After(town, 1_200, name), city));
    }

    // The rich field has soil for 30 people, but its farmers have time only for 18. With the thin one, that is 24.
    [Fact]
    public void A_rich_field_does_not_count_for_more_people_than_its_farmers_can_feed()
    {
        var town = new SmallTown(80);
        var city = Village(town, 25);
        TwoFields(town, city, 100, 20);
        Assert.Equal(3, Farms(After(town, 1_200, "mayor-3"), city));
    }

    // The two fields feed 24 people. That is plenty for the ten of the city, but not for the ones who buy its food.
    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 3)]
    public void A_mayor_who_sells_food_needs_soil_for_the_buyers_too(bool sells, int farms)
    {
        var town = new SmallTown(80);
        var city = Village(town, 10);
        TwoFields(town, city, 60, 20);
        if (sells)
        {
            town.World.Set(town.World.Create(), new Agreement(city, Ownership.FirstCity, new(Good.Grain, 3), new(Good.Stone, 2), 1, true, 0, 0, 0));
        }
        Assert.Equal(farms, Farms(After(town, 1_200, "mayor-3"), city));
    }

    private static void TwoFields(SmallTown town, int city, int first, int second)
    {
        var other = town.Farm(30, 50, 40).For(town, city);
        foreach (var (plot, of) in town.World.All<Plot>())
        {
            town.World.Set(plot, of with { Fertility = of.Farm == other.Id ? second : first });
        }
    }

    [Fact]
    public void A_mayor_brings_water_to_a_dry_field_before_another_farm()
    {
        var town = new SmallTown(80, (c, _) => c < 4 ? Ground.River : Ground.Grass, climate: new(20, 10, 20, 20, 0, 1));
        var city = Village(town, 5);
        var world = After(town, 900, "mayor-3");
        Assert.Equal((1, true), (Farms(world, city), Ownership.All<Building>(world, city).Any(item => item.Component.Type == BuildingType.Canal)));
    }

    // Without canals, each dry field feeds nearly nobody. The city must not cover the land with them.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_mayor_stops_at_two_times_the_usual_farms(bool plans)
    {
        var town = new SmallTown(80, (c, _) => c < 4 ? Ground.River : Ground.Grass, climate: new(20, 10, 20, 20, 0, 1));
        var city = Village(town, 15);
        Assert.Equal(2, Farms(After(town, 4_000, new Mayor("no canals") { SoilPerPerson = 130, Plans = plans ? Mayors.Skills[^1].Plans : null }), city));
    }

    private static int Village(SmallTown town, int people)
    {
        var city = town.City(60, 40);
        town.Building(BuildingType.Store, 62, 60, 0, Rich).For(town, city);
        town.Building(BuildingType.Well, 66, 50).For(town, city);
        for (var i = 0; i < people; i++)
        {
            town.Settler(60 + (i % 5), 44 + (i / 5)).For(town, city);
        }
        town.Farm(50, 30, 40).For(town, city);
        return city;
    }

    private static World After(SmallTown town, int ticks, string name) => After(town, ticks, Mayors.All.Single(mayor => mayor.Name == name));

    private static World After(SmallTown town, int ticks, Mayor mayor)
    {
        var world = town.World.Copy(GameRules.Systems(city => city == Ownership.FirstCity ? null : mayor));
        for (var i = 0; i < ticks; i++)
        {
            world.Tick();
        }
        return world;
    }

    private static int Farms(World world, int city) =>
        Ownership.All<Building>(world, city).Count(item => item.Component.Type == BuildingType.Farm);

    [Theory]
    [InlineData("mayor-1", false)]
    [InlineData("mayor-2", true)]
    [InlineData("mayor-3", true)]
    [InlineData("mayor-4", true)]
    [InlineData("mayor-5-easy", true)]
    public void Only_the_first_row_digs_no_canals(string name, bool digs) =>
        Assert.Equal(digs, Mayors.All.Single(mayor => mayor.Name == name).DigsCanals);

    [Fact]
    public void The_names_of_the_versions_are_different() =>
        Assert.Equal(Mayors.All.Count, Mayors.All.Select(mayor => mayor.Name).Distinct().Count());

    [Theory]
    [InlineData(Purpose.Greet, 60, Choice.Welcome)]
    [InlineData(Purpose.OfferTrade, 0, Choice.Accept)]
    [InlineData(Purpose.AskForFood, 60, Choice.GiveGift)]
    [InlineData(Purpose.AskForFood, 15, Choice.Refuse)]
    public void A_mayor_answers_a_messenger_with_the_best_manners_that_the_city_can_pay(Purpose purpose, int bread, Choice answer)
    {
        var journey = new Journey(Ownership.FirstCity, purpose, 0, Stage.Wait, 0, Load.None, new(Good.Bread, 8));
        var messenger = default(Entity);
        var world = Play(_ => null, 0, [(Good.Bread, bread)], before =>
        {
            messenger = Ownership.All<Terra.Sim.Citizens.Citizen>(before, Ownership.Cities(before)[1])[0].Entity;
            before.Set(messenger, journey);
        });
        MayorAnswers.Give(world, Ownership.FirstCity);
        var order = Assert.Single(world.All<PendingOrder>()).Component;
        Assert.Equal((new AnswerMessenger(messenger.Id, answer), Ownership.FirstCity), (order.Order, order.City));
    }

    [Theory]
    [InlineData("", Purpose.Complain, Choice.Apologize)]
    [InlineData("open", Purpose.Complain, Choice.TakeAway)]
    [InlineData("site", Purpose.Complain, Choice.Apologize)]
    [InlineData("going away", Purpose.Complain, Choice.Apologize)]
    [InlineData("", Purpose.Warn, Choice.Refuse)]
    public void A_mayor_does_not_take_away_the_last_open_building_of_its_kind(string other, Purpose purpose, Choice answer)
    {
        var world = Play(_ => null, 0, [], before =>
        {
            var city = Ownership.Cities(before)[1];
            Entity Quarry(int row, bool isReady) => Construction.Found(before, new(BuildingType.Quarry, 30, row, 0), isReady, Ownership.FirstCity);
            var quarry = Quarry(40, true);
            if (other.Length > 0)
            {
                var second = Quarry(52, other != "site");
                if (other == "going away")
                {
                    before.Set(second, new Demolition(0, null));
                }
            }
            var wrong = before.Create();
            before.Set(wrong, new Grievance(city, Ownership.FirstCity, GrievanceCause.Building, Zone.West, quarry.Id, SmallTown.At(30, 40), 30, Talks.None, 0, 0, true));
            before.Set(Ownership.All<Terra.Sim.Citizens.Citizen>(before, city)[0].Entity,
                new Journey(Ownership.FirstCity, purpose, wrong.Id, Stage.Wait, 0, Load.None, new(Good.Wood, 8)));
        });
        MayorAnswers.Give(world, Ownership.FirstCity);
        var order = Assert.IsType<AnswerMessenger>(Assert.Single(world.All<PendingOrder>()).Component.Order);
        Assert.Equal(answer, order.Choice);
    }

    // The first answer of a deal is yes, and a mayor must not say yes to each price.
    [Theory]
    [InlineData(1, Choice.Accept)]
    [InlineData(12, Choice.Refuse)]
    public void A_mayor_counts_a_deal_before_the_answer(int loads, Choice answer)
    {
        var world = Play(_ => null, 0, [(Good.Bread, 60), (Good.Wood, 60)], before =>
        {
            var city = Ownership.Cities(before)[1];
            var deal = before.Create();
            before.Set(deal, new Deal(city, Ownership.FirstCity, new([DealPart.Goods(Good.Bread, 1)]), new([DealPart.Goods(Good.Wood, loads)]), DealState.Offered, 0));
            before.Set(Ownership.All<Terra.Sim.Citizens.Citizen>(before, city)[0].Entity,
                new Journey(Ownership.FirstCity, Purpose.Propose, deal.Id, Stage.Wait, 0, Load.None, Load.None));
        });
        Ownership.All<Building>(world, Ownership.Cities(world)[1]).Select(item => item.Entity).Where(world.Has<Stock>).ToList()
            .ForEach(store => world.Set(store, new Stock(Amounts.Of((Good.Bread, 60)))));
        MayorAnswers.Give(world, Ownership.FirstCity);
        Assert.Equal(answer, Assert.Single(world.All<Journey>()).Component.Answer);
        Assert.Equal(answer == Choice.Refuse, Assert.Single(world.All<DealReply>()).Component.Why != Objection.None);
    }
}

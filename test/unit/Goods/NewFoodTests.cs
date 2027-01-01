using Terra.Play.Civilizations;
using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Goods;

/// <summary>Barley is only a name and a row, which the project file adds. No other rule knows it.</summary>
public sealed class NewFoodTests
{
    private const int Day = Calendar.TicksPerDay;

    [Fact]
    public void Each_people_grows_its_own_crop()
    {
        Assert.Equal((Good.Grain, Good.Barley), (GoodKinds.CropOf(Civilization.Rome), GoodKinds.CropOf(Civilization.Egypt)));
        Assert.Equal((Good.Grain, Good.Barley), (Gathers(Civilization.Rome), Gathers(Civilization.Egypt)));

        // Nobody bakes barley here, so the farm alone feeds these people.
        Assert.Equal([Role.Farm], PeopleKinds.Of(Civilization.Egypt).FoodChain);
        Assert.Equal([Role.Farm, Role.Mill, Role.Kitchen], PeopleKinds.Of(Civilization.Rome).FoodChain);

        static Good Gathers(Civilization people) => new Building(BuildingType.Farm, 0, 0, 0) { Builders = people }.Kind.Gathers;
    }

    [Fact]
    public void The_table_of_the_peoples_opens_and_names_the_words_that_the_new_crop_needs()
    {
        Assert.Contains(Civilization.Rome, CivilizationKinds.Offered);
        Assert.Contains("word.about.Farm@Egypt", CivilizationKinds.Gaps(Civilization.Egypt));
        Assert.DoesNotContain(CivilizationKinds.Gaps(Civilization.Rome), gap => gap.StartsWith("word.", StringComparison.Ordinal));
    }

    [Fact]
    public void A_farm_alone_is_no_bread_of_its_own()
    {
        var world = new SmallTown().World;
        Assert.Contains(AchievementKinds.Of(world, Branch.Crafts), kind => kind.Achievement == Achievement.OwnBread);
        Culture.Settle(world, Civilization.Egypt);
        Assert.DoesNotContain(AchievementKinds.Of(world, Branch.Crafts), kind => kind.Achievement == Achievement.OwnBread);
    }

    [Fact]
    public void People_harvest_a_new_food_and_store_it_and_eat_it()
    {
        var (town, store) = Settlers.Hamlet(3, 5, (Good.Barley, 20), (Good.StoneAxe, 4), (Good.StonePick, 4), (Good.StoneFieldTools, 4));
        var world = town.World;
        Culture.Settle(world, Civilization.Egypt);
        var farm = Construction.Found(world, Culture.Plan(world, BuildingType.Farm, 40, 14, 0), true);
        Farms.AddField(world, farm, Farms.Suggest(world, world.Get<Building>(farm), 30));
        var (mostInStore, mostAtHome) = (0, 0);
        for (var i = 0; i < 3 * Day; i++)
        {
            town.Run(1);
            mostInStore = Math.Max(mostInStore, town.Stored(store, Good.Barley));
            mostAtHome = Math.Max(mostAtHome, world.All<Household>().Sum(home => town.Stored(home.Entity, Good.Barley)));
        }
        var log = world.All<GoodsLog>().Single().Component;
        Assert.True(log.Made[Good.Barley] > 20, $"The harvest was {log.Made[Good.Barley]}.");
        Assert.True(log.Used[Good.Barley] > 20, $"The people ate {log.Used[Good.Barley]}.");
        Assert.Equal((0, 0), (log.Made[Good.Grain], town.Total(Good.Grain)));
        Assert.Equal(20 + log.Made[Good.Barley] - log.Used[Good.Barley], town.Total(Good.Barley));
        Assert.True(mostInStore > 20, $"The store had {mostInStore}.");
        Assert.True(mostAtHome > 0);
        Assert.InRange(town.People(), 10, 20);
        Assert.Contains(world.All<Mood>(), item => item.Component.Reasons.Items.Contains(new(MoodCause.Porridge, -4)));
        Assert.True(Pantry.FoodDays(world) > 0);
    }

    [Fact]
    public void A_new_food_pays_for_a_material()
    {
        var (town, city, ours, _) = Neighbors.Two([(Good.Stone, 80), (Good.Bread, 60)], [(Good.Barley, 80)]);
        // Our people fetch it on the next morning, so they need a meal and a warm night before.
        town.Warm(city);

        // Three people who are thirsty at the same moment have no messenger. Real people are not so equal.
        foreach (var ((person, needs), i) in Ownership.All<Needs>(town.World, city).Select((item, i) => (item, i)).ToArray())
        {
            town.World.Set(person, needs with { Water = 500 + (i * 200) });
        }
        town.Meet(city);
        town.Until(() => town.Messenger(Purpose.Propose) != 0, 3 * Day);
        var offer = town.World.All<Deal>().Single().Component;
        Assert.Equal((Good.Barley, Good.Stone), (offer.Gives.Items[0].Load.Good, offer.Gets.Items[0].Load.Good));
        town.Answer(Purpose.Propose, Choice.Accept);
        town.Until(() => town.Stored(ours, Good.Barley) > 0, 2 * Day);
    }

    [Fact]
    public void A_save_keeps_the_new_food()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 28, 28, 0, (Good.Barley, 12));
        var loaded = SaveFile.Read(SaveFile.Write(town.World, new() { Version = "1.0.0" }, []), []);
        Assert.Equal(12, loaded.All<Stock>().Single().Component.Held[Good.Barley]);
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
        Assert.Equal([Good.Bread, Good.Berries, Good.Meat, Good.Greens, Good.Stew, Good.Barley, Good.Grain], GoodKinds.Foods);
        Assert.Contains(Good.Barley, GoodKinds.Traded);
    }

    [Fact]
    public void The_tables_have_one_row_for_each_name()
    {
        Assert.Equal(Enum.GetValues<Good>().Length, GoodKinds.Count);
        Assert.Equal(400, Needs.FoodIn(Good.Barley));
    }
}

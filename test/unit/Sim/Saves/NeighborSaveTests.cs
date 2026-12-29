using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// Two cities in a save. Each test saves at a moment when something is open between them.
public sealed class NeighborSaveTests
{
    private const int Day = Calendar.TicksPerDay;
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30), (Good.Stone, 40)];
    private static readonly (Good, int)[] Fed = [(Good.Bread, 60), (Good.Wood, 40)];

    private static World Again(World world) => SaveFile.Read(SaveFile.Write(world, new SaveHeader(), []), GameRules.Systems());

    // Both games go on, and both get the same orders. A difference tells the first bad moment.
    private static World Same(World world, int ticks, Action<World>? play = null)
    {
        var loaded = Again(world);
        Assert.Equal(world.StateHash(), loaded.StateHash());
        for (var i = 0; i < ticks; i++)
        {
            play?.Invoke(world);
            play?.Invoke(loaded);
            world.Tick();
            loaded.Tick();
            if (i % 500 == 0)
            {
                Assert.True(world.StateHash() == loaded.StateHash(), $"Another game after {i} ticks.");
            }
        }
        Assert.Equal(world.StateHash(), loaded.StateHash());
        return loaded;
    }

    private static void Answer(World world, Choice choice)
    {
        foreach (var (person, _) in world.All<Journey>().Where(item => item.Component is { Stage: Stage.Wait, Answer: Choice.None }).ToArray())
        {
            OrderSystem.Give(world, new AnswerMessenger(person.Id, choice));
        }
    }

    [Theory]
    [InlineData(Stage.Go)]
    [InlineData(Stage.Wait)]
    public void A_messenger_on_the_way_or_with_an_open_question_goes_on(Stage stage)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Stage == stage), 3 * Day);
        town.Run(20);
        var loaded = Same(town.World, Day, world =>
        {
            if (world.Now % 700 == 0)
            {
                Answer(world, Choice.Welcome);
            }
        });
        Assert.True(Relations.Of(loaded, city, Ownership.FirstCity).Trust > 0);
    }

    [Fact]
    public void A_payment_goes_on_while_its_carrier_has_goods_in_the_hands()
    {
        // The carriers of this payment also bring something.
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 40), (Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Meet(city);
        var deal = town.World.Create();
        town.World.Set(deal, new Agreement(city, Ownership.FirstCity, new(Good.Bread, 12), new(Good.Stone, 2), 3, town.World.Now, 90 * Day));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Trade && town.World.Get<Hands>(item.Entity).Amount > 0), 3 * Day);
        var before = town.World.Get<Agreement>(deal).Owed;
        var loaded = Same(town.World, 2 * Day);
        Assert.True(!loaded.TryGet<Agreement>(deal, out var left) || left.Owed < before);
    }

    [Fact]
    public void A_deal_goes_on_with_its_messenger_its_payments_and_its_peace()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 40), (Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Meet(city);
        town.Order(new ProposeDeal(city, new([DealPart.Goods(Good.Stone, 3)]), new([DealPart.Peace])));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Propose), 2 * Day);
        Assert.Equal(DealState.Offered, Assert.Single(town.World.All<Deal>()).Component.State);
        var loaded = Same(town.World, Day);
        Assert.Equal(DealState.Agreed, Assert.Single(loaded.All<Deal>()).Component.State);
        loaded = Same(loaded, Day);
        Assert.Equal(DealKind.Peace, Assert.Single(loaded.All<Promise>()).Component.Part.Kind);
    }

    // A real land, with all rules and all bad luck. The player builds on their land, answers and trades.
    [Fact, Trait("Time", "Long")]
    public void Two_years_after_a_load_are_the_same_as_without_a_load()
    {
        var world = NewGame.Create(GameChoices.Land(12) with { Neighbors = [Civilization.Rome] }, GameRules.Systems());
        for (var i = 0; i < 5_000; i++)
        {
            world.Tick();
        }
        var middle = Cell.Of(Ownership.Middle(world, world.All<City>().Single().Entity.Id));
        var loaded = Same(world, 2 * Calendar.TicksPerYear, each =>
        {
            if (each.Now is 5_100 or 5_200)
            {
                OrderSystem.Give(each, new PlaceBuilding(BuildingType.Hut, middle.C + 10, middle.R + (each.Now == 5_100 ? 10 : 14), 0));
            }
            if (each.Now % 900 == 0)
            {
                Answer(each, each.Now % 1_800 == 0 ? Choice.Accept : Choice.Apologize);
            }
        });
        Assert.NotEmpty(Relations.Of(loaded, loaded.All<City>().Single().Entity.Id, Ownership.FirstCity).Reasons.Items);
    }

    // The first release with saves had no neighbor. Such a city stays alone, and nothing of the new rules touches it.
    [Fact]
    public void A_city_from_before_the_neighbors_stays_alone_and_lives_on()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "../../../Saves/format-1-town.terra");
        var world = SaveFile.Read(File.ReadAllBytes(file), GameRules.Systems());
        var people = Ownership.All<Citizen>(world, Ownership.FirstCity).Count;
        Assert.Equal(world.All<Citizen>().Count, people);
        for (var i = 0; i < 2 * Day; i++)
        {
            world.Tick();
        }
        Assert.Empty(world.All<City>());
        Assert.Empty(world.All<Journey>());
        Assert.Empty(world.All<Relation>());
        Assert.Contains(world.All<Building>(), item => item.Component.Type == BuildingType.Hut);
    }

    // Format 25 is the last one with a field for only one neighbor.
    [Fact]
    public void The_one_neighbor_of_an_older_game_becomes_a_list()
    {
        var world = SaveFile.Read(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "../../../Saves/format-25-kinds.terra")), []);
        Assert.Equal([Civilization.Egypt], GameChoices.Of(world)!.Neighbors.Select(neighbor => neighbor.People));
    }

    // Format 37 is the last one with one skill and one character for all neighbors.
    [Theory]
    [InlineData()]
    [InlineData("Egypt")]
    [InlineData("Egypt", "Rome", "Rome", "Egypt", "Rome")]
    public void The_one_skill_and_character_of_an_older_game_go_to_each_neighbor(params string[] peoples)
    {
        const int WithOneSkill = 37;
        const string Choices = "Terra.Sim.Terrain.GameChoices";
        var saved = SavedWorld.Of(SaveFile.Payload(NewGame.Create(GameChoices.Land(12), [])));

        // The story of a life had a place until format 43.
        saved.AddField("Terra.Sim.Lives.LifeLine", "Place", _ => null);
        saved.DropField(Choices, "Neighbors");
        saved.AddField(Choices, "Neighbors", _ => saved.MakeList("Terra.Sim.Civilizations.PeopleList", "_items", [.. peoples]));
        saved.AddField(Choices, "NeighborSkill", _ => "Hard");
        saved.AddField(Choices, "NeighborTrait", _ => "Proud");
        foreach (var step in SaveSteps.All.Skip(WithOneSkill - 1))
        {
            step(saved);
        }
        Assert.Equal(peoples.Select(people => new NeighborChoice(Enum.Parse<Civilization>(people), RivalSkill.Hard, Trait.Proud)), GameChoices.Of(saved.Build([]))!.Neighbors);
    }

    // Before format 39, the first neighbor always lived in the first place, and the page showed it.
    [Fact]
    public void A_neighbor_of_an_older_game_keeps_the_first_place_and_has_no_secret()
    {
        var world = SaveFile.Read(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "../../../Saves/format-38-kinds.terra")), []);
        Assert.All(GameChoices.Of(world)!.Neighbors, neighbor => Assert.Equal((0, 0UL, false), (neighbor.Place, neighbor.Luck, neighbor.IsSecret)));
        Assert.NotEmpty(GameChoices.Of(world)!.Neighbors);
    }

    [Fact]
    public void An_older_game_with_no_neighbor_gets_an_empty_list()
    {
        const int WithOneField = 25;
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, $"../../../Saves/format-{WithOneField}-kinds.terra"));
        SaveFile.ReadHeader(stream);
        var saved = SavedWorld.Of(SaveFile.Part(stream, (int)stream.Length));
        var kind = saved.Kinds.Single(kind => kind.Name == typeof(GameChoices).FullName);
        foreach (var choices in saved.Things[kind])
        {
            choices.Values[SavedWorld.Find(kind, "Neighbor")] = null;
        }
        foreach (var step in SaveSteps.All.Skip(WithOneField - 1))
        {
            step(saved);
        }
        Assert.Equal([], GameChoices.Of(saved.Build([]))!.Neighbors);
    }
}

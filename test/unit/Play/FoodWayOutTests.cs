using Terra.Play.Cities;
using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Deals;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;
using static Terra.Play.Tests.WayOutTests;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Play.Tests;

/// <summary>What the notice about food says, from the plants near a store to a deal with a neighbor.</summary>
public sealed class FoodWayOutTests
{
    private const string Food = "notice.LittleFood";
    private static readonly Texts English = Texts.Load("en");

    [Fact]
    public void Ripe_plants_near_a_store_come_first_and_a_right_click_there_sends_somebody()
    {
        var (town, _) = Village(logs: 60, bread: 8);
        for (var i = 0; i < 8; i++)
        {
            // Families gather too, and a bush with somebody on the way to it is no advice.
            town.Wild(WildType.BerryBush, 16 + (i * 2), 24);
        }
        var (row, step) = Look(town, Food);
        Assert.Equal((StepKind.Look, "See the plants"), (step!.Kind, step.Text));
        Assert.Contains("right-click them", row.Text, StringComparison.Ordinal);
        var person = town.World.All<Needs>()[0].Entity;
        Assert.Equal(Answer.Carry, new SmartClick(town.World).At([person.Id], step.Thing, town.World.Get<Position>(new(step.Thing)))!.Answer);
    }

    [Theory]
    [InlineData(WildType.BerryBush, 0)]
    [InlineData(WildType.Greens, 1)]
    [InlineData(WildType.HighGrass, 1)]
    public void Plants_with_nothing_to_eat_now_are_no_way_out(WildType type, int day)
    {
        var (town, _) = Village(day, logs: 60, bread: 8);
        town.Wild(type, 20, 24);
        Assert.NotEqual(StepKind.Look, Look(town, Food).Step?.Kind);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Animals_near_the_city_bring_a_camp_of_hunters_in_each_season(int day)
    {
        var (town, _) = Village(day, logs: 60, bread: 4);
        Game(town);
        var (row, step) = Look(town, Food);
        Assert.Equal((StepKind.Build, BuildingType.HuntersCamp, "Build a hunters' camp"), (step!.Kind, step.Build, step.Text));
        Assert.EndsWith("Build a hunters' camp", row.Text, StringComparison.Ordinal);
        var site = town.Site(BuildingType.HuntersCamp, 12, 28);
        Assert.Equal((StepKind.Look, site.Id), (Look(town, Food).Step!.Kind, Look(town, Food).Step!.Thing));
    }

    [Fact]
    public void In_winter_nobody_reads_that_a_field_or_a_neighbor_helps()
    {
        var (town, _) = Village(3, logs: 60, bread: 4);
        town.Building(BuildingType.Square, 10, 20);
        NoGame(town.World);
        var (row, step) = Look(town, Food);
        Assert.Null(step);
        Assert.DoesNotContain("field", row.Text, StringComparison.Ordinal);
    }

    // A new map of the ways takes too long for one picture. Until it is there, the notice says only what is true already.
    [Fact]
    public void The_first_look_at_the_land_never_stops_the_picture()
    {
        var (town, _) = Village(logs: 60, bread: 8);
        for (var i = 0; i < 8; i++)
        {
            town.Wild(WildType.BerryBush, 16 + (i * 2), 24);
        }
        town.Run(100);
        var first = Assert.Single(CityWords.AllNotices(town.World, English), notice => notice.Key == Food);
        Assert.Null(first.Way);
        WayOut.Wait(town.World);
        Assert.Equal(StepKind.Look, Assert.Single(CityWords.AllNotices(town.World, English), notice => notice.Key == Food).Way!.Kind);
    }

    // A field is no answer while another bush is ripe, and the button must not change for one look.
    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    public void After_the_last_berry_of_a_bush_the_button_never_names_another_way_for_a_moment(int others)
    {
        var (town, _) = Village(logs: 60, bread: 8);
        for (var i = 0; i <= others; i++)
        {
            town.Wild(WildType.BerryBush, 16 + (i * 2), 24);
        }
        var step = Look(town, Food).Step!;
        Assert.Equal(StepKind.Look, step.Kind);
        foreach (var bush in others == 1 ? town.World.All<Wild>().Select(item => item.Entity).ToArray() : [new Entity(step.Thing)])
        {
            town.World.Destroy(bush);
        }
        var next = Assert.Single(CityWords.AllNotices(town.World, English), notice => notice.Key == Food).Way;
        Assert.True(others == 1 ? next is null : next is { Kind: StepKind.Look } && next.Thing != step.Thing, $"{next}");
        WayOut.Wait(town.World);
        next = Assert.Single(CityWords.AllNotices(town.World, English), notice => notice.Key == Food).Way;
        Assert.Equal(others == 1 ? StepKind.Build : StepKind.Look, next!.Kind);
    }

    // What somebody sows in autumn feeds nobody soon. The player does not know what the neighbor has, so the words only say to ask.
    [Fact]
    public void In_autumn_with_nothing_in_the_land_the_button_shows_the_square()
    {
        var town = new DealTown();
        town.Run((2 * Calendar.TicksPerSeason) - (int)town.World.Now);
        town.World.Set(town.Ours, new Stock(Amounts.Of((Good.Wood, 70))));
        NoGame(town.World);
        var (row, step) = Look(town.Town, Food);
        Assert.Equal((StepKind.Square, "See the square"), (step!.Kind, step.Text));
        Assert.EndsWith("Ask a neighbor for food with a deal at the square", row.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void In_summer_the_field_that_is_missing_helps()
    {
        var (town, _) = Village(logs: 60, bread: 8);
        Assert.Equal((StepKind.Build, BuildingType.FieldChest), (Look(town, Food).Step!.Kind, Look(town, Food).Step!.Build));
    }

    // Flour that waits feeds people sooner than each new field.
    [Fact]
    public void Flour_that_nobody_bakes_asks_for_the_oven()
    {
        var (town, store) = Village(2, logs: 60);
        town.World.Set(store, new Stock(Amounts.Of((Good.Flour, 30), (Good.Wood, 60))));
        var step = Look(town, Food).Step!;
        Assert.Equal((StepKind.Build, Role.Kitchen), (step.Kind, BuildingKinds.RoleOf(step.Build!.Value)));
    }

    // Four bushes feed a crowd for less than an hour. The number of the notice would not move.
    [Fact]
    public void For_many_people_a_few_bushes_are_no_way_out_while_something_else_helps()
    {
        var (town, _) = Village(logs: 60, bread: 8);
        for (var i = 0; i < 4; i++)
        {
            town.Wild(WildType.BerryBush, 16 + (i * 2), 24);
        }
        Assert.Equal(StepKind.Look, Look(town, Food).Step!.Kind);
        for (var i = 0; i < 80; i++)
        {
            town.World.Set(town.Person(4 + (i % 40), 50 + (i / 40)), Needs.Fresh with { Food = 0 });
        }
        Assert.Equal(StepKind.Build, Look(town, Food).Step!.Kind);
    }

    // A camp needs its people, their spears and the first hunt. Before that, a second one says nothing about the food.
    [Fact]
    public void A_place_that_is_new_gets_time_before_the_notice_asks_for_another_one()
    {
        var (town, _) = Village(logs: 60, bread: 4);
        Game(town);
        var camp = town.Building(BuildingType.HuntersCamp, 12, 28);
        Fill(town, camp);
        Assert.Equal(BuildingType.HuntersCamp, Look(town, Food).Step!.Build);
        CityHistory.Built(town.World, Ownership.FirstCity, town.World.Get<Building>(camp));
        Assert.NotEqual(BuildingType.HuntersCamp, Look(town, Food).Step?.Build);
        var field = town.Farm(30, 30, 40);
        Fill(town, field);
        CityHistory.Built(town.World, Ownership.FirstCity, town.World.Get<Building>(field));
        Fill(town, town.Building(BuildingType.Mill, 40, 20));
        Fill(town, town.Building(BuildingType.Bakery, 50, 20));

        // Something else can come after it, and that is not what the food waits for.
        CityHistory.Built(town.World, Ownership.FirstCity, town.World.Get<Building>(town.Building(BuildingType.Hut, 4, 40)));
        var (row, step) = Look(town, Food);
        Assert.Null(step);
        Assert.EndsWith("A new place needs time: Farm", row.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_notice_says_the_time_of_the_top_bar()
    {
        var (town, _) = Village(logs: 60, bread: 8);
        var row = Look(town, Food).Row;
        Assert.Contains(CityWords.HowLong(English, Pantry.FoodDays(town.World)), row.Text, StringComparison.Ordinal);
    }

    // The tip of the notice is gone when the player looks at the plants.
    [Theory]
    [InlineData(WildType.BerryBush, 1)]
    [InlineData(WildType.FruitTree, 2)]
    [InlineData(WildType.Greens, 0)]
    public void The_panel_of_ripe_plants_says_how_to_pick_them(WildType type, int day)
    {
        var (town, _) = Village(day);
        Assert.Contains("right-click them", WildWords.State(town.World, English, town.Wild(type, 20, 24).Id), StringComparison.Ordinal);
    }

    // The wood and the food use the same words, and only the name of the work is another one.
    [Theory]
    [InlineData("en", "Hunters' camp: high priority")]
    [InlineData("es", "Campamento de cazadores: prioridad alta")]
    public void The_button_for_the_priority_names_the_work(string language, string words)
    {
        var (town, _) = Village(logs: 60, bread: 8);
        var texts = Texts.Load(language);
        var row = new Words.Notice("Tip", 7, Key: Food) { Problem = "Problem", Way = new(StepKind.Importance, "", BuildingType.HuntersCamp) };
        var step = NextSteps.Of(town.World, texts, [row], 7)!;
        Assert.Equal(words, step.Text);
        Assert.EndsWith(". Problem", step.Tip, StringComparison.Ordinal);
    }

    private static void Fill(SmallTown town, Entity place)
    {
        for (var i = 0; i < town.World.Get<Building>(place).Kind.Jobs; i++)
        {
            town.World.Set(town.Person(20 + i, 40), new Job(place.Id, true));
        }
    }

    // The herds that came by themselves in the days before, or the hunters are the way out.
    private static void NoGame(World world)
    {
        foreach (var (herd, _) in world.All<WildHerd>())
        {
            world.Destroy(herd);
        }
    }

    private static void Game(SmallTown town)
    {
        WildHerds.Add(town.World, HerdType.Deer, SmallTown.At(14, 34), 6, 0);
    }
}

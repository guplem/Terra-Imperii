using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Living;

// Who goes to work far away serves the body first. Else the hunger calls the person back at the door.
public sealed class FarWorkTests
{
    private const int Near = 40;
    private const int Far = 170;

    private static readonly Needs Morning = Needs.Fresh with { Food = 580, Water = 1000 };

    [Fact]
    public void A_digger_of_a_far_quarry_works_a_third_of_the_daylight()
    {
        var (town, digger) = Digger(Far, Morning, 60);
        var work = 0;
        for (var i = 0; i < Clock.NightStart; i++)
        {
            town.World.Tick();
            work += IsDoing(town, digger, Deed.Dig) ? 1 : 0;
        }
        Assert.InRange(work, Clock.NightStart / 3, Clock.NightStart);
    }

    [Theory]
    [InlineData(Far, 580, 1000, 60, ErrandKind.Eat)]
    [InlineData(Near, 580, 1000, 60, ErrandKind.Craft)]
    [InlineData(Far, 1000, 600, 60, ErrandKind.Drink)]
    [InlineData(Near, 1000, 600, 60, ErrandKind.Craft)]
    [InlineData(Far, 1000, 1000, 60, ErrandKind.Craft)]
    // The last bread of a hungry city stays until somebody is really hungry.
    [InlineData(Far, 640, 1000, 2, ErrandKind.Craft)]
    // With no food at all, waiting helps nobody.
    [InlineData(Far, 450, 1000, 0, ErrandKind.Craft)]
    public void The_way_to_the_work_decides_what_comes_first(int quarry, int food, int water, int loaves, ErrandKind first)
    {
        var (town, digger) = Digger(quarry, Needs.Fresh with { Food = food, Water = water }, loaves);
        town.Until(() => town.World.Has<Errand>(digger), 10);
        Assert.Equal(first, town.World.Get<Errand>(digger).Kind);
    }

    // The food is farther than the work here, but the walk to the work would be for nothing.
    [Fact]
    public void Who_would_arrive_hungry_turns_to_the_food_at_once()
    {
        var (town, digger) = Digger(Far, Needs.Fresh with { Food = 450, Water = 1000 }, 60, 100);
        town.Until(() => town.World.Has<Errand>(digger), 10);
        Assert.Equal(ErrandKind.Eat, town.World.Get<Errand>(digger).Kind);
    }

    // The food is in the west and the work in the east. There is enough in the stomach to work for a while.
    [Theory]
    [InlineData(60, ErrandKind.Eat)]
    [InlineData(100, ErrandKind.Craft)]
    public void Who_can_work_for_a_while_eats_first_only_when_the_food_is_nearer_than_the_work(int at, ErrandKind first)
    {
        var (town, digger) = Digger(Far, Needs.Fresh with { Food = 600, Water = 1000 }, 60, at);
        town.Until(() => town.World.Has<Errand>(digger), 10);
        Assert.Equal(first, town.World.Get<Errand>(digger).Kind);
    }

    // A digger with the same hunger eats first, because the work there is long. Full hands go home before the meal.
    [Theory]
    [InlineData(true, ErrandKind.Eat)]
    [InlineData(false, ErrandKind.Haul)]
    public void A_carrier_only_needs_the_food_for_the_way(bool isDigger, ErrandKind first)
    {
        var (town, person) = Digger(Far, Needs.Fresh with { Food = 600, Water = 1000 }, 60);
        if (!isDigger)
        {
            town.World.Set(new Entity(town.World.Get<Job>(person).Workplace), new Stock(Amounts.Of((Good.Stone, 5))));
            town.World.Remove<Job>(person);
        }
        town.Until(() => town.World.Has<Errand>(person), 10);
        Assert.Equal(first, town.World.Get<Errand>(person).Kind);
    }

    [Fact]
    public void A_hungry_carrier_far_from_the_store_brings_the_stone_there_before_the_meal()
    {
        var (town, person) = Digger(Far, Needs.Fresh with { Food = 450, Water = 1000 }, 60, 110);
        town.World.Remove<Job>(person);
        town.World.Set(person, new Hands(Good.Stone, 1, Good.None, 0));
        town.Until(() => town.World.Has<Errand>(person), 10);
        Assert.Equal((ErrandKind.Haul, Good.Stone), (town.World.Get<Errand>(person).Kind, town.World.Get<Errand>(person).Good));
    }

    [Fact]
    public void Nobody_eats_for_ever_before_a_walk_that_is_longer_than_a_full_stomach()
    {
        var (town, digger) = Digger(380, Needs.Fresh with { Food = 300, Water = 1000 }, 60, size: 400);
        town.Building(BuildingType.Well, 374, 10);
        town.Until(() => IsDoing(town, digger, Deed.Dig), Day);
    }

    // The hunger of the evening came first, and then the person walked back in the night, only for the tool.
    [Fact]
    public void A_hungry_digger_leaves_the_tool_at_the_far_quarry()
    {
        var (town, digger) = Digger(Far, Needs.Fresh with { Food = 450, Water = 1000 }, 60, Far - 2);
        var quarry = town.World.Get<Job>(digger).Workplace;
        town.Until(() => town.World.Get<Hands>(digger).HasTool, 200);
        town.Until(() => town.World.TryGet<Errand>(digger, out var errand) && errand.Kind == ErrandKind.Eat, Day);
        Assert.False(town.World.Get<Hands>(digger).HasTool);
        Assert.Equal(1, town.Stored(new(quarry), Good.StonePick));
    }

    [Fact]
    public void In_a_hungry_city_nobody_walks_to_the_quarry_only_to_turn_back()
    {
        var (town, digger) = Digger(Far, Needs.Fresh with { Food = 500, Water = 1000 }, 4);
        town.Until(() => town.World.TryGet<Errand>(digger, out _), 2_000);
        Assert.Equal(ErrandKind.Eat, town.World.Get<Errand>(digger).Kind);
        Assert.InRange(town.NeedsOf(digger).Food, 300, Needs.Low);
    }

    [Fact]
    public void Nobody_starts_a_long_walk_to_work_that_ends_after_bedtime()
    {
        var (town, digger) = Digger(Far, Needs.Fresh with { Food = 1000, Water = 1000 }, 60);
        town.World.Remove<Needs>(digger);
        town.World.Set(digger, new Controlled());
        town.WaitUntil(Clock.NightStart - 600);
        town.World.Remove<Controlled>(digger);
        town.World.Set(digger, Needs.Fresh with { Food = 1000, Water = 1000 });
        for (var i = 0; i < 600; i++)
        {
            town.World.Tick();
            Assert.False(town.World.TryGet<Errand>(digger, out var errand) && errand.Kind == ErrandKind.Craft);
        }
    }

    private static bool IsDoing(SmallTown town, Entity person, Deed deed) =>
        town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == deed;

    private static (SmallTown Town, Entity Digger) Digger(int quarry, Needs needs, int loaves, int at = 14, int size = 200)
    {
        var town = new SmallTown(size, (c, _) => c >= quarry ? Ground.Stone : Ground.Grass);
        town.Building(BuildingType.Store, 10, 10, 0, (Good.Bread, loaves));
        town.Building(BuildingType.Well, 18, 10);
        var place = town.Building(BuildingType.Quarry, quarry, 10, 0, (Good.StonePick, 1));
        var digger = town.Settler(at, 18, needs: needs);
        town.World.Set(digger, new Job(place.Id, true, true));
        return (town, digger);
    }
}

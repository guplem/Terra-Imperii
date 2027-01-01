using Terra.Measure;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Measure;

// `bun run measure-rules --player=none` plays 20 lands. Here one land is enough to prove that the check can fail.
public sealed class StartCheckTests
{
    private static readonly CityLog Calm = new(1, 0, 0, 0, 0, 0, 0);

    private static StartLife Life(ulong land, CityLog? log = null) =>
        new(land, 14, 15, log ?? Calm, new(210, 400, 600), [12, 9, 14, 8, 11]);

    [Fact]
    public void A_village_that_feeds_itself_passes_and_two_deaths_of_cold_are_luck()
    {
        Assert.Empty(StartCheck.Faults([Life(1), Life(2, Calm with { DiedOfCold = 2 }), Life(3, Calm with { DiedOfAge = 1 })]));
    }

    [Fact]
    public void Each_fault_says_in_plain_words_what_happened_and_where()
    {
        Assert.Equal("1 person died of hunger. (lands: 2)", Fault(Life(2, Calm with { DiedOfHunger = 1 })));
        Assert.Equal("2 people died of thirst. (lands: 2)", Fault(Life(2, Calm with { DiedOfThirst = 2 })));
        Assert.Equal("4 people went away, because their life was bad. (lands: 2)", Fault(Life(2, Calm with { Left = 4 })));
        Assert.StartsWith("3 people died of cold.", Fault(Life(2, Calm with { DiedOfCold = 3 })), StringComparison.Ordinal);
        Assert.StartsWith("Only 9 of 14 people were left", Fault(Life(2) with { Last = 9 }), StringComparison.Ordinal);
        Assert.StartsWith("After the first year, the food fell to 0.4 days.", Fault(Life(2) with { Food = new(40, 300, 500) }), StringComparison.Ordinal);
        Assert.StartsWith("The food grew to 30.0 days.", Fault(Life(2) with { Food = new(210, 900, 3_000) }), StringComparison.Ordinal);
        Assert.StartsWith("The goods on the ground grew for years, up to 90.", Fault(Life(2) with { OnGround = [20, 50, 45, 70, 90] }), StringComparison.Ordinal);
        Assert.Equal("3 people died of hunger. (lands: 1, 2)", Assert.Single(StartCheck.Faults([Life(1, Calm with { DiedOfHunger = 1 }), Life(2, Calm with { DiedOfHunger = 2 })])));

        static string Fault(StartLife bad) => Assert.Single(StartCheck.Faults([Life(1), bad]));
    }

    [Fact, Trait("Time", "Long")]
    public void A_start_with_no_farm_and_no_food_fails()
    {
        var world = StartCheck.Village(12);
        foreach (var (entity, _) in world.All<Building>().Where(item => item.Component.Role == Role.Farm).ToArray())
        {
            world.Destroy(entity);
        }
        foreach (var (entity, _) in world.All<Stock>().ToArray())
        {
            world.Set(entity, Stock.Empty);
        }
        Assert.Contains(StartCheck.Faults([StartCheck.Live(world, 12, years: 2)]), fault => fault.Contains("the food fell to", StringComparison.Ordinal));
    }

    [Fact, Trait("Time", "Long")]
    public void The_village_of_the_game_lives_its_first_four_days_with_no_orders()
    {
        var world = StartCheck.Village(1);
        var life = StartCheck.Live(world, 1, years: 1);
        Assert.Empty(StartCheck.Faults([life]));
        Assert.Equal(Calendar.FourDays, world.Now);
        Assert.True(life.Last >= life.First, $"{life.Last} people of {life.First}.");
        Assert.Empty(world.All<Site>());
    }
}

using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Tests.Living;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Pastimes;

// In winter, a night outside makes people ill. A visit must never cost health.
public sealed class WinterTests
{
    // A hut with a fire, and a place for visitors so many metres away.
    private static (SmallTown Town, Entity Person, Entity Place) Winter(BuildingType type, int metres, int hour, int age = 25, Needs? needs = null)
    {
        var town = new SmallTown(160);
        var hut = town.Building(BuildingType.Hut, 20, 20);
        var place = town.Building(type, 20 + (metres / 2), 20);
        town.Building(BuildingType.Well, 26, 26);
        town.WaitUntil((3 * Calendar.TicksPerSeason) + hour);
        var person = town.Settler(21, 25, age, needs);
        town.World.Set(person, new Resident(hut.Id));
        town.World.Set(hut, new Stock(Amounts.Of((Good.Wood, 20), (Good.Bread, 20))));
        return (town, person, place);
    }

    [Theory]
    [InlineData(140, 260)]
    [InlineData(140, 1_300)]
    [InlineData(250, 2_200)]
    [InlineData(40, 300)]
    public void A_visit_of_a_winter_day_ends_in_time_for_the_fire(int metres, int beforeNight)
    {
        var (town, person, market) = Winter(BuildingType.Market, metres, Clock.NightStart - beforeNight, needs: Needs.Fresh with { Warmth = 700 });
        town.World.Set(person, new Visit(Deed.Browse, market.Id, 5, 4));
        while (town.Does(person) != Deed.Sleep)
        {
            town.Run(1);
            Assert.True(Clock.TimeOfDay(town.World.Now) < Clock.NightStart + (Day / 6) && Clock.TimeOfDay(town.World.Now) > Day / 6, "Nobody is in bed.");
            Assert.True(town.NeedsOf(person) is { Warmth: > 200, Health: 1_000 }, $"{town.NeedsOf(person)} at {Clock.TimeOfDay(town.World.Now)}");
        }
        Assert.True(town.IsIn(person, town.HomeOf(person)));
    }

    [Theory]
    [InlineData(60, 350)]
    [InlineData(25, 700)]
    [InlineData(25, 1_000)]
    public void An_order_in_a_winter_night_never_costs_health(int age, int warmth)
    {
        var (town, person, temple) = Winter(BuildingType.Temple, 140, Clock.NightStart + 10, age, Needs.Fresh with { Warmth = warmth, Health = 650 });
        town.Order(new GoOut(person.Id, temple.Id));
        for (var i = 0; i < Day / 2; i++)
        {
            town.Run(1);
            Assert.True(town.NeedsOf(person) is { Warmth: > 0, Health: >= 650 }, $"{town.NeedsOf(person)} at {i}");
        }
    }

    [Theory]
    [InlineData(1_500)]
    [InlineData(Clock.NightStart + 10)]
    public void A_warm_person_goes_to_a_near_temple_when_the_player_asks_also_in_winter(int hour)
    {
        var (town, person, temple) = Winter(BuildingType.Temple, 40, hour);
        town.Order(new GoOut(person.Id, temple.Id));
        town.Until(() => Joys.Of(town.World, person, Terra.Sim.Moods.MoodCause.Temple) != null, 900);
    }

    [Fact]
    public void Who_is_too_cold_for_the_night_says_so()
    {
        var (town, person, temple) = Winter(BuildingType.Temple, 140, Clock.NightStart + 10, needs: Needs.Fresh with { Warmth = 200 });
        town.Order(new GoOut(person.Id, temple.Id));
        town.Run(1);
        Assert.Equal(Refusal.TooCold, town.World.All<RefusedOrder>()[^1].Component.Reason);
        Assert.False(town.World.Has<Visit>(person));
    }

    // The visit is set here, so that no check of the order stops it at the start.
    [Theory]
    [InlineData(200, 25)]
    [InlineData(250, 25)]
    [InlineData(140, 70)]
    public void Who_gets_cold_on_the_way_turns_around_at_once(int metres, int age)
    {
        var (town, person, market) = Winter(BuildingType.Market, metres, Clock.NightStart + 10, age, Needs.Fresh with { Warmth = 700 });
        town.World.Set(person, new Visit(Deed.Browse, market.Id, 5, 5, ByOrder: true));
        var least = Needs.Full;
        while (town.Does(person) != Deed.Sleep)
        {
            town.Run(1);
            least = Math.Min(least, town.NeedsOf(person).Warmth);
            Assert.True(Clock.IsNight(town.World.Now), "Nobody is in bed.");
        }
        Assert.InRange(least, 200, 350);
        Assert.Equal(1_000, town.NeedsOf(person).Health);
    }

    [Theory]
    [InlineData(40, 700, true)]
    [InlineData(40, 1_000, true)]
    [InlineData(170, 700, false)]
    [InlineData(200, 700, false)]
    [InlineData(250, 1_000, false)]
    public void An_order_in_a_winter_night_is_refused_or_the_person_arrives(int metres, int warmth, bool arrives)
    {
        var (town, person, temple) = Winter(BuildingType.Temple, metres, Clock.NightStart + 10, needs: Needs.Fresh with { Warmth = warmth });
        town.Order(new GoOut(person.Id, temple.Id));
        town.Run(1);
        Assert.Equal(arrives ? [] : [Refusal.TooCold], town.World.All<RefusedOrder>().Select(item => item.Component.Reason));
        town.Run(1_500);
        Assert.Equal(arrives, Joys.Of(town.World, person, Terra.Sim.Moods.MoodCause.Temple) != null);
    }
}

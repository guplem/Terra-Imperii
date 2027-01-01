using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Forests;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests;

// What a day means for the player and for a body. A change of the length of the day must keep all of it.
public sealed class CalendarTests
{
    private const int Minute = 60 * World.TicksPerSecond;

    [Fact]
    public void A_day_takes_15_minutes_with_10_minutes_of_light()
    {
        Assert.Equal(15 * Minute, Calendar.TicksPerDay);
        Assert.Equal(10 * Minute, Clock.NightStart);
    }

    [Fact]
    public void A_body_needs_in_a_day_what_it_always_needed()
    {
        const int turns = Calendar.TicksPerDay / NeedSystem.Interval;
        Assert.Equal(0, Calendar.TicksPerDay % NeedSystem.Interval);
        Assert.Equal(120, turns);
        Assert.Equal(Needs.FoodPerDay, turns * NeedSystem.Hunger);

        // Seven logs and a half burn from one sunrise to the next one, and a home burns them only while somebody is there.
        Assert.Equal(75, Calendar.TicksPerDay * 10 / Hearth.LogTicks);
    }

    [Fact]
    public void A_person_grows_up_in_about_three_hours_whatever_the_calendar_says()
    {
        Assert.InRange(Body.Adulthood, 180 * Minute, 190 * Minute);
        var child = new Citizen(Sex.Female, 0, 50, 50, 50);
        Assert.Equal(Body.AdultAge, Body.Age(child, Body.Adulthood));

        // After it, a year of the life takes 40 minutes.
        Assert.Equal(Body.AdultAge + 1, Body.Age(child, Body.Adulthood + (40 * Minute)));
    }

    [Fact]
    public void A_young_tree_needs_about_two_hours()
    {
        var tree = new Sapling(TreeKind.Broadleaf, 1000, 0, 0);
        Assert.True(tree.Grown(85 * Minute) < 1000);
        Assert.Equal(1000, tree.Grown(120 * Minute));

        // One that comes in autumn has a whole winter to wait.
        var late = tree with { Since = 2 * Calendar.TicksPerSeason };
        Assert.InRange(late.Grown(late.Since + (120 * Minute)), 700, 1000);
    }

    [Fact]
    public void A_day_of_work_is_the_same_part_of_each_day()
    {
        Assert.InRange(CoinRules.FullDay * 100 / Calendar.TicksPerDay, 55, 60);
        Assert.InRange(ToolRules.TicksOfADay * 100 / Calendar.TicksPerDay, 40, 43);
        Assert.Equal(CoinRules.DayPay * CoinRules.Hundred, CoinRules.PayFor(CoinRules.FullDay));
    }
}

using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Tests.Living;
using Terra.Sim.Tests.Pastimes;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Moods;

public sealed class MoodTests
{
    private static MoodCause[] Causes(SmallTown town, Entity person) =>
        [.. Mood.Of(town.World, person).Reasons.Items.Select(reason => reason.Cause)];

    // One turn of the mood, and no time for a remedy: the player holds the body.
    private static MoodCause[] Ask(SmallTown town, Entity person)
    {
        town.World.Set(person, new Controlled());
        town.Run(101);
        return Causes(town, person);
    }

    [Fact]
    public void The_reasons_add_up_to_the_mood()
    {
        var (town, _) = Hamlet(2, 3, (Good.Bread, 40));
        town.Building(BuildingType.Temple, 40, 20);
        for (var i = 0; i < 20; i++)
        {
            town.Run(300);
            foreach (var (_, mood) in town.World.All<Mood>())
            {
                Assert.NotEmpty(mood.Reasons.Items);
                Assert.Equal(mood.Value, mood.Reasons.Items.Sum(reason => reason.Value));
            }
        }
    }

    [Theory]
    [InlineData(MoodCause.Hungry, 100, 900, 900, 1000)]
    [InlineData(MoodCause.Thirsty, 900, 100, 900, 1000)]
    [InlineData(MoodCause.Tired, 900, 900, 100, 1000)]
    public void Each_bad_need_is_a_reason_and_makes_the_mood_worse(MoodCause cause, int food, int water, int sleep, int warmth)
    {
        var town = new SmallTown();
        var fine = town.Settler(10, 10, needs: new(900, 900, 900, 1000, 1000, Good.Bread));
        var person = town.Settler(20, 20, needs: new(food, water, sleep, warmth, 1000, Good.Bread));
        Assert.DoesNotContain(cause, Ask(town, fine));
        Assert.Contains(cause, Ask(town, person));
        Assert.True(Mood.Of(town.World, person).Value < Mood.Of(town.World, fine).Value);
    }

    [Fact]
    public void A_good_home_with_water_a_temple_and_a_market_near_makes_people_happy()
    {
        var town = new SmallTown(200);
        town.Building(BuildingType.BrickHouse, 20, 20);
        town.Building(BuildingType.Well, 28, 20);
        town.Building(BuildingType.Temple, 40, 20);
        town.Building(BuildingType.Market, 20, 40);
        var (rich, _) = town.Couple(24, 28);
        town.Remembers(rich, MoodCause.Temple);
        town.Remembers(rich, MoodCause.Market);
        Assert.Equal(
            [MoodCause.Bread, MoodCause.GoodHome, MoodCause.WaterNear, MoodCause.WithFamily, MoodCause.Market, MoodCause.Temple],
            Ask(town, rich));
    }

    // The best home of the city does not comfort a person who starves, dries out, freezes or is very ill.
    [Theory]
    [InlineData(0, 900, 1000, 900)]
    [InlineData(900, 0, 1000, 900)]
    [InlineData(900, 900, 0, 900)]
    [InlineData(900, 900, 1000, 290)]
    public void Nobody_in_danger_has_a_good_mood(int food, int water, int warmth, int health)
    {
        var town = new SmallTown(200);
        town.WaitUntil(3 * Calendar.TicksPerSeason);
        town.Building(BuildingType.BrickHouse, 20, 20);
        town.Building(BuildingType.Temple, 40, 20);
        town.Building(BuildingType.Market, 20, 40);
        var (person, _) = town.Couple(24, 28);
        town.World.Set(person, new Needs(food, water, 900, warmth, health, Good.Bread));
        town.Remembers(person, MoodCause.Temple);
        town.Remembers(person, MoodCause.Market);
        Ask(town, person);
        Assert.InRange(Mood.Of(town.World, person).Value, -200, Mood.VeryLow - 1);
        Assert.All(Mood.Of(town.World, person).Reasons.Items, reason => Assert.True(reason.Value < 0));
    }

    [Fact]
    public void A_person_who_gets_well_feels_the_good_things_again()
    {
        var town = new SmallTown();
        var person = town.Settler(20, 20, needs: new(900, 900, 900, 1000, 600, Good.Bread));
        Assert.Equal([MoodCause.Bread, MoodCause.Ill, MoodCause.Homeless], Ask(town, person));
        town.World.Set(person, Needs.Fresh);
        Assert.DoesNotContain(MoodCause.Ill, Ask(town, person));
    }

    [Fact]
    public void A_poor_hut_far_from_water_is_better_than_no_home()
    {
        var town = new SmallTown(200);
        town.Building(BuildingType.Well, 10, 10);
        var alone = town.Settler(180, 186);
        Assert.Equal([MoodCause.Bread, MoodCause.Homeless], Ask(town, alone));
        town.Building(BuildingType.Hut, 180, 180);
        town.Run(100);
        Assert.Equal([MoodCause.Bread, MoodCause.WaterFar], Ask(town, alone));
    }

    [Fact]
    public void The_family_is_sad_after_a_death_and_then_it_passes()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var parents = town.Couple(20, 26);
        var child = town.Child(22, 26, 6, parents);
        var stranger = town.Settler(24, 26);
        town.Run(1);
        Deaths.Die(town.World, parents.Man, DeathCause.OldAge);
        Assert.Contains(MoodCause.Grief, Ask(town, parents.Woman));
        Assert.Contains(MoodCause.Grief, Ask(town, child));
        Assert.DoesNotContain(MoodCause.Grief, Ask(town, stranger));
        town.World.Set(parents.Woman, new Grief(town.World.Now - Grief.Lasts));
        Assert.DoesNotContain(MoodCause.Grief, Ask(town, parents.Woman));
    }

    [Fact]
    public void A_long_walk_to_work_is_a_reason()
    {
        var town = new SmallTown(120);
        town.Building(BuildingType.Hut, 10, 10);
        var well = town.Building(BuildingType.Well, 16, 12);
        var camp = town.Building(BuildingType.WoodCamp, 100, 100);
        var (near, far) = (town.Settler(10, 16), town.Settler(11, 16));
        town.World.Set(near, new Job(well.Id, true));
        town.World.Set(far, new Job(camp.Id, true));
        foreach (var person in new[] { near, far })
        {
            town.World.Set(person, new Controlled());
        }
        town.Run(200);
        Assert.Contains(MoodCause.WorkNear, Causes(town, near));
        Assert.Contains(MoodCause.LongWalk, Causes(town, far));
        town.Run(Day);
        Assert.DoesNotContain(MoodCause.NoWork, Causes(town, near));
    }

    [Fact]
    public void Who_keeps_a_home_does_not_miss_work()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 10, 10, 0, (Good.Bread, 8));
        var (keeper, free) = (town.Settler(10, 16), town.Settler(12, 16));
        town.World.Set(keeper, new Resident(home.Id));
        town.Run(200);
        Assert.DoesNotContain(MoodCause.NoWork, Causes(town, free));
        town.Run(Day);
        Assert.Equal(home, Keepers.HomeOf(town.World, keeper));
        Assert.DoesNotContain(MoodCause.NoWork, Causes(town, keeper));
        Assert.Contains(MoodCause.NoWork, Causes(town, free));
    }

    [Fact]
    public void A_person_whom_the_player_leads_does_not_miss_work()
    {
        var town = new SmallTown();
        var (led, free) = (town.Settler(10, 16), town.Settler(12, 16));
        town.World.Set(led, new Controlled());
        town.Run(Day + 200);
        Assert.DoesNotContain(MoodCause.NoWork, Causes(town, led));
        Assert.Contains(MoodCause.NoWork, Causes(town, free));
    }

    [Theory]
    [InlineData(-60, 70)]
    [InlineData(0, 100)]
    [InlineData(60, 100)]
    public void An_unhappy_person_works_slower(int mood, int percent)
    {
        var town = new SmallTown();
        var tree = town.Tree(20, 20);
        var person = town.Settler(20, 21);
        var normal = ActionRules.Work(town.World, person, Act.Work(Deed.Chop, tree));
        town.World.Set(person, new Mood(mood, MoodReasons.None));
        Assert.Equal(normal * percent / 100, ActionRules.Work(town.World, person, Act.Work(Deed.Chop, tree)));
    }

    // Homeless with bread is -5, and with little sleep it is -11.
    [Theory]
    [InlineData(100, true)]
    [InlineData(900, false)]
    public void A_person_thinks_of_leaving_until_the_mood_is_only_a_little_bad(int sleep, bool stillLeaves)
    {
        var town = new SmallTown();
        town.WaitUntil(500);
        var person = town.Settler(20, 26, needs: new(900, 900, sleep, 1000, 1000, Good.Bread));
        town.World.Set(person, new Mood(-40, MoodReasons.None, 7));
        Ask(town, person);
        Assert.Equal((stillLeaves ? 7 : -1, stillLeaves), (Mood.Of(town.World, person).LowSince, Mood.Of(town.World, person).ThinksOfLeaving));
    }
}

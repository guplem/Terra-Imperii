using Terra.Play.Life;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>An animal goes from one act to the next with no jump.</summary>
public sealed class HabitTests
{
    private const float Step = 0.05f;

    // The acts that can follow each one. All other changes would look like a jump.
    private static readonly Dictionary<Act, Act[]> Follows = new()
    {
        [Act.Stand] = [Act.Listen, Act.Lower, Act.LieDown, Act.Walk, Act.Gallop],
        [Act.Listen] = [Act.Stand, Act.Lower, Act.LieDown, Act.Walk, Act.Gallop],
        [Act.Lower] = [Act.Eat, Act.Gallop],
        [Act.Eat] = [Act.Raise, Act.Gallop],
        [Act.Raise] = [Act.Stand, Act.Listen, Act.Gallop],
        [Act.Walk] = [Act.Stand, Act.Listen, Act.Gallop],
        [Act.Gallop] = [Act.Leap, Act.Stand, Act.Walk, Act.Listen],
        [Act.Leap] = [Act.Gallop],
        [Act.LieDown] = [Act.Rest, Act.StandUp, Act.Gallop],
        [Act.Rest] = [Act.StandUp],
        [Act.StandUp] = [Act.Stand, Act.Gallop],
    };

    [Fact]
    public void No_act_follows_one_that_ends_in_another_pose()
    {
        for (var seed = 0; seed < 40; seed++)
        {
            var habit = Make(seed);
            habit.Begin();
            for (var i = 0; i < 6000; i++)
            {
                var before = habit.Act;
                habit.Live((Wish)(i / 200 * 7 % Enum.GetValues<Wish>().Length), Step, habit.Goes ? 1 * Step : 0);
                Assert.True(habit.Act == before || Follows[before].Contains(habit.Act), $"{habit.Act} came after {before}.");
                Assert.InRange(habit.Moment, 0, 1.2f);
            }
        }
    }

    [Theory]
    [InlineData(Wish.Go, Act.Walk, 4)]
    [InlineData(Wish.Flee, Act.Gallop, 2)]
    public void From_each_quiet_act_it_soon_does_what_it_must(Wish wish, Act goal, float limit)
    {
        for (var seed = 0; seed < 60; seed++)
        {
            var habit = Make(seed);
            habit.Begin();
            var time = 0f;
            for (; habit.Act != goal && time < 20; time += Step)
            {
                habit.Live(wish, Step, 0);
            }
            Assert.InRange(time, 0, limit);
        }
    }

    [Fact]
    public void An_animal_that_wants_to_eat_eats_and_goes_on()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var habit = Make(seed);
            habit.Begin();
            for (var i = 0; i < 60 * 12; i++)
            {
                habit.Live(Wish.Eat, Step, 0);
            }
            Assert.Equal(Act.Eat, habit.Act);
        }
    }

    [Fact]
    public void A_heavy_animal_runs_and_never_leaps()
    {
        var random = new Random(3);
        var habit = new Habit(random.NextSingle, _ => new(1, 2), leaps: false);
        for (var i = 0; i < 3000; i++)
        {
            habit.Live(Wish.Flee, Step, 0.1f);
            Assert.NotEqual(Act.Leap, habit.Act);
        }
        Assert.Equal(Act.Gallop, habit.Act);
    }

    [Fact]
    public void An_animal_that_wants_to_rest_lies_down_and_stays_there()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var habit = Make(seed);
            habit.Begin();
            for (var i = 0; i < 60 * 12; i++)
            {
                habit.Live(Wish.Rest, Step, 0);
            }
            Assert.Equal(Act.Rest, habit.Act);
        }
    }

    [Theory]
    [InlineData(0.2f, Act.Gallop)]
    [InlineData(1.8f, Act.StandUp)]
    public void An_animal_that_only_begins_to_lie_down_runs_at_once(float seconds, Act next)
    {
        var habit = Make(3);
        while (habit.Act != Act.LieDown)
        {
            habit.Live(Wish.Calm, Step, 0);
        }
        habit.Live(Wish.Calm, seconds, 0);
        habit.Live(Wish.Flee, Step, 0);
        Assert.Equal(next, habit.Act);
    }

    [Fact]
    public void A_calm_animal_does_each_quiet_act()
    {
        var habit = Make(3);
        HashSet<Act> seen = [];
        for (var i = 0; i < 40_000; i++)
        {
            habit.Live(Wish.Calm, Step, 0);
            seen.Add(habit.Act);
        }
        Assert.Equal([Act.Stand, Act.Listen, Act.Lower, Act.Eat, Act.Raise, Act.LieDown, Act.Rest, Act.StandUp], seen.Order());
    }

    [Fact]
    public void The_feet_follow_the_ground_and_not_the_time()
    {
        var habit = Make(1);
        habit.Live(Wish.Go, Step, 0);
        Assert.Equal(Act.Walk, habit.Act);
        habit.Live(Wish.Go, 1, 0);
        Assert.Equal(0, habit.Moment);
        habit.Live(Wish.Go, Step, 0.7f);
        Assert.Equal(0.5f, habit.Moment, 3);
    }

    [Fact]
    public void Two_animals_do_not_keep_the_same_time()
    {
        var (one, two) = (Make(1), Make(2));
        one.Begin();
        two.Begin();
        var same = 0;
        for (var i = 0; i < 4000; i++)
        {
            one.Live(Wish.Calm, Step, 0);
            two.Live(Wish.Calm, Step, 0);
            same += one.Act == two.Act && MathF.Abs(one.Moment - two.Moment) < 0.02f ? 1 : 0;
        }
        Assert.InRange(same, 0, 400);
    }

    private static Habit Make(int seed)
    {
        var random = new Random(seed);
        return new(random.NextSingle, act => act switch
        {
            Act.Walk => new(1.45f, 1.4f),
            Act.Gallop => new(0.47f, 4.6f),
            Act.Leap => new(0.8f, 7.7f),
            _ => new(2.3f),
        });
    }
}

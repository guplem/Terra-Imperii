using Terra.Play.Hearing;
using Xunit;

namespace Terra.Play.Tests.Hearing;

public sealed class MusicPlanTests
{
    private const double Noon = 12;
    private static readonly string[] Pieces = ["theme", "morning", "work", "evening"];

    private static MusicPlan Plan(int seed = 1) => new(_ => Pieces, new Random(seed).NextDouble);

    /// <summary>The seconds until a piece begins, or null when none does in that time.</summary>
    private static double? Silence(MusicPlan plan, double most = 200, bool isUnderCall = false)
    {
        for (var seconds = 0.0; seconds < most; seconds += 0.1)
        {
            if (plan.Update(0.1, Noon, isUnderCall) == MusicStep.Begin)
            {
                return seconds;
            }
        }
        return null;
    }

    // In a city of Rome, with a long rest that has just begun.
    private static MusicPlan InLongRest(int seed = 1)
    {
        var plan = Plan(seed);
        plan.Enter("roman", isMenu: false, isPlaying: false);
        Silence(plan);
        plan.EndPiece();
        Silence(plan);
        plan.EndPiece();
        return plan;
    }

    [Fact]
    public void A_piece_loads_some_seconds_before_it_begins()
    {
        var plan = InLongRest();
        var steps = Enumerable.Range(0, 2000).Select(_ => plan.Update(0.1, Noon, false)).ToList();
        Assert.InRange(steps.IndexOf(MusicStep.Begin) - steps.IndexOf(MusicStep.Load), 30, 50);
        Assert.Single(steps, MusicStep.Load);
        Assert.Single(steps, MusicStep.Begin);
    }

    [Fact]
    public void A_new_piece_waits_for_the_end_of_a_call()
    {
        var plan = InLongRest();
        Assert.Null(Silence(plan, isUnderCall: true));
        Assert.InRange(Silence(plan)!.Value, 0, 2);
    }

    [Fact]
    public void Who_wants_to_hear_the_music_does_not_wait_for_the_rest_or_a_call()
    {
        var plan = InLongRest();
        plan.EndRest();
        Assert.InRange(Silence(plan, isUnderCall: true)!.Value, 0, 1);
    }

    [Fact]
    public void The_wish_to_hear_changes_nothing_while_a_piece_plays()
    {
        var plan = Plan();
        plan.Enter("roman", isMenu: true, isPlaying: false);
        Silence(plan);
        plan.EndRest();
        Assert.Null(Silence(plan));
        plan.EndPiece();
        Assert.InRange(Silence(plan)!.Value, 9, 21);
    }

    [Fact]
    public void The_same_people_keep_their_silence_in_the_next_city()
    {
        var plan = InLongRest();
        Assert.False(plan.Enter("roman", isMenu: false, isPlaying: false));
        Assert.InRange(Silence(plan)!.Value, 119, 181);
    }

    [Fact]
    public void The_start_menu_ends_a_rest_with_the_theme()
    {
        var isThemeHeard = false;
        for (var seed = 0; seed < 50; seed++)
        {
            var plan = InLongRest(seed);
            var last = plan.Piece;
            plan.Enter("roman", isMenu: true, isPlaying: false);
            Assert.InRange(Silence(plan)!.Value, 0, 2);
            Assert.True(plan.Piece == "theme" || last == "theme");
            isThemeHeard |= plan.Piece == "theme";
        }
        Assert.True(isThemeHeard);
    }

    [Fact]
    public void The_menu_plays_the_theme_also_when_it_was_only_ready_to_begin()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var plan = InLongRest(seed);
            var last = plan.Piece;
            while (plan.Update(0.1, Noon, false) != MusicStep.Load)
            {
            }
            plan.Enter("roman", isMenu: true, isPlaying: false);
            Silence(plan);
            Assert.True(plan.Piece == "theme" || last == "theme");
        }
    }

    [Fact]
    public void A_menu_that_opens_again_as_a_menu_keeps_its_silence()
    {
        var plan = InLongRest();
        plan.Enter("roman", isMenu: true, isPlaying: false);
        Silence(plan);
        plan.EndPiece();
        plan.Enter("roman", isMenu: true, isPlaying: false);
        Assert.InRange(Silence(plan)!.Value, 9, 181);
    }

    [Fact]
    public void A_city_that_opens_before_the_theme_begins_does_not_play_it()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var plan = Plan(seed);
            plan.Enter("roman", isMenu: true, isPlaying: false);
            plan.Update(0.1, Noon, false);
            plan.Enter("roman", isMenu: false, isPlaying: false);
            Silence(plan);
            Assert.NotEqual("theme", plan.Piece);
        }
    }

    [Fact]
    public void A_piece_goes_on_for_the_same_people_and_fades_for_another_one()
    {
        var plan = Plan();
        plan.Enter("roman", isMenu: false, isPlaying: false);
        Silence(plan);
        Assert.False(plan.Enter("roman", isMenu: true, isPlaying: true));
        Assert.Null(Silence(plan));
        Assert.True(plan.Enter("egyptian", isMenu: false, isPlaying: true));
        Assert.Null(Silence(plan));
        plan.EndFade();
        Assert.InRange(Silence(plan)!.Value, 1, 3);
        Assert.Equal("egyptian", plan.People);
        Assert.NotEqual("theme", plan.Piece);
    }

    [Fact]
    public void A_piece_that_ends_while_the_next_city_loads_does_not_add_a_long_rest()
    {
        // The player tells the end of the piece only after the new city or the menu is there.
        var plan = Plan();
        plan.Enter("roman", isMenu: false, isPlaying: false);
        Silence(plan);
        plan.EndPiece();
        Silence(plan);
        plan.Enter("egyptian", isMenu: false, isPlaying: false);
        plan.EndPiece();
        Assert.InRange(Silence(plan)!.Value, 0, 2);
    }
}

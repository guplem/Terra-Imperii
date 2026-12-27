using Terra.Play.Gaze;
using Xunit;

namespace Terra.Play.Tests.Gaze;

/// <summary>People look at each other, and nobody stares.</summary>
public sealed class AttentionTests
{
    private const float Picture = 1 / 30f;
    private static readonly Somebody Passer = new(7, Interest.Passer, 3, 0.2f);
    private static readonly Somebody Talker = new(8, Interest.Talker, 2, -0.3f);
    private static readonly Somebody Player = new(9, Interest.Player, 4, 0);

    [Fact]
    public void Two_walkers_who_meet_look_at_each_other_before_they_pass()
    {
        // They come nearer by 4.6 metres in a second, one metre beside each other.
        for (var pair = 0; pair < 40; pair++)
        {
            var (one, two) = (Rested(pair / 40f), Rested((pair * 7 % 40) / 40f));
            var (both, widest) = (0, 0f);
            for (var metres = 12f; metres > -3; metres -= 4.6f * Picture)
            {
                var side = MathF.Atan2(1, metres);
                var far = MathF.Sqrt((metres * metres) + 1);
                var (first, second) = (one.Target, two.Target);
                one.Follow([new(2, Interest.Passer, far, side, second == 1)], Picture);
                two.Follow([new(1, Interest.Passer, far, side, first == 2)], Picture);
                both += one.Target == 2 && two.Target == 1 ? 1 : 0;
                widest = one.Target == 2 ? side : widest;
            }
            Assert.InRange(both * Picture, 1.2f, 1.5f);
            Assert.InRange(widest, 1.9f, 2.1f); // the head follows the other one to the side
            Assert.Equal((0, 0), (one.Target, two.Target));
        }
    }

    [Theory]
    [InlineData(Interest.Passer, 2.45f)]
    [InlineData(Interest.Talker, 4.7f)]
    [InlineData(Interest.Player, 3.3f)]
    public void Nobody_stares(Interest interest, float longest)
    {
        foreach (var chance in new[] { 0, 0.3f, 0.8f, 0.999f })
        {
            var looks = LooksOf(new(chance), [new(7, interest, 2, 0)], 120);
            Assert.NotEmpty(looks);
            Assert.All(looks, seconds => Assert.InRange(seconds, 0.8f, longest));
        }
    }

    [Fact]
    public void Somebody_who_stays_near_gets_no_look_after_look()
    {
        var looks = LooksOf(new(0.4f), [Passer], 60);
        Assert.InRange(looks.Count, 2, 4);
    }

    [Fact]
    public void People_who_talk_look_at_each_other_most_of_the_time() =>
        Assert.InRange(LooksOf(new(0.4f), [Talker], 120).Sum(), 70, 105);

    [Fact]
    public void The_player_wins_over_a_talk_and_a_talk_over_a_passer()
    {
        Assert.Equal(Player.Id, FirstOf(Passer, Talker, Player));
        Assert.Equal(Talker.Id, FirstOf(Talker, Passer));
        Assert.Equal(3, FirstOf(Passer, Passer with { Id = 3, Metres = 1 }));
    }

    [Fact]
    public void Nobody_looks_behind_or_far_away()
    {
        Assert.Equal(0, FirstOf(Passer with { Side = 1.6f }));
        Assert.Equal(0, FirstOf(Passer with { Side = -2.8f }));
        Assert.Equal(0, FirstOf(Passer with { Metres = 9 }));
    }

    [Fact]
    public void A_look_ends_when_the_other_one_is_gone_or_behind()
    {
        foreach (Somebody[] later in (Somebody[][])[[], [Passer with { Side = 2.15f }], [Passer with { Metres = 12 }]])
        {
            var person = Rested(0.5f);
            person.Follow([Passer], Picture);
            Assert.Equal(Passer.Id, person.Target);
            person.Follow(later, Picture);
            Assert.Equal(0, person.Target);
        }
    }

    [Fact]
    public void Work_goes_on_with_only_short_looks()
    {
        var busy = LooksOf(new(0.4f), [Talker], 120, true);
        Assert.NotEmpty(busy);
        Assert.All(busy, seconds => Assert.True(seconds < 1.3f));
        Assert.True(busy.Sum() < 40);
    }

    [Fact]
    public void A_person_who_must_stop_forgets_the_look()
    {
        var person = Rested(0.5f);
        person.Follow([Passer], Picture);
        person.Stop();
        Assert.Equal((0, Interest.None), (person.Target, person.Interest));
    }

    private static Attention Rested(float chance)
    {
        var person = new Attention(chance);
        person.Follow([], 5);
        return person;
    }

    private static int FirstOf(params Somebody[] near)
    {
        var person = Rested(0.5f);
        person.Follow(near, Picture);
        return person.Target;
    }

    // The seconds of each look that ended.
    private static List<float> LooksOf(Attention person, Somebody[] near, float seconds, bool isBusy = false)
    {
        var (looks, now) = (new List<float>(), 0f);
        for (var time = 0f; time < seconds; time += Picture)
        {
            person.Follow(near, Picture, isBusy);
            if (person.Target != 0)
            {
                now += Picture;
            }
            else if (now > 0)
            {
                looks.Add(now);
                now = 0;
            }
        }
        return looks;
    }
}

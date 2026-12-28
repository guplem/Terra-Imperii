using System.Numerics;
using Terra.Play.Direct;
using Xunit;

namespace Terra.Play.Tests;

// A camera that follows a person. The pictures of a real computer never come in equal steps.
public sealed class GlideTests
{
    private static readonly float[] Pictures = [1 / 60f, 1 / 33f, 1 / 60f, 1 / 50f, 1 / 24f];

    private readonly Glide _glide = new();
    private Vector2 _target;

    private float Walk(Vector2 speed, float seconds)
    {
        var worst = 0f;
        for (var (i, passed) = (0, 0f); passed < seconds; i++)
        {
            var step = Pictures[i % Pictures.Length];
            passed += step;
            _target += speed * step;
            worst = MathF.Max(worst, Vector2.Distance(_glide.Follow(_target, step), _target));
        }
        return worst;
    }

    [Theory]
    [InlineData(1.4f)]
    [InlineData(5.6f)]
    [InlineData(12)]
    public void A_person_who_walks_is_in_the_middle_at_each_speed(float speed)
    {
        _glide.Begin(_target, _target);
        Walk(new(speed, 0), 2);
        Assert.InRange(Walk(new(speed, 0), 3), 0, 0.01f);
    }

    [Fact]
    public void The_camera_starts_softly_and_stays_near()
    {
        _glide.Begin(_target, _target);
        Assert.InRange(Walk(new(5.6f, 0), 2), 0.05f, 0.4f);
        Assert.InRange(Walk(Vector2.Zero, 2), 0.05f, 0.4f);
        Assert.InRange(Walk(Vector2.Zero, 1), 0, 0.01f);
    }

    // The rules move people ten times in a second, so at the highest speed somebody turns in one step.
    [Fact]
    public void Who_runs_and_turns_around_at_the_highest_speed_stays_in_the_middle()
    {
        _glide.Begin(_target, _target);
        Walk(new(8.8f, 0), 2);
        Assert.InRange(Walk(new(-8.8f, 0), 2), 0.05f, 0.5f);
    }

    [Fact]
    public void A_far_start_comes_near_without_a_step_over_it()
    {
        _glide.Begin(new(-100, 0), _target);
        var last = -100f;
        for (var i = 0; i < 60; i++)
        {
            var now = _glide.Follow(_target, 1 / 60f).X;
            Assert.InRange(now, last, 0);
            last = now;
        }
        Assert.InRange(last, -0.1f, 0);
    }

    [Fact]
    public void A_target_that_jumps_does_not_throw_the_camera()
    {
        _glide.Begin(_target, _target);
        Walk(new(1.4f, 0), 1);
        // One of a group died, so the middle of the group is at another place.
        _target += new Vector2(0, 20);
        _glide.Move(_target);
        var before = _glide.Shown;
        var after = _glide.Follow(_target, 1 / 60f);
        Assert.InRange(after.Y, before.Y, 5);
        for (var i = 0; i < 60; i++)
        {
            Assert.InRange(_glide.Follow(_target, 1 / 60f).Y, 0, 20.01f);
        }
        Assert.InRange(Vector2.Distance(_glide.Shown, _target), 0, 0.02f);
    }

    [Fact]
    public void A_picture_with_no_time_changes_nothing()
    {
        _glide.Begin(new(1, 1), _target);
        Assert.Equal(new(1, 1), _glide.Follow(_target, 0));
    }
}

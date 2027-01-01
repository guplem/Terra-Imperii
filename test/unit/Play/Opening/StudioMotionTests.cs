using Terra.Play.Opening;
using Xunit;

namespace Terra.Play.Tests.Opening;

/// <summary>The logo of the studio plays its melody: each part arrives on its own note, and nothing jumps.</summary>
public sealed class StudioMotionTests
{
    private static readonly StudioLogo Logo = StudioLogo.Load();
    private static readonly StudioMotion Motion = new(Logo);

    [Fact]
    public void Each_part_arrives_exactly_on_its_note()
    {
        for (var i = 0; i < Logo.Times.Pieces.Length; i++)
        {
            var note = Logo.Times.Pieces[i];
            Assert.Equal(new Placed(1, 1), Motion.Piece(i, note));
            Assert.True(Motion.Piece(i, note - 0.05).Scale < 0.95);
        }
        var letters = StudioMotion.Syllables.SelectMany((count, syllable) => Enumerable.Repeat(syllable, count)).ToList();
        Assert.Equal(Logo.Name.Length, letters.Count);

        // The last letter of a syllable carries the note. The others come a moment before it.
        var last = 0;
        for (var i = 0; i < StudioMotion.Syllables.Length; i++)
        {
            last += StudioMotion.Syllables[i];
            Assert.Equal(0, Motion.Drop(last - 1, Logo.Times.Name[i]), 6);
            Assert.True(Motion.Drop(last - 1, Logo.Times.Name[i] - 0.05) > 20);
        }
        Assert.Equal(new Placed(1, 1), Motion.Small(Logo.Studios.Length - 1, Logo.Times.End[^1]));
    }

    [Fact]
    public void The_eye_opens_on_the_first_note_and_blinks_between_the_two_clicks()
    {
        Assert.Equal(0, Motion.Lid(0).Open);
        Assert.Equal(1, Motion.Lid(Logo.Times.Eye).Open, 6);
        Assert.Equal(0.05, Motion.Lid(Logo.Times.Blink[0]).Open, 2);
        Assert.Equal(1, Motion.Lid(Logo.Times.Blink[1]).Open, 2);
    }

    [Fact]
    public void All_of_it_rests_at_the_end()
    {
        var end = Motion.Seconds - StudioMotion.Fade;
        Assert.All(Enumerable.Range(0, 5), i => Assert.Equal(1, Motion.Piece(i, end).Scale, 3));
        Assert.All(Enumerable.Range(0, Logo.Name.Length), i => Assert.InRange(Motion.Drop(i, end), -0.1, 0.1));
        Assert.All(Enumerable.Range(0, Logo.Studios.Length), i => Assert.Equal(1, Motion.Small(i, end).Scale, 3));
        Assert.Equal(1, Motion.Beat(end), 3);
        Assert.Equal((Logo.Box[0] + Logo.Box[2]) / 2, Motion.Camera(end).X, 6);
    }

    [Fact]
    public void Nothing_jumps_from_one_picture_to_the_next()
    {
        const double step = 1 / 240.0;
        for (var t = step; t < Motion.Seconds; t += step)
        {
            var (now, before) = (Motion.Camera(t), Motion.Camera(t - step));
            Assert.InRange(Math.Abs(now.Zoom - before.Zoom), 0, 0.01);
            Assert.InRange(Math.Abs(now.X - before.X), 0, 40);
            Assert.InRange(Math.Abs(Motion.Beat(t) - Motion.Beat(t - step)), 0, 0.01);
            Assert.InRange(Math.Abs(Motion.Lid(t).Open - Motion.Lid(t - step).Open), 0, 0.15);
            for (var i = 0; i < 5; i++)
            {
                Assert.InRange(Math.Abs(Motion.Piece(i, t).Scale - Motion.Piece(i, t - step).Scale), 0, 0.03);
            }
        }
    }

    [Fact]
    public void A_letter_that_rises_shows_only_what_is_over_its_line()
    {
        var shape = new[] { new System.Numerics.Vector2(0, 0), new(10, 0), new(0, 10) };
        Assert.Equal(shape, StudioMotion.Above(shape, 20));
        Assert.Empty(StudioMotion.Above(shape, -1));
        var cut = StudioMotion.Above(shape, 5);
        Assert.All(cut, point => Assert.True(point.Y <= 5));
        Assert.Equal(37.5, Area(cut), 3);
        Assert.Equal(12.5, Area(StudioMotion.Above([new(0, 0), new(10, 10), new(0, 10)], 5)), 3);
    }

    private static double Area(System.Numerics.Vector2[] triangles)
    {
        var sum = 0.0;
        for (var i = 0; i < triangles.Length; i += 3)
        {
            var (a, b) = (triangles[i + 1] - triangles[i], triangles[i + 2] - triangles[i]);
            sum += Math.Abs((a.X * b.Y) - (a.Y * b.X)) / 2;
        }
        return sum;
    }
}

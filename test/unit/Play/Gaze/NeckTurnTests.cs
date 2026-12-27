using System.Numerics;
using Terra.Play.Gaze;
using Xunit;

namespace Terra.Play.Tests.Gaze;

/// <summary>A head turns softly, never too far, and it does not break the pose of the animation.</summary>
public sealed class NeckTurnTests
{
    private const float Exact = 0.002f;
    private static readonly Quaternion Chest = Quaternion.CreateFromYawPitchRoll(0.1f, 0.2f, 0.05f);
    private static readonly Quaternion Neck = Quaternion.CreateFromYawPitchRoll(0.05f, -0.1f, 0);
    private static readonly Quaternion Head = Quaternion.CreateFromYawPitchRoll(-0.1f, 0.05f, 0.08f);

    [Fact]
    public void Without_a_look_the_pose_stays_as_it_is()
    {
        var (neck, head) = new NeckTurn().Turned(Chest, Neck, Head);
        Assert.Equal(1, MathF.Abs(Quaternion.Dot(neck, Neck)), 4);
        Assert.Equal(1, MathF.Abs(Quaternion.Dot(head, Head)), 4);
    }

    [Theory]
    [InlineData(0.7f, 0.2f)]
    [InlineData(-0.9f, -0.4f)]
    public void The_head_and_the_eyes_arrive_together_at_the_look(float side, float height)
    {
        var before = NeckTurn.LookOf(Chest * Neck * Head);
        var turn = new NeckTurn();
        turn.Follow(new Vector2(side, height) - before, 0.25f);
        for (var i = 0; i < 40; i++)
        {
            turn.Follow(new Vector2(side, height) - before, 0.05f);
        }
        var (neck, head) = turn.Turned(Chest, Neck, Head);
        var look = NeckTurn.LookOf(Chest * neck * head);
        Assert.InRange(look.X + turn.Eyes.X, side - Exact, side + Exact);
        Assert.InRange(look.Y + turn.Eyes.Y, height - Exact, height + Exact);
        Assert.True(MathF.Abs(look.X) < MathF.Abs(side));
    }

    // At 30 pictures in a second, also with pictures that are late.
    [Theory]
    [InlineData(1 / 30f, 0, 2.8f, 50)]
    [InlineData(1 / 60f, 0, 2.8f, 50)]
    [InlineData(1 / 30f, NeckTurn.MostSide, 5.5f, 100)]
    [InlineData(1 / 60f, NeckTurn.MostSide, 5.5f, 100)]
    public void The_head_never_jumps(float picture, float from, float fastest, float push)
    {
        var turn = new NeckTurn();
        var (last, lastWay) = (0f, 0f);
        for (var i = 0; i < 4 / picture; i++)
        {
            // From the front, or from one person at the far left, to another one at the far right.
            turn.Follow(new(i * picture < 2 ? from : -NeckTurn.MostSide, 0), picture);
            var way = (turn.Head.X - last) / picture;
            Assert.InRange(MathF.Abs(way), 0, fastest); // radians in a second
            Assert.InRange(MathF.Abs(way - lastWay), 0, push * picture);
            (last, lastWay) = (turn.Head.X, way);
        }
    }

    [Fact]
    public void The_eyes_go_first()
    {
        var turn = new NeckTurn();
        turn.Follow(new(0.8f, 0), 0.1f);
        Assert.True(turn.Eyes.X > turn.Head.X * 1.9f);
        Assert.True(turn.Eyes.X <= NeckTurn.MostEyes);
    }

    [Fact]
    public void The_way_is_the_same_with_few_and_with_many_pictures()
    {
        var (few, many) = (new NeckTurn(), new NeckTurn());
        for (var i = 0; i < 4; i++)
        {
            few.Follow(new(0.8f, 0.1f), 0.1f);
        }
        for (var i = 0; i < 40; i++)
        {
            many.Follow(new(0.8f, 0.1f), 0.01f);
        }
        Assert.Equal(few.Head.X, many.Head.X, 3);
        Assert.Equal(few.Eyes.X, many.Eyes.X, 1);
    }

    [Fact]
    public void A_neck_has_a_limit()
    {
        Assert.Equal(NeckTurn.MostSide, NeckTurn.To(new(5, 0, -1), Vector2.Zero, 0).X, 3);
        Assert.Equal(NeckTurn.MostHeight, NeckTurn.To(new(0, 5, 1), Vector2.Zero, 0).Y, 3);

        // A person who bends down over the work cannot look as far up.
        Assert.Equal(NeckTurn.MostHeight - 0.7f, NeckTurn.To(new(0, 5, 1), Vector2.Zero, -0.7f).Y, 3);
    }

    [Fact]
    public void Out_of_the_picture_the_head_goes_back_at_once()
    {
        var turn = new NeckTurn();
        turn.Follow(new(0.8f, 0), 0.5f);
        turn.Rest();
        Assert.Equal((Vector2.Zero, Vector2.Zero), (turn.Head, turn.Eyes));
    }
}

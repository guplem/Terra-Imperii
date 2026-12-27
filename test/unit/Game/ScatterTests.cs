using Godot;
using Terra.Game.Land;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>The room of many copies: too small and they go away at the edge of the screen, too large and they cost time.</summary>
public sealed class ScatterTests
{
    private static readonly Aabb Tree = new(new(-3, -0.5f, -3), new(6, 9.5f, 6));

    [Fact]
    public void Each_copy_is_in_the_room_with_its_turn()
    {
        Copy[] copies = [new(new(5, 1, 5), 0.4f, Vector3.One, Colors.White), new(new(40, 3, 20), 2, new(1.5f, 1.2f, 1.5f), Colors.White)];
        var room = Scatter.Around(copies, Tree);
        foreach (var copy in copies)
        {
            for (var turn = 0; turn < 16; turn++)
            {
                var side = new Vector3(3, 0, 0).Rotated(Vector3.Up, copy.Turn + (turn * Mathf.Tau / 16)) * copy.Size.X;
                Assert.True(room.HasPoint(copy.Place + side));
                Assert.True(room.HasPoint(copy.Place + side + (Vector3.Up * 8.99f * copy.Size.Y)));
            }
        }
    }

    [Fact]
    public void A_large_copy_does_not_give_more_room_to_a_small_one()
    {
        var small = new Copy(new(0, 0, 0), 0, Vector3.One * 0.5f, Colors.White);
        var alone = Scatter.Around([small], Tree);
        var both = Scatter.Around([small, new(new(50, 0, 50), 0, Vector3.One, Colors.White)], Tree);
        Assert.Equal(alone.Position.X, both.Position.X);
        Assert.Equal(alone.Position.Z, both.Position.Z);
    }
}

using System.Numerics;
using Terra.Play.Details;
using Xunit;

namespace Terra.Play.Tests;

public sealed class SeenCopyTests
{
    private const float Around = 2;
    private const float Farthest = 200;

    // The picture is the space between x = -10 and x = 10. The planes look out of it.
    private static readonly Vector4[] Walls = [new(1, 0, 0, 10), new(-1, 0, 0, 10)];
    private static readonly ViewSpace AtNoon = new(Walls, [], Vector3.UnitY);

    private static SeenCopies At(params float[] places) => new([.. places.Select(place => new Vector3(place, 0, 0))], [.. places.Select(_ => new Vector2(Around, Around))]);

    private static ViewSpace Moved(float x) => new([new(1, 0, 0, 10 + x), new(-1, 0, 0, 10 - x)], [], Vector3.UnitY);

    private static bool Look(SeenCopies copies, ViewSpace space) => copies.Follow(space.Picture, new(0, 0, 0), Farthest);

    private static bool[] Seen(SeenCopies copies, int count) => [.. Enumerable.Range(0, count).Select(copy => copies[copy])];

    [Fact]
    public void OnlyTheCopiesInThePictureCount()
    {
        var copies = At(0, 11, 60, -60);

        Assert.True(Look(copies, AtNoon));

        Assert.Equal([true, true, false, false], Seen(copies, 4));
    }

    [Fact]
    public void ACopyIsThereBeforeItsFirstLeafIsInThePicture()
    {
        var copies = At(0, 60);
        Look(copies, AtNoon);

        for (var x = 0f; x < 60; x += 0.5f)
        {
            Look(copies, Moved(x));
            Assert.True(copies[1] || 60 - Around >= 10 + x);
        }
    }

    [Fact]
    public void ASmallMoveOfTheCameraChangesNothing()
    {
        var copies = At(0, 11, 19, 60);
        Look(copies, AtNoon);

        for (var i = 0; i < 20; i++)
        {
            Assert.False(Look(copies, Moved(i % 2)));
        }
    }

    [Fact]
    public void AGroupOutsideThePictureShowsNothing()
    {
        var copies = At(0, 5);
        Look(copies, AtNoon);

        Assert.True(Look(copies, Moved(100)));
        Assert.Equal([false, false], Seen(copies, 2));
        Assert.False(Look(copies, Moved(105)));

        Assert.True(copies.IsNone);

        Assert.True(Look(copies, AtNoon));
        Assert.False(copies.IsNone);
        Assert.Equal([true, true], Seen(copies, 2));
    }

    [Fact]
    public void AFarGroupStaysWhole()
    {
        // A far copy is cheap, and a camera that turns goes over many of them.
        var copies = At(0, 60);

        copies.Follow(AtNoon.Picture, new(0, 0, 500), Farthest);

        Assert.Equal([true, true], Seen(copies, 2));
    }

    [Fact]
    public void AThingOutsideThePictureCanThrowItsShadowIntoIt()
    {
        var evening = new ViewSpace(Walls, [], Vector3.Normalize(new(1, 0.3f, 0)));

        var (toTheSun, away) = (At(60, 70), At(-60, -70));
        toTheSun.Follow(evening.Shadows, Vector3.Zero, Farthest);
        away.Follow(evening.Shadows, Vector3.Zero, Farthest);

        Assert.True(toTheSun[0]);
        Assert.False(away[0]);
    }

    [Theory]
    [InlineData(25, true)] // Its shadow reaches the ground at 5.
    [InlineData(45, false)] // Its shadow ends at 25, beside the picture.
    [InlineData(-25, false)] // Its shadow goes away from the picture.
    public void AShadowCountsOnlyWhenItReachesTheGroundInThePicture(float x, bool isSeen)
    {
        var ground = new Vector4(0, -1, 0, 0);
        var space = new ViewSpace(Walls, [ground], Vector3.Normalize(new(1, 1, 0)));
        var copies = new SeenCopies([new(x, 20, 0), new(0, 0, 0)], [Vector2.One, Vector2.One]);

        copies.Follow(space.Shadows, Vector3.Zero, Farthest);

        Assert.Equal(isSeen, copies[0]);
        Assert.True(copies[1]);
    }

    [Fact]
    public void AFarThingWithAShadowStaysInThePicture()
    {
        // No shadow is visible beyond z = 50, but the rock itself is.
        var space = new ViewSpace(Walls, [new Vector4(0, 0, 1, 50)], Vector3.UnitY);
        var (rock, shadow) = (new SeenCopies([new(0, 0, 100)], [Vector2.One]), new SeenCopies([new(0, 0, 100)], [Vector2.One]));

        rock.Follow(space.Both, Vector3.Zero, Farthest);
        shadow.Follow(space.Shadows, Vector3.Zero, Farthest);

        Assert.True(rock[0]);
        Assert.False(shadow[0]);
    }

    [Fact]
    public void AHighTreeBesideThePictureIsNotInIt()
    {
        // It is 20 m high, but its leaves end 3 m from its middle.
        var tree = new SeenCopies([new(18, 0, 0), new(0, 0, 0)], [new(3, 10), new(3, 10)]);

        Look(tree, AtNoon);

        Assert.Equal([false, true], Seen(tree, 2));
    }

    [Fact]
    public void ASmallCopyDoesNotCountAsLargeAsItsNeighbor()
    {
        var copies = new SeenCopies([new(17, 0, 0), new(-17, 0, 0), new(0, 0, 0)], [new(1, 1), new(6, 6), new(1, 1)]);

        Look(copies, AtNoon);

        Assert.Equal([false, true, true], Seen(copies, 3));
    }
}

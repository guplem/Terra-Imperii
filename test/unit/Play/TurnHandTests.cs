using System.Numerics;
using Terra.Play.Build;
using Xunit;

namespace Terra.Play.Tests;

public sealed class TurnHandTests
{
    private static readonly Vector2 Middle = new(40, 40);

    [Fact]
    public void A_tap_turns_by_an_eighth_and_two_are_a_quarter()
    {
        var hand = new TurnHand();
        hand.Press(TurnHand.Tap);
        Assert.Equal(45, hand.Degrees);
        hand.Follow(0.1f, Middle, Middle, []);
        hand.LetGo(Middle, Middle);
        hand.Press(TurnHand.Tap);
        Assert.Equal(90, hand.Degrees);
        hand.Turn(-TurnHand.Tap);
        hand.Turn(-TurnHand.Tap);
        hand.Turn(-TurnHand.Tap);
        Assert.Equal(315, hand.Degrees);
        hand.Degrees = 77;
        hand.Turn(TurnHand.Tap);
        Assert.Equal(90, hand.Degrees);
        hand.Degrees = 77;
        hand.Turn(-TurnHand.Tap);
        Assert.Equal(45, hand.Degrees);
        hand.Turn(90);
        Assert.Equal(90, hand.Degrees);
    }

    [Theory]
    [InlineData(0, 5, 0)]
    [InlineData(-5, 0, 90)]
    [InlineData(0, -5, 180)]
    [InlineData(5, 0, 270)]
    [InlineData(-2.5f, 4.33f, 30)]
    [InlineData(5, 0.2f, 270)]
    public void While_the_key_is_down_the_front_looks_to_the_pointer(float east, float south, int degrees)
    {
        var hand = new TurnHand();
        hand.Press(TurnHand.Tap);
        hand.Follow(0.1f, Middle + new Vector2(east, south), Middle, []);
        Assert.Equal(45, hand.Degrees);
        Assert.False(hand.IsHolding);
        hand.Follow(0.15f, Middle + new Vector2(east, south), Middle, []);
        Assert.True(hand.IsHolding);
        Assert.Equal(degrees, hand.Degrees);

        // Over its middle, the pointer says no direction.
        hand.Follow(0.1f, Middle + new Vector2(0.3f, -0.3f), Middle, []);
        Assert.Equal(degrees, hand.Degrees);
    }

    [Fact]
    public void A_hold_takes_the_turn_of_the_tap_back()
    {
        var hand = new TurnHand { Degrees = 30 };
        hand.Press(TurnHand.Tap);
        Assert.Equal(45, hand.Degrees);
        hand.Follow(1, Middle, Middle, []);
        Assert.Equal(30, hand.Degrees);
    }

    [Fact]
    public void Near_the_angle_of_a_house_the_front_goes_to_it()
    {
        var hand = new TurnHand();
        hand.Press(TurnHand.Tap);
        hand.Follow(1, Middle + new Vector2(-2.5f, 4.33f), Middle, [122]);
        Assert.Equal(32, hand.Degrees);
        hand.Follow(1, Middle + new Vector2(-2.5f, 4.33f), Middle, [40]);
        Assert.Equal(30, hand.Degrees);
    }

    [Fact]
    public void After_a_hold_the_building_waits_for_the_pointer_and_comes_back_softly()
    {
        var hand = new TurnHand();
        hand.Press(TurnHand.Tap);
        var pointer = Middle + new Vector2(0, 6);
        hand.Follow(1, pointer, Middle, []);
        hand.LetGo(pointer, Middle);
        Assert.Equal(Middle, hand.PlaceFor(pointer));
        Assert.Equal(Middle, hand.PlaceFor(pointer));
        var place = hand.PlaceFor(pointer + new Vector2(2, 0));
        Assert.Equal(new Vector2(42, 42), place);
        Assert.Equal(new Vector2(50, 46), hand.PlaceFor(new(50, 46)));
        Assert.Equal(new Vector2(30, 30), hand.PlaceFor(new(30, 30)));
    }
}

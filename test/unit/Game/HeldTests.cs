using Terra.Game.People;
using Terra.Game.Play;
using Terra.Play.Fights;
using Xunit;
using Spin = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.Tests;

public sealed class HeldTests
{
    [Fact]
    public void Each_movement_of_a_fight_has_the_animation_of_the_same_name() =>
        Assert.All(Enum.GetValues<FightMove>(), move => Assert.Equal($"{move}", $"{Held.MotionOf(move)}"));

    // The shield is 52 cm high over the hand and under it, and 33.5 cm wide to each side.
    [Theory]
    [InlineData(1.0f, 0.3f)]
    [InlineData(0.4f, 0.3f)]
    [InlineData(0.4f, -0.3f)]
    [InlineData(0.4f, 2.0f)]
    [InlineData(0.4f, -2.0f)]
    public void A_shield_rolls_in_the_hand_and_not_into_the_ground(float high, float roll)
    {
        // The model lies on its back. A quarter of a turn makes it stand.
        var way = Spin.CreateFromAxisAngle(Vector3.UnitX, roll - (MathF.PI / 2));
        var held = Gear.OverTheGround(high, way, 1);
        Assert.Equal(high > 0.9f, held == way);
        var lowest = new[] { -0.335f, 0.335f }.SelectMany(_ => new[] { -0.52f, 0.52f }, (x, y) => Vector3.Transform(new Vector3(0, x, y), held).Y).Min();
        Assert.InRange(high + lowest, 0, 1);
    }

    // A wound brings the hand up, and the player would see only the own shield.
    [Theory]
    [InlineData(1.0f, 0f)]
    [InlineData(1.4f, 0.3f)]
    [InlineData(1.4f, -1.2f)]
    public void The_own_shield_stays_below_the_middle_of_the_view(float hand, float roll)
    {
        var way = Spin.CreateFromAxisAngle(Vector3.UnitX, roll - (MathF.PI / 2));
        var top = new[] { -0.335f, 0.335f }.SelectMany(_ => new[] { -0.52f, 0.52f }, (x, y) => Vector3.Transform(new Vector3(0, x, y), way).Y).Max();
        Assert.InRange(hand + top + Gear.BelowTheEyes(hand, way), 1.38f, 1.46f);
    }

    // The player must see the arm and the weapon of the enemy, to know when to block. In the stance, the hand of the
    // enemy is 1.18 m before the eyes, 1.02 m high and 0.29 m to the left, and the blade goes up from there.
    [Fact]
    public void The_own_shield_leaves_the_weapon_of_the_enemy_free_until_it_goes_up()
    {
        const float hand = 0.98f;
        var way = Spin.CreateFromAxisAngle(Vector3.UnitX, -(MathF.PI / 2));
        var top = hand + 0.11f + Gear.ShieldBeforeEyes(0, 0).Y + 0.52f;
        const float sight = 1.58f - ((1.58f - 1.06f) * (0.65f / 1.18f));
        Assert.InRange(top, sight - 0.1f, sight + 0.03f);
        Assert.Equal(Vector3.Zero, Gear.ShieldBeforeEyes(1, 0));
        Assert.Equal(Vector3.Zero, Gear.ShieldBeforeEyes(0, 1));
        Assert.True(Gear.ShieldBeforeEyes(0.5f, 0).Y < 0);
        Assert.InRange(hand + 0.52f + Gear.BelowTheEyes(hand, way), 1.38f, 1.46f);
    }

    // Two enemies with shields stand 1.4 m apart, and the front of the other shield is 0.48 m before its body. A wound
    // turns the own shield and pushes it to the front.
    [Theory]
    [InlineData(0.55f, 0f)]
    [InlineData(0.80f, 0.6f)]
    [InlineData(0.80f, -1.2f)]
    public void The_own_shield_never_reaches_the_shield_of_the_enemy(float hand, float turned)
    {
        // The front of the model goes to the front of the body, and then the shield turns to the side.
        var way = Spin.CreateFromAxisAngle(Vector3.UnitY, turned - (MathF.PI / 2));
        var front = new[] { -0.335f, 0.335f }.SelectMany(_ => new[] { -0.52f, 0.52f }, (x, y) => Vector3.Transform(new Vector3(0.092f, x, y), way).Z).Max();
        Assert.InRange(hand + front + Gear.BeforeTheEnemy(hand, way), 0.6f, 0.8f);
    }
}

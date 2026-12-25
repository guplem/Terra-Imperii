using System.Numerics;
using Terra.Play.Life;
using Terra.Play.Pets;
using Xunit;
using static Terra.Play.Tests.Pets.PetGame;

namespace Terra.Play.Tests.Pets;

/// <summary>How a pet behaves with the people around it.</summary>
public class PetMannersTests
{
    // A carrier who comes from the front, from the side or slowly before the dog. The body of a person needs 0.3 m.
    [Theory]
    [InlineData(60, 23, -1.4f, 0)]
    [InlineData(45, 31, 0, -1.3f)]
    [InlineData(45, 15, 0, 1.3f)]
    [InlineData(38, 23, 0.3f, 0)]
    public void A_dog_that_goes_gives_way_to_people(float x, float z, float speedX, float speedZ)
    {
        var game = new PetGame(PetKind.WatchDog);
        var (friend, other) = (new Vector2(30, 23), new Vector2(x, z));
        game.People[7] = new(7, On(friend), false, false, true, false);
        game.Begin(10);
        var nearest = float.MaxValue;
        for (var i = 0; i < 500; i++)
        {
            (friend, other) = (friend + new Vector2(1.6f * Step, 0), other + (new Vector2(speedX, speedZ) * Step));
            game.People[7] = game.People[7] with { At = On(friend) };
            game.Near.Clear();
            game.Near.AddRange([game.People[7], new(50, On(other), false, false, true, false)]);
            game.Live(10);
            nearest = Math.Min(nearest, Vector2.Distance(game.Body.Flat, other));
        }
        Assert.InRange(nearest, 0.42f, 5);
        Assert.InRange(Vector2.Distance(game.Body.Flat, friend), 0, 5);
    }

    [Fact]
    public void A_dog_that_sits_in_the_way_of_somebody_steps_aside()
    {
        var game = new PetGame(PetKind.WatchDog);
        game.People[7] = new(7, On(new(40, 23)), false, false, false, false);
        game.Begin(10);
        game.Run(10, 8);
        var other = game.Body.Flat + new Vector2(0, 6);
        var nearest = float.MaxValue;
        for (var i = 0; i < 200; i++)
        {
            other -= new Vector2(0, 1.3f * Step);
            game.Near.Clear();
            game.Near.AddRange([game.People[7], new(50, On(other), false, false, true, false)]);
            game.Live(10);
            nearest = Math.Min(nearest, Vector2.Distance(game.Body.Flat, other));
        }
        Assert.InRange(nearest, 0.42f, 5);
    }

    // The search asked each place around, up to 24,000 of them, in one picture.
    [Fact]
    public void A_dog_waits_beside_the_field_where_its_friend_works()
    {
        var game = new PetGame(PetKind.WatchDog) { Field = (new(50, 10), new(70, 40)) };
        game.People[7] = new(7, On(new(40, 23)), false, false, false, false);
        game.Begin(10);
        game.People[8] = new(8, On(new(60, 25)), false, false, false, false);
        game.People.Remove(7);
        for (var i = 0; i < 600; i++)
        {
            var before = game.Asked;
            game.Live(10);
            Assert.InRange(game.Asked - before, 0, 4_000);
        }
        Assert.Equal(8, ((DogMind)game.Mind).Friend);
        Assert.InRange(game.Body.At.X, 47, 50);
        Assert.False(game.Body.Goes);
    }

    [Fact]
    public void A_dog_joins_a_child_that_plays()
    {
        var game = new PetGame(PetKind.HouseDog);
        game.People[7] = new(7, On(new(40, 23)), false, false, false, false);
        game.People[8] = new(8, On(new(50, 23)), false, false, false, false);
        game.Begin(10);
        game.Run(10, 60);
        Assert.Equal(7, ((DogMind)game.Mind).Friend);
        game.People[8] = game.People[8] with { Plays = true };
        game.Run(10, 60);
        Assert.Equal(8, ((DogMind)game.Mind).Friend);
        Assert.InRange(Vector2.Distance(game.Body.Flat, new(50, 23)), 0.5f, 3);
    }

    [Fact]
    public void The_hand_waits_until_the_animal_is_there()
    {
        var game = new PetGame(PetKind.Cat);
        game.Begin(6.5);
        game.Run(6.5, 1);
        var hand = game.Body.Flat + new Vector2(1.5f, 0);
        game.Mind.Answer(hand, 3);
        Assert.False(game.Mind.IsAtHand);
        for (var i = 0; i < 100 && !game.Mind.IsAtHand; i++)
        {
            game.Live(6.5);
        }
        Assert.True(game.Mind.IsAtHand);
        Assert.Equal(PetKinds.Of(PetKind.Cat).Hand, Vector2.Distance(game.Body.Flat, hand), 0.1f);
        game.Run(6.5, 4);
        Assert.False(game.Mind.IsAtHand);
    }
}

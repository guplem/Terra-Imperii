using System.Numerics;
using Terra.Play.Herding;
using Terra.Play.Life;
using Terra.Sim.Core;
using Terra.Sim.Herding;
using Xunit;

namespace Terra.Play.Tests;

public sealed class WildGroupTests
{
    private const float Frame = 1 / 30f;

    private static readonly Position Home = new(60_000, 60_000);

    private static WildHerd Herd(Position to, long until, bool flees) => new(HerdType.Deer, 0b111111, 0b110000, Home, Home, to, 100, until, flees, 0, 0, 0);

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    // Plays the herd with 30 pictures in a second, and gives the longest way of one animal in one picture.
    private static float Play(WildGroup group, WildHerd herd, long from, long to, params Round[] solid)
    {
        var longest = 0f;
        for (var picture = 0; picture < (to - from) * 3; picture++)
        {
            var before = group.Animals.Select(animal => animal.At).ToArray();
            group.Move(herd, from + (picture / 3), picture % 3 / 3f, solid, Frame);
            longest = picture == 0 ? 0 : Math.Max(longest, group.Animals.Take(6).Select((animal, i) => Vector2.Distance(animal.At, before[i])).Max());
        }
        return longest;
    }

    [Theory]
    [InlineData(700, false)]
    [InlineData(155, true)]
    public void Each_animal_comes_to_its_place_in_the_rules_on_its_own_legs(long until, bool flees)
    {
        var group = new WildGroup(HerdType.Deer);
        var herd = Herd(new(110_000, 60_000), until, flees);
        var longest = Play(group, herd, 90, until + 80);
        Assert.InRange(longest, 0.01f, flees ? 0.8f : 0.12f);
        Assert.All(Herds.Numbers(herd), number => Assert.InRange(Vector2.Distance(group.Animals[number].At, Metres(Herds.Spot(herd, number, until + 80))), 0, 3));
    }

    // The hunter aims at the place in the rules, and the player looks at the picture.
    [Fact]
    public void A_calm_herd_stands_where_the_rules_say()
    {
        var group = new WildGroup(HerdType.Rabbits);
        var herd = Herd(Home, 100, false) with { Type = HerdType.Rabbits };
        Play(group, herd, 100, 1_500);
        Assert.All(Herds.Numbers(herd), number => Assert.InRange(Vector2.Distance(group.Animals[number].At, Metres(Herds.Spot(herd, number, 1_500))), 0, 1.6f));
    }

    [Fact]
    public void No_animal_walks_through_a_trunk()
    {
        var group = new WildGroup(HerdType.Deer);
        var herd = Herd(new(90_000, 60_000), 420, false);
        Round[] trunks = [.. Enumerable.Range(0, 9).Select(i => new Round(new(75 + (i % 2), 52 + (i * 2.2f)), 0.4f))];
        group.Move(herd, 90, 0, trunks, Frame);
        for (var tick = 90; tick < 800; tick++)
        {
            group.Move(herd, tick, 0.5f, trunks, 0.1f);
            Assert.All(Herds.Numbers(herd), number => Assert.All(trunks, trunk => Assert.True(Vector2.Distance(group.Animals[number].At, trunk.Middle) > trunk.Radius)));
        }
    }

    [Fact]
    public void A_pause_holds_every_animal()
    {
        var group = new WildGroup(HerdType.Deer);
        var herd = Herd(new(110_000, 60_000), 155, true);
        Play(group, herd, 90, 120);
        var before = group.Animals.Select(animal => animal.At).ToArray();
        group.Move(herd, 120, 0.5f, [], 0);
        Assert.Equal(before, group.Animals.Select(animal => animal.At));
    }
}

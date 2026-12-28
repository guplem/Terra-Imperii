using System.Numerics;
using Terra.Play.Herding;
using Terra.Play.Life;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Herding;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Herding;

/// <summary>The sheep of the picture follow the flock of the rules, and stand in nothing.</summary>
public sealed class HerdTests
{
    private const float Step = 1f / World.TicksPerSecond;

    // The picture turns the plan of the art script: the front is at -y there and at +z here.
    private static Pen PenOf(Building building)
    {
        var middle = new Vector2(building.Middle.X, building.Middle.Z) / 1000;
        var turn = Matrix3x2.CreateRotation(building.Turn * MathF.PI / 2);
        return new(Matrix3x2.CreateScale(1, -1) * turn * Matrix3x2.CreateTranslation(middle), middle, building.Kind.Width * 2, building.Kind.Depth * 2);
    }

    private static Vector2 At(Position place) => new Vector2(place.X, place.Z) / 1000;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void For_a_whole_day_no_sheep_stands_in_a_wall_a_tree_a_field_or_water(int turn)
    {
        var town = new SmallTown(ground: (c, _) => c is 46 or 47 ? Ground.River : Ground.Grass);
        var fold = town.Building(BuildingType.Sheepfold, 26, 26, turn);
        town.World.Set(town.Person(32, 40), new Job(fold.Id, true));
        town.Building(BuildingType.Store, 22, 38);
        town.Farm(38, 38, 30);
        for (var i = 0; i < 40; i++)
        {
            town.Tree(4 + (i * 17 % 38), 4 + (i * 11 % 16));
        }
        town.Until(() => town.World.Has<Flock>(fold), 100);
        town.World.Set(fold, town.World.Get<Flock>(fold) with { ShornIn = 0, Shorn = Flocks.Sheep });

        var (pen, ground, herd) = (PenOf(town.World.Get<Building>(fold)), new UsedGround(), new Herd(Flocks.Sheep, fold.Id));
        ground.Follow(town.World);
        var (inside, farthest, looks) = (0, 0f, 0);
        while (town.World.Now < Clock.NightStart)
        {
            town.Run(1);
            var middle = At(town.World.Get<Flock>(fold).At);
            herd.Move(middle, pen, ground, Step);
            looks += herd.Sheep.Count;
            inside += herd.Sheep.Count(sheep => !(pen.Covers(sheep.At) ? pen.IsFree(sheep.At) : ground.IsOpen(sheep.At.X, sheep.At.Y)));
            farthest = MathF.Max(farthest, herd.Sheep.Max(sheep => Vector2.Distance(sheep.At, middle)));
        }

        // A sheep can pass over the corner of a cell that has a tree in its middle.
        Assert.InRange(inside, 0, looks / 1000);
        Assert.InRange(farthest, 3, 16);
        Assert.True(Flocks.IsHome(town.World, fold));
        Assert.All(herd.Sheep.Select((sheep, i) => Vector2.Distance(sheep.At, pen.Spot(i))), far => Assert.InRange(far, 0, 1.2f));
    }

    [Fact]
    public void Each_sheep_has_its_own_place_to_rest_and_can_stand_there()
    {
        var pen = new Pen(Matrix3x2.Identity, default, 14, 12);
        Assert.Equal(Flocks.Sheep, Pen.Places);
        for (var i = 0; i < Pen.Places; i++)
        {
            Assert.True(pen.IsFree(pen.Spot(i)), $"Place {i}");
            for (var j = 0; j < i; j++)
            {
                Assert.True(Vector2.Distance(pen.Spot(i), pen.Spot(j)) > 1.3f, $"{i} and {j}");
            }
        }
    }

    // The plan of the art script is not exactly in the middle of the site.
    [Fact]
    public void A_loaded_city_has_its_sheep_at_their_places_and_they_stay_there()
    {
        var (herd, pen) = (new Herd(Pen.Places, 4), new Pen(Matrix3x2.CreateTranslation(0.4f, 0.3f), default, 14, 12));
        for (var i = 0; i < 50; i++)
        {
            herd.Move(Vector2.Zero, pen, new UsedGround(), Step);
            Assert.All(herd.Sheep.Select((sheep, number) => Vector2.Distance(sheep.At, pen.Spot(number))), far => Assert.True(far < 0.3f));
        }
    }

    [Fact]
    public void Nobody_moves_in_a_pause()
    {
        var (herd, pen) = (new Herd(12, 3), new Pen(Matrix3x2.Identity, default, 14, 12));
        herd.Move(new(40, 40), pen, new UsedGround(), Step);
        var before = herd.Sheep.Select(sheep => (sheep.At, sheep.Ahead)).ToArray();
        herd.Move(new(43, 40), pen, new UsedGround(), 0);
        Assert.Equal(before, herd.Sheep.Select(sheep => (sheep.At, sheep.Ahead)));
    }

    [Fact]
    public void A_sheep_that_lies_stays_until_it_stands()
    {
        var (herd, pen) = (new Herd(12, 5), new Pen(Matrix3x2.Identity, default, 14, 12));
        herd.Move(new(40, 40), pen, new UsedGround(), Step);
        var sheep = herd.Sheep[2];
        (sheep.MayGo, var at) = (false, sheep.At);
        for (var i = 0; i < 200; i++)
        {
            herd.Move(new(40 + (i * 0.05f), 40), pen, new UsedGround(), Step);
        }
        Assert.Equal(at, sheep.At);
        Assert.True(sheep.Goes);
        sheep.MayGo = true;
        herd.Move(new(50, 40), pen, new UsedGround(), Step);
        Assert.NotEqual(at, sheep.At);
    }

    [Fact]
    public void A_sheep_walks_around_the_ones_that_lie()
    {
        var (herd, pen, nearest) = (new Herd(12, 5), new Pen(Matrix3x2.Identity, default, 14, 12), float.MaxValue);
        herd.Move(default, pen, new UsedGround(), Step);
        foreach (var sheep in herd.Sheep.Where((_, i) => i % 2 == 0))
        {
            sheep.MayGo = false;
        }
        for (var i = 0; i < 7200; i++)
        {
            herd.Move(new(MathF.Sin(i / 600f) * 30, 0), pen, new UsedGround(), Step / 3);
            nearest = MathF.Min(nearest, herd.Sheep.Where(one => one.MayGo).Min(one => herd.Sheep.Where(other => !other.MayGo).Min(other => Vector2.Distance(one.At, other.At))));
        }
        herd.Move(default, pen, new UsedGround(), Step);
        for (var i = 0; i < 1800; i++)
        {
            herd.Move(default, pen, new UsedGround(), Step / 3);
        }
        Assert.All(herd.Sheep.Where((_, i) => i % 2 == 1).Select(sheep => Enumerable.Range(0, 12).Min(k => Vector2.Distance(sheep.At, pen.Spot(k)))), far => Assert.InRange(far, 0, 1.2f));

        // A sheep is 0.4 m wide, so two can pass side by side.
        Assert.InRange(nearest, 0.55f, 2);
    }

    /// <summary>Between trees and with the acts of the picture, at slow and fast pictures.</summary>
    [Theory, Trait("Time", "Long")]
    [InlineData(0.1f)]
    [InlineData(1 / 60f)]
    [InlineData(1 / 144f)]
    public void On_the_grass_no_sheep_hangs_in_a_step_crosses_another_or_gets_lost(float step)
    {
        for (var number = 0; number < 3; number++)
        {
            var town = new SmallTown();
            for (var i = 0; i < 48; i++)
            {
                // The rules find a way with no tree for the middle of the flock.
                var row = i * 4 % 11;
                town.Tree(14 + (i * 7 % 23), row < 5 ? 14 + row : 16 + row);
            }
            var ground = new UsedGround();
            ground.Follow(town.World);
            var (herd, pen, random) = (new Herd(12, number), new Pen(Matrix3x2.CreateTranslation(-60, -60), new(-60, -60), 14, 12), new Random(number));
            var habits = herd.Sheep.Select(_ => new Habit(random.NextSingle, act => act is Life.Act.Walk ? new(1.2f, 0.9f) : act is Life.Act.Gallop ? new(0.5f, 2.6f) : new(2), leaps: false)).ToArray();
            var (hangs, longest, crossed, looks, middle) = (new float[12], 0f, 0, 0, new Vector2(34, 40));
            for (var time = 0f; time < 175; time += step)
            {
                // A minute on the grass, then a way of some metres.
                middle.X += time % 60 < 10 ? 1.2f * step : 0;
                var before = herd.Sheep.Select(sheep => sheep.At).ToArray();
                herd.Move(middle, pen, ground, step);
                for (var k = 0; k < 12; k++)
                {
                    var (sheep, metres) = (herd.Sheep[k], Vector2.Distance(before[k], herd.Sheep[k].At));
                    habits[k].Live(sheep.Speed > 2.7f ? Wish.Flee : sheep.Goes ? Wish.Go : sheep.Eats ? Wish.Eat : Wish.Calm, step, metres);
                    sheep.MayGo = habits[k].Goes || habits[k].Act is Life.Act.Stand or Life.Act.Listen;
                    hangs[k] = habits[k].Goes && metres < 0.1f * step ? hangs[k] + step : 0;
                    longest = MathF.Max(longest, hangs[k]);
                    crossed += herd.Sheep.Count(other => other != sheep && Vector2.Distance(other.At, sheep.At) < 0.5f);
                    looks++;
                }
            }
            Assert.InRange(longest, 0, 0.9f);
            Assert.InRange(crossed / (float)looks, 0, 0.002f);
            Assert.All(herd.Sheep, sheep => Assert.InRange(Vector2.Distance(sheep.At, middle), 0, 6));
        }
    }

    [Fact]
    public void On_the_grass_each_sheep_that_stands_has_room()
    {
        for (var number = 0; number < 8; number++)
        {
            var (herd, pen, near, looks) = (new Herd(12, number), new Pen(Matrix3x2.Identity, default, 14, 12), 0, 0);
            for (var i = 0; i < 4000; i++)
            {
                herd.Move(new(40 + (i / 900 * 5), 40), pen, new UsedGround(), Step);
                foreach (var one in herd.Sheep.Where(one => !one.Goes))
                {
                    near += herd.Sheep.Count(other => other != one && !other.Goes && Vector2.Distance(one.At, other.At) < 1.1f);
                    looks++;
                }
            }
            Assert.InRange(near / (float)looks, 0, 0.03f);
        }
    }

    [Fact]
    public void In_the_pen_some_sheep_lie_down()
    {
        var (herd, pen, rested) = (new Herd(12, 5), new Pen(Matrix3x2.Identity, default, 14, 12), 0);
        for (var i = 0; i < 1200; i++)
        {
            herd.Move(default, pen, new UsedGround(), Step);
            rested += herd.Sheep.Count(sheep => sheep.Rests);
        }
        Assert.InRange(rested / 1200f, 2, 9);
    }

    [Fact]
    public void On_the_grass_the_sheep_stand_apart_and_some_eat()
    {
        var (herd, pen) = (new Herd(12, 5), new Pen(Matrix3x2.Identity, default, 14, 12));
        for (var i = 0; i < 600; i++)
        {
            herd.Move(new(40, 40), pen, new UsedGround(), Step);
        }
        Assert.InRange(herd.Sheep.Count(sheep => sheep.Eats), 3, 12);
        Assert.All(herd.Sheep, sheep => Assert.All(herd.Sheep.Where(other => other != sheep), other => Assert.True(Vector2.Distance(sheep.At, other.At) > 0.5f)));
    }
}

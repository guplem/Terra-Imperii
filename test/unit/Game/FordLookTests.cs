using Godot;
using Terra.Game.Land;
using Terra.Play.Maps;
using Terra.Sim.Terrain;
using Xunit;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Tests;

public sealed class FordLookTests
{
    public static TheoryData<string> Maps => [.. NewGame.Maps, "2", "12"];

    private static Relief ReliefOf(string map) =>
        new(NewGame.Create(ulong.TryParse(map, out var seed) ? GameChoices.Land(seed) : GameChoices.At(map), []).All<SimLand>()[0].Component);

    /// <summary>A person who crosses has the feet, and then the lower legs, in the water, and no step is a jump.</summary>
    [Theory]
    [MemberData(nameof(Maps))]
    public void The_water_covers_the_legs_from_the_first_steps_to_the_last_ones(string map)
    {
        var relief = ReliefOf(map);
        // Between its two rivers, Barcelona needs more than the usual two fords.
        Assert.Equal(map == "barcelona" ? 9 : 2, relief.Fords.Count);
        foreach (var ford in relief.Fords)
        {
            float? before = null;
            for (var across = -ford.Reach - 3; across <= ford.Reach + 3; across += 0.1f)
            {
                var at = ford.At(across, 0);
                var height = relief.HeightAt(at.X, at.Y);
                Assert.True(before is null || Mathf.Abs(height - before.Value) < 0.06f, $"a step of {height - before} m at {across} of {ford}");
                before = height;
                var water = relief.WaterAt(at.X, at.Y);
                Assert.True(water < 0.5f, $"{water} m at {across} of {ford}");
                Assert.True(Mathf.Abs(across) > ford.Reach - 0.8f || water > 0.05f, $"{water} m at {across} of {ford}");
                Assert.True(Mathf.Abs(across) > ford.Reach - 2 || water > 0.24f, $"{water} m at {across} of {ford}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Maps))]
    public void Large_stones_stand_beside_each_ford_and_nobody_walks_through_them(string map)
    {
        var relief = ReliefOf(map);
        var stones = FordStones.Find(relief);
        foreach (var ford in relief.Fords)
        {
            Assert.InRange(stones.Count(stone => ford.Holds(new(stone.Place.X, stone.Place.Z), 11)), 4, 24);
        }
        foreach (var stone in stones)
        {
            for (var i = 0; i < 16; i++)
            {
                var side = Vector2.Right.Rotated(i * Mathf.Tau / 16) * stone.Size.X * 0.7f;
                Assert.Equal(0, relief.Land.StepCost(Mathf.FloorToInt((stone.Place.X + side.X) / Relief.Cell), Mathf.FloorToInt((stone.Place.Z + side.Y) / Relief.Cell)));
            }
            var surface = relief.HeightAt(stone.Place.X, stone.Place.Z) + relief.WaterAt(stone.Place.X, stone.Place.Z);
            Assert.InRange(stone.Place.Y - surface, -0.6f, 0.6f);
        }
    }

    [Theory]
    [MemberData(nameof(Maps))]
    public void The_edges_of_a_ford_bend_and_its_stones_are_no_fence(string map)
    {
        var relief = ReliefOf(map);
        var stones = FordStones.Find(relief);
        foreach (var ford in relief.Fords)
        {
            foreach (var side in (int[])[-1, 1])
            {
                var bends = Enumerable.Range(0, 40).Select(i => Relief.FordBend(ford, new((i / 39f * 2 - 1) * ford.Reach, side))).ToList();
                Assert.Contains(stones, stone => new System.Numerics.Vector2(stone.Place.X, stone.Place.Z) is var at && ford.Holds(at, 11) && ford.From(at).Y * side > 0);
                Assert.True(bends.Max() - bends.Min() > 1.5f, $"the edge is straight at {ford}");
            }
            var near = stones.Where(stone => ford.Holds(new(stone.Place.X, stone.Place.Z), 11)).ToList();
            Assert.True(near.Max(stone => stone.Size.X) > near.Min(stone => stone.Size.X) * 1.4f, $"the stones of {ford} have one size");
        }
    }

    [Fact]
    public void No_plant_stands_in_the_way_through_a_ford()
    {
        var relief = ReliefOf("2");
        var (side, bare, kinds) = (Undergrowth.Tiles(relief), new float[relief.Size * relief.Size], new GroundKinds(relief, LandCharacter.New));
        var plants = Enumerable.Range(0, side * side).AsParallel().SelectMany(tile => Undergrowth.Find(relief, kinds, bare, bare, tile % side, tile / side)).ToList();
        Assert.NotEmpty(plants);
        Assert.DoesNotContain(plants, plant => relief.IsInFord(plant.Copy.Place.X, plant.Copy.Place.Z, 1));
    }
}

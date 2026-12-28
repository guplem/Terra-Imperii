using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Terrain;

public sealed class LandTests
{
    [Fact]
    public void The_same_seed_gives_the_same_land() =>
        Assert.Equal(Lands.World(1).StateHash(), NewGame.Create(GameChoices.Land(1), []).StateHash());

    [Fact]
    public void Another_seed_gives_another_land() => Assert.NotEqual(Lands.Of(1).ToString(), Lands.Of(2).ToString());

    // Without the choices of the game and the lives of the first people, so a new choice does not change the number.
    [Fact]
    public void The_hash_has_a_fixed_value_on_every_system()
    {
        var world = Lands.World(1).Copy([]);
        world.Remove<GameChoices>(world.All<Land>()[0].Entity);
        world.Remove<StageReached>(world.All<Land>()[0].Entity);
        foreach (var (person, _) in world.All<Life>())
        {
            world.Remove<Life>(person);
        }
        Assert.Equal(12324621744344174204UL, world.StateHash());
    }

    [Fact]
    public void Generation_leaves_the_random_numbers_of_the_world_unchanged() =>
        Assert.Equal(new World(1, []).Random.State, Lands.World(1).Random.State);

    [Fact]
    public void Each_of_twenty_seeds_has_a_coast_a_river_a_hill_stone_and_forest()
    {
        var bad = Enumerable.Range(1, 20).AsParallel().AsOrdered().Select(seed =>
        {
            var world = Lands.World((ulong)seed);
            var land = Lands.Of((ulong)seed);
            var sea = 0;
            var river = 0;
            var stone = 0;
            var highest = 0;
            foreach (var (c, r) in Lands.Corners(land))
            {
                var ground = land.GroundAt(c * Land.CellSize, r * Land.CellSize);
                sea += ground == Ground.Sea ? 1 : 0;
                river += ground == Ground.River ? 1 : 0;
                stone += ground == Ground.Stone ? 1 : 0;
                highest = Math.Max(highest, land.CornerHeight(c, r));
            }
            var trees = world.All<Tree>().Count;
            var outcrops = world.All<StoneOutcrop>().Count;
            var good = sea > 5000 && river > 500 && stone > 300 && highest > 20_000 && trees is > 3000 and < 10_000 && outcrops is > 30 and < 60;
            return good ? "" : $"seed {seed}: sea {sea}, river {river}, stone {stone}, top {highest}, trees {trees}, outcrops {outcrops}";
        });
        Assert.Empty(bad.Where(text => text.Length > 0));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(12UL)]
    public void The_height_between_corners_equals_the_corners_and_has_no_step(ulong seed)
    {
        var land = Lands.Of(seed);
        foreach (var (c, r) in Lands.Corners(land))
        {
            var (x, z) = (c * Land.CellSize, r * Land.CellSize);
            var height = land.CornerHeight(c, r);
            Assert.Equal(height, land.HeightAt(x, z));
            if (c > 0 && r > 0)
            {
                // One millimetre to the north-west, in another cell.
                Assert.InRange(land.HeightAt(x - 1, z - 1) - height, -10, 10);
            }
        }
        for (var i = 1000; i < Lands.Size; i += 977)
        {
            // Across the diagonal of a cell, and across its west edge.
            var x = i / Land.CellSize * Land.CellSize;
            Assert.InRange(land.HeightAt(x + 1000, i) - land.HeightAt(x + 999, i), -10, 10);
            Assert.InRange(land.HeightAt(x, i) - land.HeightAt(x - 1, i), -10, 10);
        }
    }

    [Fact]
    public void A_cell_has_two_flat_triangles_that_meet_from_north_east_to_south_west()
    {
        var land = Lands.Of(1);
        for (var i = 10; i < 370; i += 7)
        {
            var x = i * Land.CellSize;
            var northEast = land.CornerHeight(i + 1, i);
            var southWest = land.CornerHeight(i, i + 1);
            Assert.InRange(land.HeightAt(x + 1000, x + 1000) - ((northEast + southWest) / 2), -1, 1);
        }
    }

    [Fact]
    public void The_height_range_of_an_area_holds_every_height_inside_it()
    {
        var land = Lands.Of(1);
        for (var x = 100_300; x < 700_000; x += 59_900)
        {
            var (low, high) = land.HeightRange(x, x, 7_100, 5_300);
            var heights = from dx in Enumerable.Range(0, 72)
                          from dz in Enumerable.Range(0, 54)
                          select land.HeightAt(x + (dx * 100), x + (dz * 100));
            var all = heights.ToArray();
            // A millimetre of rounding, and the little that the samples miss.
            Assert.InRange(all.Min() - low, -1, 400);
            Assert.InRange(high - all.Max(), -1, 400);
        }
    }

    [Fact]
    public void A_place_reads_the_nearest_corner()
    {
        var land = Lands.Of(1);
        for (var x = 100_000; x < 700_000; x += 14_000)
        {
            // The distance to fresh water differs from corner to corner, so it shows which corner was read.
            var here = land.FreshWaterDistance(x, x);
            var east = land.FreshWaterDistance(x + Land.CellSize, x);
            var south = land.FreshWaterDistance(x, x + Land.CellSize);
            Assert.Equal(here, land.FreshWaterDistance(x + 999, x + 999));
            Assert.Equal(here, land.FreshWaterDistance(x - 1000, x - 1000));
            Assert.Equal(east, land.FreshWaterDistance(x + 1001, x));
            Assert.Equal(south, land.FreshWaterDistance(x, x + 1001));
        }
        Assert.NotEqual(land.FreshWaterDistance(300_000, 100_000), land.FreshWaterDistance(300_000, 102_000));
    }

    [Fact]
    public void A_place_outside_the_map_reads_as_the_nearest_edge()
    {
        var land = Lands.Of(1);
        Assert.Equal(land.CornerHeight(land.Columns, land.Rows), land.HeightAt(int.MaxValue, int.MaxValue));
        Assert.Equal(land.CornerHeight(0, 0), land.HeightAt(int.MinValue, int.MinValue));
    }

    [Fact]
    public void A_destroyed_tree_changes_the_hash_and_the_revision_and_leaves_the_others()
    {
        var world = NewGame.Create(GameChoices.Land(1), []);
        var trees = world.All<Tree>();
        var (hash, revision) = (world.StateHash(), world.Revision<Tree>());
        world.Destroy(trees[5].Entity);
        Assert.NotEqual(hash, world.StateHash());
        Assert.True(world.Revision<Tree>() > revision);
        Assert.Equal(trees.Where((_, index) => index != 5), world.All<Tree>());
    }
}

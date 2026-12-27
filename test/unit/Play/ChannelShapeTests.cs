using Terra.Play.Water;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Play.Tests;

public sealed class ChannelShapeTests
{
    // The surface of the river is at 4.9 m, and the ground is at 5 m or goes down to the east.
    private static readonly Land Flat = new SmallTown(64, (c, _) => c < 4 ? Ground.River : Ground.Grass).World.All<Land>()[0].Component;
    private static readonly Land Slope = new SmallTown(64, (c, _) => c < 4 ? Ground.River : Ground.Grass, (c, _) => 5_000 - (c * 40)).World.All<Land>()[0].Component;

    private static ChannelShape Shape(Land land, params Cell[] cells)
    {
        var levels = Canals.Levels(land, new(cells));
        return new(land, cells.ToDictionary(cell => cell, cell => new Channel(levels[cell], true)));
    }

    private static Cell[] Row(int from, int to, int row) => [.. Enumerable.Range(from, to - from + 1).Select(c => new Cell(c, row))];

    [Fact]
    public void The_water_has_no_step_from_the_river_to_the_end()
    {
        var shape = Shape(Slope, Row(4, 30, 10));
        var before = shape.At(6.5, 21)!.Value.Level;
        Assert.Equal(4.9, before, 2);
        for (var x = 6.5; x < 61; x += 0.1)
        {
            var point = shape.At(x, 21)!.Value;
            Assert.InRange(before - point.Level, -0.01, 0.1);
            Assert.True(point.FlowX > 0.8);
            before = point.Level;
        }
    }

    [Fact]
    public void A_second_mouth_turns_the_water_around()
    {
        // The canal goes away from the river, and then a second end comes back to it.
        Assert.Equal(Ways.East, Shape(Flat, Row(4, 10, 10)).FlowOf(new(7, 10)));
        Cell[] around = [.. Row(4, 14, 10), .. Enumerable.Range(11, 6).Select(r => new Cell(14, r)), .. Row(4, 13, 16)];
        Assert.Equal((Ways.South, Ways.North), (Shape(Flat, around).FlowOf(new(14, 11)), Shape(Flat, around).FlowOf(new(14, 15))));
    }

    // The middle of the ditch beside a place of a canal that goes to the east.
    private static double MiddleAt(ChannelShape shape, double x, double around) =>
        Enumerable.Range(-60, 121).Select(i => around + (i / 50.0)).MinBy(z => shape.At(x, z)?.Side ?? 9);

    [Fact]
    public void A_turn_is_a_soft_bend_and_no_line_is_straight_for_long()
    {
        // The canal of the first village of Egypt: a long row, a step to the side, and another row.
        Cell[] cells = [.. Row(4, 20, 10), new(20, 11), new(21, 11), new(21, 12), .. Row(22, 40, 12)];
        var shape = Shape(Flat, cells);
        var middles = Enumerable.Range(0, 60).Select(i => 14 + (i * 1.0)).Select(x => MiddleAt(shape, x, x < 41 ? 21 : 24)).ToArray();
        Assert.True(middles.Take(24).Max() - middles.Take(24).Min() > 0.15);
        // A leaf that swims down the canal never turns fast. The old knees turned it by 0.8 and more in one place.
        var (leafX, leafZ, way) = (12.0, middles[0], 0.0);
        for (var i = 0; i < 280; i++)
        {
            var flow = shape.At(leafX, leafZ)!.Value;
            var next = Math.Atan2(flow.FlowZ, flow.FlowX);
            Assert.InRange(Math.Abs(next - way), 0, 0.3);
            (leafX, leafZ, way) = (leafX + (flow.FlowX * 0.2), leafZ + (flow.FlowZ * 0.2), next);
        }
        Assert.InRange(leafX, 60, 75);
        Assert.All(cells, cell => Assert.True(shape.At((cell.C * 2) + 1, (cell.R * 2) + 1)!.Value.Side < ChannelShape.Edge));
    }

    [Fact]
    public void A_canal_stays_in_its_cells_beside_a_house_and_below_a_bridge()
    {
        var cells = Row(4, 40, 10);
        var channels = cells.ToDictionary(cell => cell, _ => new Channel(4_800, true));
        var shape = new ChannelShape(Flat, channels, new() { Firm = [.. Row(10, 30, 11)] });
        for (var x = 24.0; x < 60; x += 0.5)
        {
            Assert.InRange(MiddleAt(shape, x, 21), 20.8, 21.2);
        }

        // A turn pulls the line the most.
        Cell[] turn = [.. Row(4, 20, 10), .. Enumerable.Range(11, 10).Select(r => new Cell(20, r))];
        double Middle(HashSet<Cell> firm) => MiddleAt(new ChannelShape(Flat, turn.ToDictionary(cell => cell, _ => new Channel(4_800, true)), new() { Firm = firm }), 39, 21);
        Assert.InRange(Middle([new(20, 9)]), 20.7, 21.3);
        Assert.True(Middle([]) > 21.6);
    }

    [Fact]
    public void A_ready_part_stays_where_it_is_while_people_dig_the_next_one()
    {
        Cell[] cells = [.. Row(4, 12, 10), .. Enumerable.Range(11, 6).Select(r => new Cell(12, r))];
        var whole = Shape(Flat, cells);
        var ready = cells.Take(8).ToDictionary(cell => cell, _ => new Channel(4_800, true));
        var part = new ChannelShape(Flat, ready, new() { Planned = [.. cells.Skip(8)] });
        for (var x = 9.0; x < 22; x += 0.5)
        {
            Assert.Equal(MiddleAt(whole, x, 21), MiddleAt(part, x, 21), 3);
        }
        Assert.Empty(part.Ends);
        Assert.Single(whole.Ends);
    }

    [Fact]
    public void The_canal_is_wide_at_the_river_and_thin_and_low_at_its_end()
    {
        var shape = Shape(Flat, Row(4, 30, 10));
        double Wide(double x) => Enumerable.Range(0, 300).Select(i => (i - 150) / 50.0).Count(z => shape.At(x, 21 + z) is { Side: < ChannelShape.Cut }) / 50.0;
        Assert.True(Wide(8.5) > Wide(40) * 1.4);
        Assert.True(Wide(61.2) < Wide(40) * 0.7);
        var end = Assert.Single(shape.Ends);
        Assert.InRange(end.X, 61.2, 62.2);
        Assert.True(end.WayX > 0.95);
        Assert.True(shape.At(end.X, end.Z)!.Value.Deep < 0.6);
    }

    [Fact]
    public void The_water_comes_from_the_river_and_no_place_waits_twice()
    {
        // `CanalTimes` gives the cells of one filling moments that are this near.
        var channels = Row(4, 12, 10).ToDictionary(cell => cell, _ => new Channel(4_800, true));
        var shape = new ChannelShape(Flat, channels, new() { Since = cell => new(5, 5 + (cell.C * 0.35)) });
        var before = 6.4;
        for (var x = 9.0; x < 25; x += 0.25)
        {
            var point = shape.At(x, 21)!.Value;
            Assert.InRange(point.WetSince - before, 0, 0.18);
            Assert.Equal(5, point.DugSince);
            before = point.WetSince;
        }
        Assert.InRange(before, 9, 9.3);
    }

    private static ChannelShape Dug(int from, int to, int planned, Func<Cell, ChannelTimes> since) => new(
        Flat, Row(from, to, 10).ToDictionary(cell => cell, _ => new Channel(4_800, true)), new() { Planned = [.. Row(to + 1, planned, 10)], Since = since });

    [Theory]
    [InlineData(12)]
    [InlineData(20)]
    public void Only_the_new_cell_sinks_and_the_old_ones_stay_as_they_are(int planned)
    {
        // A canal with water, and then one more cell, with or without more work behind it.
        var shape = Dug(4, 12, planned, cell => cell.C == 12 ? new(50, 51) : new(-100, -100));
        for (var x = 5.0; x < 23.6; x += 0.1)
        {
            Assert.Equal((-100, -100), (shape.At(x, 21)!.Value.DugSince, shape.At(x, 21)!.Value.WetSince));
        }
        for (var x = 24.4; x < 25.9; x += 0.1)
        {
            Assert.Equal((50, 51), (shape.At(x, 21)!.Value.DugSince, shape.At(x, 21)!.Value.WetSince));
        }
    }

    [Fact]
    public void The_ditch_makes_no_pit_before_a_cell_where_people_still_dig()
    {
        var shape = Dug(4, 12, 20, _ => new(-100, -100));
        for (var x = 11.0; x < 25.9; x += 0.1)
        {
            Assert.Equal(4.8, shape.At(x, 21)!.Value.Level, 0.1);
        }
    }

    [Fact]
    public void A_ready_cell_ends_with_a_wall_where_people_still_dig()
    {
        // If it went on into the next cell, that piece would go up again when the next cell is ready.
        var shape = Dug(4, 12, 20, _ => default);
        Assert.InRange(shape.At(25.9, 21)!.Value.Side, 0, 0.5);
        Assert.True(shape.At(26.6, 21) is null or { Side: > ChannelShape.Cut }, $"{shape.At(26.6, 21)}");
    }

    [Fact]
    public void A_foot_goes_down_with_the_new_cell_and_the_water_comes_later()
    {
        var shape = Dug(4, 12, 12, cell => cell.C == 12 ? new(50, 51) : new(-100, -100));
        double Floor(double now) => shape.FloorAt(25, 21, 5, now)!.Value;
        Assert.Equal(5, Floor(50));
        Assert.InRange(Floor(50.8), 4.6, 4.9);
        Assert.Equal(shape.FloorAt(25, 21, 5), Floor(53));
        Assert.Null(shape.WaterAt(25, 21, 51));
        Assert.True(shape.WaterAt(25, 21, 52) < shape.WaterAt(25, 21, 53));
        Assert.Equal(shape.At(25, 21)!.Value.Level, shape.WaterAt(25, 21, 54));
        Assert.NotNull(shape.WaterAt(20, 21, 50));
    }

    [Fact]
    public void The_mouth_opens_with_the_first_cell_of_the_canal()
    {
        var shape = Dug(4, 8, 8, _ => new(50, 51));
        Assert.True(shape.Has(new(3, 10)));
        for (var x = 5.0; x < 17; x += 0.1)
        {
            Assert.Equal((50, 51), (shape.At(x, 21)!.Value.DugSince, shape.At(x, 21)!.Value.WetSince));
        }
    }

    [Fact]
    public void The_ditch_never_goes_into_a_house_at_its_end()
    {
        var channels = Row(4, 12, 10).ToDictionary(cell => cell, _ => new Channel(4_800, true));
        double Reach(HashSet<Cell> firm) => new ChannelShape(Flat, channels, new() { Firm = firm }).Ends.Single().X;
        Assert.InRange(Reach([]), 25.6, 26);
        Assert.InRange(Reach([new(13, 10)]), 24.8, 25.2);
    }

    [Fact]
    public void The_ditch_opens_into_the_river_and_nowhere_else()
    {
        var shape = Shape(Flat, Row(4, 10, 10));
        Assert.Equal(Ways.West | Ways.East, shape.WaysOf(new(4, 10)));
        Assert.Equal(Ways.West, shape.WaysOf(new(10, 10)));
        Assert.True(shape.Has(new(3, 10)));
        Assert.False(shape.Has(new(-2, 10)));

        // Along the river, only the end is open.
        Cell[] along = [.. Enumerable.Range(10, 6).Select(r => new Cell(4, r))];
        Assert.Equal(2, Shape(Flat, along).Cells.Select(item => item.Cell).Except(along).GroupBy(cell => cell.R).Count());
        // A ring has no end, and it opens once.
        Cell[] ring = [new(4, 10), new(5, 10), new(6, 10), new(6, 11), new(6, 12), new(5, 12), new(4, 12), new(4, 11)];
        Assert.Single(Shape(Flat, ring).Cells.Select(item => item.Cell).Except(ring).GroupBy(cell => cell.R));
    }

    [Fact]
    public void The_bank_covers_the_edge_of_the_ground_and_the_bed_is_under_the_water()
    {
        var shape = Shape(Flat, Row(4, 20, 10));
        ChannelPoint At(double side) => Enumerable.Range(0, 400).Select(i => shape.At(25, 21 + (i / 200.0)))
            .OfType<ChannelPoint>().MinBy(point => Math.Abs(point.Side - side));
        double Height(double side) => ChannelShape.HeightOf(At(side), 5);
        Assert.Equal(At(0.2).Level - ChannelShape.Depth, Height(0.2), 2);
        Assert.InRange(Height(ChannelShape.Cut), 5, 5.15);
        Assert.InRange(Height(1.12), 5.01, 5.15);
        Assert.True(Height(ChannelShape.Edge) < 5);
        Assert.InRange(shape.FloorAt(25, 21, 5)!.Value, 4.3, 4.6);
        Assert.Null(shape.FloorAt(25, 24, 5));
        Assert.Null(shape.At(25, 30));

        // In the river, the ditch never stands over the ground.
        for (var z = 19.5; z < 22.5; z += 0.1)
        {
            Assert.True(ChannelShape.HeightOf(shape.At(7, z)!.Value, 3) <= 3.001);
        }
    }

    [Fact]
    public void A_camera_of_the_game_sees_the_water_over_the_near_bank()
    {
        var shape = Shape(Flat, Row(4, 40, 10));
        for (var x = 20.0; x < 60; x += 0.7)
        {
            // The camera looks down with 25 degrees, from the south. It follows each line of sight over the near bank.
            var seen = 0;
            for (var z = 20.0; z < 22; z += 0.05)
            {
                var point = shape.At(x, z)!.Value;
                var isWater = ChannelShape.HeightOf(point, 5) < point.Level;
                seen += isWater && Enumerable.Range(1, 40).All(i => ChannelShape.HeightOf(shape.At(x, z + (i * 0.05)) ?? new(9, 0, false, 0, 0), 5) < point.Level + (i * 0.05 * 0.466)) ? 1 : 0;
            }
            Assert.True(seen * 0.05 > 0.6, $"{seen * 0.05} m of water at {x}");
        }
    }

    [Fact]
    public void The_player_sees_the_water_of_a_deep_ditch()
    {
        // The ground rises to 6.5 m, and the water of the rules stays at 4.8 m.
        var hill = new SmallTown(64, (c, _) => c < 4 ? Ground.River : Ground.Grass, (c, _) => Math.Min(6_500, 5_000 + (Math.Max(0, c - 4) * 100))).World.All<Land>()[0].Component;
        var shape = Shape(hill, Row(4, 50, 10));
        Assert.InRange(shape.At(8.1, 21)!.Value.Level, 4.85, 4.9);
        Assert.Equal(1, shape.At(9.5, 21)!.Value.Own);
        Assert.InRange(shape.At(5, 21)!.Value.Own, 0, 0.3);
        Assert.InRange(shape.At(95, 21)!.Value.Level, 6.2, 6.3);
        for (var x = 7.0; x < 100; x += 0.1)
        {
            Assert.InRange(shape.At(x + 0.1, 21)!.Value.Level - shape.At(x, 21)!.Value.Level, -0.01, 0.01);
        }
    }

    [Fact]
    public void An_empty_canal_has_a_bed_and_no_water()
    {
        var shape = new ChannelShape(Flat, new Dictionary<Cell, Channel> { [new(30, 30)] = new(4_800, false) });
        var point = shape.At(61, 61)!.Value;
        Assert.Equal((false, 0), (point.HasWater, point.FlowX));
        Assert.InRange(point.Side, 0, 0.2);
        Assert.Single(shape.Cells);
    }
}

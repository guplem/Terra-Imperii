using System.Numerics;
using Terra.Play.Roads;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Roads;

public sealed class RoadLineTests
{
    private static RoadLine Of(HashSet<Cell> cells, IReadOnlySet<Cell>? shown = null) =>
        new(RoadShape.Of(cells, _ => false, _ => false), shown ?? cells, RoadLine.ReadyHalf);

    private static HashSet<Cell> Row(int from, int count, int row = 10) => [.. Enumerable.Range(from, count).Select(c => new Cell(c, row))];

    [Fact]
    public void A_road_has_the_same_width_everywhere()
    {
        var line = Of(Row(10, 12));
        for (var x = 24f; x < 40; x += 0.3f)
        {
            Assert.True(line.Depth(new(x, 21 + (RoadLine.ReadyHalf * 2) - 0.1f)) > RoadLine.Border);
            Assert.True(line.Depth(new(x, 21 + (RoadLine.ReadyHalf * 2) + 0.1f)) < RoadLine.Border);
        }
    }

    [Fact]
    public void The_corner_of_a_crossing_is_round()
    {
        HashSet<Cell> cells = [.. Row(10, 13), .. Enumerable.Range(4, 13).Select(r => new Cell(16, r))];
        var inCorner = new Vector2(33 + (RoadLine.ReadyHalf * 2) + 0.1f, 21 + (RoadLine.ReadyHalf * 2) + 0.1f);
        Assert.True(Of(cells).Depth(inCorner) > RoadLine.Border);
    }

    // Some cells of the road still wait for their stones. Their place must not move later.
    [Fact]
    public void The_ready_part_ends_near_its_last_cell()
    {
        var line = Of(Row(10, 12), Row(10, 6));
        Assert.True(line.Depth(new(31, 21)) > RoadLine.Border);
        Assert.True(line.Depth(new(33, 21)) < RoadLine.Border);
    }

    [Fact]
    public void Each_strip_covers_the_stones_and_not_the_empty_half_of_a_cell()
    {
        HashSet<Cell> cells = [.. Enumerable.Range(0, 20).SelectMany(i => (Cell[])[new(10 + i, 10 + i), new(11 + i, 10 + i)])];
        var line = Of(cells);
        var strips = cells.SelectMany(line.Strips).ToList();
        var middle = (line.Shape.At(new(20, 20)) + line.Shape.At(new(21, 20))) / 2;
        Assert.Contains(strips, strip => Inside(strip, middle + new Vector2(0.1f, 0.05f)));
        // The far corner of this cell has no stone now.
        Assert.DoesNotContain(strips, strip => Inside(strip, new(40.05f, 41.95f)));
    }

    // Two roads side by side, at 45 and 27 degrees.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_wide_road_at_an_angle_has_straight_sides(int flat)
    {
        HashSet<Cell> cells = [.. Enumerable.Range(0, 40).SelectMany(i => Enumerable.Range(0, 3).Select(wide => new Cell(10 + i, 10 + (i / flat) + wide)))];
        var line = Of(cells);
        // Along the road, the side is always at the same distance from its middle.
        var way = Vector2.Normalize(new(flat, 1));
        var aside = new Vector2(-way.Y, way.X);
        var middle = new Vector2(20 + 40, 20 + (40 / flat) + 3);
        var sides = Enumerable.Range(-20, 40).Select(i => middle + (way * i * 0.5f))
            .Select(at => Enumerable.Range(0, 100).Select(i => i * 0.05f).First(far => line.Depth(at + (aside * far)) < RoadLine.Border)).ToList();
        Assert.InRange(sides.Max() - sides.Min(), 0, 0.2f);
        Assert.All(cells, cell => Assert.True(line.Depth(line.Shape.At(cell)) > RoadLine.Border, $"{cell}"));
    }

    [Fact]
    public void One_ready_cell_of_a_wide_road_has_stones_of_its_own()
    {
        HashSet<Cell> cells = [.. Row(10, 12), .. Row(10, 12, 11), .. Row(10, 12, 12)];
        var line = Of(cells, new HashSet<Cell> { new(15, 11) });
        Assert.True(line.Depth(new(31, 23)) > RoadLine.Border);
        Assert.True(line.Depth(new(35, 23)) < RoadLine.Border);
    }

    // The pointer finds the road where the player sees it.
    [Fact]
    public void A_place_on_the_stones_finds_its_cell()
    {
        var line = Of(Row(10, 6));
        Assert.Equal(new Cell(12, 10), line.CellAt(new(25, 22.1f)));
        Assert.Null(line.CellAt(new(25, 23.5f)));
    }

    [Fact]
    public void Each_place_on_the_stones_of_a_wide_road_finds_a_cell()
    {
        HashSet<Cell> cells = [.. Enumerable.Range(0, 30).SelectMany(i => Enumerable.Range(0, 3).Select(wide => new Cell(10 + i, 10 + (i / 2) + wide)))];
        var line = Of(cells);
        for (var x = 30f; x < 70; x += 0.7f)
        {
            for (var z = 15f; z < 65; z += 0.7f)
            {
                Assert.Equal(line.Depth(new(x, z)) > RoadLine.Border, line.CellAt(new(x, z)) is not null);
            }
        }
    }

    // A stone bridge is two cells wide, so the road to it is often wide too.
    [Fact]
    public void A_wide_road_reaches_the_whole_end_of_a_bridge()
    {
        HashSet<Cell> cells = [.. Row(10, 12), .. Row(10, 12, 11)];
        var line = new RoadLine(RoadShape.Of(cells, cell => cell.C == 21, _ => false), cells, RoadLine.ReadyHalf);
        foreach (var z in new[] { 20.6f, 22f, 23.4f })
        {
            Assert.True(line.Depth(new(43.9f, z)) > RoadLine.Border, $"{z}");
        }
    }

    private static bool Inside(Vector2[] outline, Vector2 place)
    {
        var sides = outline.Select((from, i) => outline[(i + 1) % outline.Length] is var to ? ((to.X - from.X) * (place.Y - from.Y)) - ((to.Y - from.Y) * (place.X - from.X)) : 0).ToList();
        return sides.All(side => side >= 0) || sides.All(side => side <= 0);
    }
}

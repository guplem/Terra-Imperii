using System.Numerics;
using Terra.Play.Build;
using Terra.Play.Roads;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Roads;

public sealed class RoadShapeTests
{
    private const float HalfWidth = RoadLine.ReadyHalf;

    private static HashSet<Cell> Line(int toC, int toR, int fromC = 10, int fromR = 10) =>
        [.. Draft.Road(new SmallTown(128).World, new(fromC, fromR), new(toC, toR)).Cells];

    private static RoadShape Free(IReadOnlySet<Cell> cells) => RoadShape.Of(cells, _ => false, _ => false);

    private static Vector2 Middle(Cell cell) => new((cell.C * 2) + 1, (cell.R * 2) + 1);

    private static float Aside(Vector2 place, Vector2 from, Vector2 way) => Math.Abs(((place.X - from.X) * way.Y) - ((place.Y - from.Y) * way.X)) / way.Length();

    // At each angle and with no wave. A stair of 45 degrees lies on one side of the line between its ends, so the rest is a soft arc.
    [Fact]
    public void A_road_at_an_angle_is_straight()
    {
        List<string> bent = [];
        for (var c = 8; c < 50; c++)
        {
            for (var r = (c / 7) + 1; r <= Math.Min(40, c * 7); r += 3)
            {
                var cells = Line(10 + c, 10 + r);
                var shape = Free(cells);
                if (cells.Max(cell => Aside(shape.At(cell), new(21, 21), new(c, r))) is var far and > 0.45f)
                {
                    bent.Add($"{c},{r}: {far} m");
                }
            }
        }
        Assert.Empty(bent);
    }

    [Fact]
    public void A_ring_of_road_has_no_fixed_corner()
    {
        HashSet<Cell> cells = [.. Line(20, 10), .. Line(20, 20, 20, 10), .. Line(10, 20, 20, 20), .. Line(10, 10, 10, 20)];
        var shape = Free(cells);
        Assert.All(new Cell[] { new(10, 10), new(20, 10), new(20, 20), new(10, 20) }, corner => Assert.InRange(Vector2.Distance(shape.At(corner), Middle(corner)), 0.5f, 1.01f));
    }

    [Fact]
    public void A_straight_road_stays_where_its_cells_are() =>
        Assert.All(Line(40, 10), cell => Assert.True(Vector2.Distance(Middle(cell), Free(Line(40, 10)).At(cell)) < 0.001f));

    [Theory]
    [InlineData(50, 30)]
    [InlineData(40, 40)]
    [InlineData(48, 15)]
    public void Who_follows_the_cells_stays_on_the_stones(int c, int r)
    {
        HashSet<Cell> cells = [.. Line(c, r), .. Line(c, r + 12, c, r)];
        var line = new RoadLine(Free(cells), cells, HalfWidth);
        Assert.All(cells, cell => Assert.True(line.Depth(Middle(cell)) > RoadLine.Border));
    }

    [Fact]
    public void A_corner_is_a_small_curve()
    {
        HashSet<Cell> cells = [.. Line(30, 10), .. Line(30, 30, 30, 10)];
        var shape = Free(cells);
        Assert.InRange(Vector2.Distance(shape.At(new(30, 10)), Middle(new(30, 10))), 0.5f, 1.01f);
        Assert.True(Vector2.Distance(shape.At(new(24, 10)), Middle(new(24, 10))) < 0.25f);
    }

    [Fact]
    public void An_end_a_crossing_and_a_wide_place_stay()
    {
        HashSet<Cell> cells = [.. Line(30, 10), .. Line(20, 30, 20, 10), .. Line(40, 30, 20, 30), .. Line(40, 31, 20, 31)];
        var shape = Free(cells);
        foreach (var cell in new Cell[] { new(10, 10), new(30, 10), new(20, 10), new(24, 30), new(24, 31), new(40, 31) })
        {
            Assert.Equal(Middle(cell), shape.At(cell));
        }
    }

    // The branch begins at a step of the stair in some cases, and in the middle of a flat part in others.
    [Theory]
    [InlineData(30, 20)]
    [InlineData(31, 20)]
    [InlineData(32, 21)]
    [InlineData(33, 21)]
    public void A_road_at_an_angle_stays_straight_where_another_one_leaves_it(int c, int r)
    {
        HashSet<Cell> through = Line(50, 30);
        Assert.Contains(new Cell(c, r), through);
        HashSet<Cell> cells = [.. through, .. Line(c, r + 20, c, r)];
        var shape = Free(cells);
        var inner = through.Where(cell => cell.C is > 18 and < 42).Select(shape.At).ToArray();
        var way = new Vector2(40, 20);
        Assert.All(inner, place => Assert.InRange(Aside(place, new(21, 21), way), 0, 0.75f));
        Assert.InRange(inner.Max(place => Aside(place, inner[0], way)), 0, 0.35f);
    }

    [Fact]
    public void A_door_holds_the_road_and_a_wall_never_gets_stones()
    {
        var cells = Line(40, 40);
        var door = cells.ElementAt(30);
        Assert.Equal(Middle(door), RoadShape.Of(cells, cell => cell == door, _ => false).At(door));

        // A wall beside each cell on the east side.
        var walled = RoadShape.Of(cells, _ => false, cell => !cells.Contains(cell) && cells.Contains(cell with { C = cell.C - 1 }));
        Assert.All(cells.Where(cell => !cells.Contains(cell with { C = cell.C + 1 })), cell => Assert.True(walled.At(cell).X <= Middle(cell).X + 0.001f));
    }

    // Worn paths can go from corner to corner.
    [Fact]
    public void Two_cells_that_touch_at_a_corner_are_one_road()
    {
        HashSet<Cell> cells = [new(10, 10), new(11, 11), new(12, 12)];
        Assert.True(new RoadLine(Free(cells), cells, HalfWidth).Depth(new(22, 22)) > RoadLine.Border);
    }

    [Fact]
    public void A_change_moves_only_the_road_near_it_and_gives_the_same_shape_as_a_fresh_look()
    {
        var other = Line(70, 100, 20, 90);
        HashSet<Cell> old = [.. Line(100, 70), .. other];
        var before = Free(old);
        HashSet<Cell> cells = [.. old, .. Line(40, 60, 40, 10)];
        cells.Remove(old.ElementAt(100));
        var (after, fresh) = (RoadShape.Of(cells, _ => false, _ => false, before), Free(cells));
        Assert.All(cells, cell => Assert.Equal(fresh.At(cell), after.At(cell)));
        Assert.Equal(before.At(other.ElementAt(9)), after.At(other.ElementAt(9)));
        Assert.Same(after, RoadShape.Of(new HashSet<Cell>(cells), _ => false, _ => false, after));
    }
}

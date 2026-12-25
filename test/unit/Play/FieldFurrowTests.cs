using Terra.Play.Water;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests;

public sealed class FieldFurrowTests
{
    // A field of 16 by 12 metres. The canal comes from the west and ends at its border.
    private static readonly HashSet<Cell> Field = [.. Enumerable.Range(0, 48).Select(i => new Cell(20 + (i % 8), 10 + (i / 8)))];
    private static readonly ChannelEnd End = new(new(19, 12), 39.8, 25, 1, 0, 4.9, true, 0);

    private static bool IsIn(FurrowPoint point) => Field.Contains(new((int)(point.X / 2), (int)(point.Z / 2)));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(0.1197, 0.9928)]
    public void Three_thin_furrows_go_from_the_canal_between_the_rows(double acrossX, double acrossZ)
    {
        var furrows = FieldFurrows.From(End, Field, (acrossX, acrossZ), 0.8, new HashSet<Cell>());
        Assert.Equal(3, furrows.Count);
        Assert.All(furrows, furrow =>
        {
            Assert.Equal((End.X, End.Z, 0.0), (furrow[0].X, furrow[0].Z, furrow[0].Along));
            Assert.Equal(0, furrow[^1].Left);
            Assert.All(furrow.Skip(6), point =>
            {
                Assert.True(IsIn(point));
                // The low place between two rows.
                var row = ((point.X * acrossX) + (point.Z * acrossZ)) / 0.8;
                Assert.Equal(Math.Round(row), row, 1);
            });
            Assert.All(furrow.Zip(furrow.Skip(1)), pair => Assert.InRange(pair.Second.Along - pair.First.Along, 0.001, 1.3));
        });
    }

    [Fact]
    public void A_field_that_is_not_beside_the_end_gets_none() =>
        Assert.Empty(FieldFurrows.From(End with { X = 30 }, Field, (0, 1), 0.8, new HashSet<Cell>()));

    [Fact]
    public void No_furrow_crosses_a_road_between_the_canal_and_the_field()
    {
        HashSet<Cell> road = [.. Enumerable.Range(5, 15).Select(r => new Cell(19, r))];
        Assert.NotEmpty(FieldFurrows.From(End with { X = 37.5 }, Field, (0, 1), 0.8, new HashSet<Cell>()));
        Assert.Empty(FieldFurrows.From(End with { X = 37.5 }, Field, (0, 1), 0.8, road));
    }
}

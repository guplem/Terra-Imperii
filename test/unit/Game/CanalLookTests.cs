using Godot;
using Terra.Game.Land;
using Terra.Game.Water;
using Terra.Play.Water;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>What stands in and beside a canal.</summary>
public sealed class CanalLookTests
{
    private const float Ground = 5;

    // A canal along X with a turn, 0.3 m of bank over its water, and a road over it.
    private static readonly Cell[] Cells = [.. Enumerable.Range(10, 40).Select(c => new Cell(c, 20)), .. Enumerable.Range(21, 30).Select(r => new Cell(49, r))];
    private static readonly HashSet<Cell> Road = [.. Enumerable.Range(10, 20).Select(r => new Cell(30, r))];
    private static readonly ChannelShape Shape = new(null, Cells.ToDictionary(cell => cell, _ => new Channel(4_760, true)), new() { Firm = Road });
    private static readonly List<Cell> Around = [.. Cells.SelectMany(Farms.Patch.Around).Distinct()];

    [Fact]
    public void The_hole_in_the_ground_is_always_below_the_bank()
    {
        var map = DitchMap.Of(Shape, []);
        float Pixel(int column, int row) => map.Values[(row * map.Columns) + column] / 255f * DitchMap.Far;
        for (var x = 21f; x < 102; x += 0.13f)
        {
            for (var z = 37f; z < 100; z += 0.17f)
            {
                // The mean of four pixels, as the shader has it.
                var (across, down) = (((x - map.Start.X) / DitchMap.Pixel) - 0.5f, ((z - map.Start.Y) / DitchMap.Pixel) - 0.5f);
                var (column, row) = (Mathf.FloorToInt(across), Mathf.FloorToInt(down));
                var side = Mathf.Lerp(
                    Mathf.Lerp(Pixel(column, row), Pixel(column + 1, row), across - column),
                    Mathf.Lerp(Pixel(column, row + 1), Pixel(column + 1, row + 1), across - column), down - row);
                var point = Shape.At(x, z);
                if (side < ChannelShape.Cut)
                {
                    Assert.True(point is { Side: < 1.3 }, $"a hole beside the bank at {x}, {z}");
                }
                else if (point is { Side: < 0.9 })
                {
                    Assert.Fail($"earth in the ditch at {x}, {z}");
                }
            }
        }
        Assert.Equal(255, map.Values[0]);
    }

    [Fact]
    public void No_grass_grows_where_people_dig_and_the_ground_has_no_hole_there()
    {
        // One cell with nothing around it, as the first work of a city.
        var map = DitchMap.Of(new(null, new Dictionary<Cell, Channel>()), [new(30, 30)]);
        float Side(float x, float z) =>
            map.Values[(Mathf.FloorToInt((z - map.Start.Y) / DitchMap.Pixel) * map.Columns) + Mathf.FloorToInt((x - map.Start.X) / DitchMap.Pixel)] / 255f * DitchMap.Far;
        for (var i = 0; i < 16; i++)
        {
            Assert.InRange(Side(60.25f + (i % 4 * 0.5f), 60.25f + (i / 4 * 0.5f)), (float)ChannelShape.Cut + 0.01f, 1.09f);
        }
        Assert.Equal(DitchMap.Far, Side(63.25f, 61));
    }

    [Fact]
    public void The_plants_stand_on_the_banks_and_not_on_a_road_or_in_the_water()
    {
        var found = CanalPlants.Find(Shape, Around, (_, _) => Ground, Road);
        Assert.InRange(found.Count, 40, 500);
        Assert.True(found.Select(plant => plant.Kind).Distinct().Count() == 3);
        Assert.All(found, plant =>
        {
            var place = plant.Copy.Place;
            var point = Shape.At(place.X, place.Z)!.Value;
            Assert.True(place.Y > point.Level - 0.12);
            Assert.True(plant.Kind == PlantKind.Pebble || place.Y > point.Level);
            Assert.DoesNotContain(new Cell(Mathf.FloorToInt(place.X / 2), Mathf.FloorToInt(place.Z / 2)), Road);
        });

        // Groups with free bank between them.
        Assert.Contains(Enumerable.Range(0, 20), i => !found.Exists(plant => Mathf.FloorToInt(plant.Copy.Place.X / 4) == 5 + i));
    }

    [Fact]
    public void Nothing_grows_beside_a_canal_with_no_water()
    {
        var dry = new ChannelShape(null, Cells.ToDictionary(cell => cell, _ => new Channel(4_760, false)));
        Assert.Empty(CanalPlants.Find(dry, Around, (_, _) => Ground, []));
    }

    [Fact]
    public void The_water_goes_from_the_river_to_the_end_after_the_first_picture()
    {
        var times = new CanalTimes();
        var cells = Cells.Take(6).ToArray();
        int Order(Cell cell) => cell.C;
        Dictionary<Cell, Channel> Ready(int count, bool hasWater) => cells.Take(count).ToDictionary(cell => cell, _ => new Channel(0, hasWater));

        // An old canal does not fill again when the player opens the game.
        times.Follow(Ready(2, true), Order);
        Assert.False(times.Runs);
        Assert.True(times.Of(cells[1]).Wet < -50);

        times.Follow(Ready(6, true), Order);
        Assert.True(times.Runs);
        var wet = cells.Select(cell => times.Of(cell).Wet).ToArray();
        Assert.All(wet.Skip(2).Zip(wet.Skip(3)), pair => Assert.True(pair.First < pair.Second));
        Assert.All(cells.Skip(2), cell => Assert.True(times.Of(cell).Dug < times.Of(cell).Wet));

        times.Pass(100);
        Assert.False(times.Runs);
        times.Follow(Ready(6, false), Order);
        Assert.True(times.Of(cells[0]).Wet > 1_000);
    }

    [Fact]
    public void The_ground_beside_a_canal_is_not_worn_as_beside_a_house()
    {
        const int size = 21;
        var cleared = new float[size * size];
        cleared[(10 * size) + 10] = GroundCover.Water;
        Assert.All(GroundCover.Around(cleared, size), value => Assert.Equal(0, value));
    }
}

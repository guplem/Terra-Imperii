using Godot;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>The ground of a building carries all that stands on it, and no floor goes over its edge.</summary>
public sealed class SiteGroundTests
{
    // Lower than this, a face that looks up is a floor or a thing that stands on the ground.
    private const float Low = 0.25f;

    private static readonly Transform3D Turned = new(new Basis(Vector3.Up, 0.6f), new(40, 0, 60));

    public static TheoryData<BuildingType, Civilization> AllBuildings => StockPlaceTests.AllBuildings;

    [Theory]
    [MemberData(nameof(AllBuildings))]
    public void No_floor_and_no_foot_goes_over_the_ground_of_its_building(BuildingType type, Civilization builders)
    {
        var (model, fit, _, stock) = StockPlaceTests.Read(type, builders);
        var form = FormOf(type, builders);
        var feet = ((string[])["Body", "Interior"]).SelectMany(part => StockPlaceTests.Placed(model, fit, part)).SelectMany(triangle => triangle)
            .Where(point => point.Y < Low).Concat(stock.Corners(builders)).Select(point => new Vector2(point.X, point.Z)).Distinct().ToList();
        Assert.NotEmpty(feet);
        Assert.All(feet, place => Assert.True(form.Holds(place) && form.Square.HasPoint(place), $"{place} is over the edge."));

        // It stays on its own land, with a little earth on the way of a neighbor.
        var half = new Vector2(BuildingKinds.Of(type, builders).Width, BuildingKinds.Of(type, builders).Depth);
        Assert.True(new Rect2(-half, half * 2).Grow(0.5f).Encloses(form.Square), $"{form.Square} is larger than {half * 2}.");
    }

    [Fact]
    public void A_floor_that_is_larger_than_its_ground_is_found()
    {
        var form = new YardForm([new(-2, -2), new(2, -2), new(2, 2), new(-2, 2), new(0, 3)]);
        Assert.True(form.Holds(new(2, 2)) && form.Holds(new(0, 3)) && form.Holds(new(0, 0)));
        Assert.False(form.Holds(new(2.5f, 0)));
        Assert.False(form.Holds(new(1.9f, 2.9f)));
    }

    // The land rises to one side, with some waves. 0.02 is almost flat, and 0.4 is a steep hill.
    [Theory]
    [InlineData(0.02f, true)]
    [InlineData(0.02f, false)]
    [InlineData(0.12f, true)]
    [InlineData(0.12f, false)]
    [InlineData(0.4f, true)]
    [InlineData(0.4f, false)]
    public void Nothing_of_the_land_comes_through_and_no_gap_stays(float slope, bool isOfEarth)
    {
        float Land(float x, float z) => (x * slope) + (Mathf.Sin(z * 0.4f) * slope * 2);
        var form = FormOf(BuildingType.Hut, Civilization.Rome);
        var ground = new SiteGround(Land, Turned, form, new(0, 0, 3), isOfEarth);
        Assert.Equal(!isOfEarth && slope > 0.05f, ground.IsStone);
        for (var i = 0; i < 400; i++)
        {
            var at = form.Square.Grow(-0.01f).Position + (form.Square.Grow(-0.01f).Size * new Vector2(i % 20 / 19f, i / 20 / 19f));
            if (form.Holds(at) || ground.IsStone)
            {
                var place = Turned * new Vector3(at.X, 0, at.Y);
                Assert.Equal(ground.Floor, ground.HeightAt(place.X, place.Z));
                Assert.InRange(ground.Floor - Land(place.X, place.Z), 0.03f, 100);
            }
        }
        if (ground.IsStone)
        {
            // The stones go into the land at each side, and their upper edge is at the floor.
            var stones = ground.Stones().Points.Select(point => (Point: point, Land: Under(point))).ToList();
            Assert.All((Vector2[])[form.Square.Position, form.Square.End], corner =>
            {
                var here = stones.Where(item => new Vector2(item.Point.X, item.Point.Z).DistanceTo(corner) < 0.2f).ToList();
                Assert.Contains(here, item => item.Point.Y < item.Land);
                Assert.Contains(here, item => Mathf.Abs(item.Point.Y) < 0.02f);
            });
            return;
        }
        var (places, colors, faces) = ground.Earth();
        // Where the earth ends, it lies on the land. The border has the edges of only one triangle.
        var border = faces.Chunk(3).SelectMany(face => ((int, int)[])[(face[0], face[1]), (face[1], face[2]), (face[2], face[0])])
            .GroupBy(edge => (Math.Min(edge.Item1, edge.Item2), Math.Max(edge.Item1, edge.Item2))).Where(edge => edge.Count() == 1).Select(edge => edge.Key.Item1).ToList();
        Assert.NotEmpty(border);
        Assert.All(border, i => Assert.True(Mathf.Abs(places[i].Y - Under(places[i])) < 0.04f, $"{places[i]} hangs over {Under(places[i])}."));

        // A foot stands on the same surface that the player sees.
        foreach (var face in faces.Chunk(3).Where(face => face.All(point => colors[point].A > 0.4f)))
        {
            var middle = (places[face[0]] + places[face[1]] + places[face[2]]) / 3;
            var place = ground.Place * middle;
            Assert.InRange((ground.HeightAt(place.X, place.Z) ?? Land(place.X, place.Z)) - place.Y, -0.1f, 0.1f);
        }

        float Under(Vector3 point)
        {
            var place = Turned * new Vector3(point.X, 0, point.Z);
            return Land(place.X, place.Z) - ground.Floor;
        }
    }

    [Fact]
    public void The_steps_of_a_base_carry_a_foot_from_the_land_to_the_door()
    {
        static float Land(float x, float z) => -0.2f * z;
        var form = FormOf(BuildingType.Hut, Civilization.Rome);
        var ground = new SiteGround(Land, Transform3D.Identity, form, new(0, 0, 3), false);
        var last = ground.Floor;
        var steps = 0;
        for (var z = form.Square.End.Y - 0.1f; z < form.Square.End.Y + 9; z += 0.05f)
        {
            var high = Mathf.Max(ground.HeightAt(0, z) ?? float.MinValue, Land(0, z));
            Assert.InRange(last - high, -0.02f, 0.45f);
            steps += last - high > 0.1f ? 1 : 0;
            last = high;
        }
        Assert.InRange(steps, 2, 20);
        Assert.Null(ground.HeightAt(2, form.Square.End.Y + 0.5f));
    }

    [Fact]
    public void A_foot_finds_the_highest_ground_and_forgets_a_building_that_is_gone()
    {
        var raised = new RaisedGround();
        raised.Add(1, [new(2, 2)], (_, _) => 3);
        raised.Add(2, [new(2, 2), new(3, 2)], (x, _) => x < 7 ? 5 : null);
        Assert.Equal(5, raised.HeightAt(5, 5));
        Assert.Null(raised.HeightAt(7.5f, 5));
        Assert.Null(raised.HeightAt(50, 5));
        raised.Remove(2);
        Assert.Equal(3, raised.HeightAt(5, 5));
        raised.Remove(1);
        Assert.Null(raised.HeightAt(5, 5));
    }

    private static YardForm FormOf(BuildingType type, Civilization builders)
    {
        var (model, fit, _, stock) = StockPlaceTests.Read(type, builders);
        return BuildingModel.YardOf(StockPlaceTests.Placed(model, fit, "Yard").SelectMany(triangle => triangle), new ModelPlaces(model.Markers, fit), stock, builders);
    }
}

using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Play.Tests.Maps;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Setup;

public sealed class MarkPlaceTests
{
    // The smallest map of the page, and the widest name in the two languages with its outline.
    private const double Side = 320;
    private const double Widest = 120;
    private const double Short = 50;

    private static IReadOnlyList<MarkPlace> Check((double X, double Y, double Width)[] cities, MapRoom room)
    {
        var places = MarkPlaces.Of(cities, Side, room);
        List<Box> boxes = [.. places.SelectMany(place => (Box[])[place.Mark, place.Name])];
        foreach (var (at, box) in boxes.Index())
        {
            Assert.True(box.IsInside(0, Side), $"{box} leaves the map");
            Assert.DoesNotContain(boxes.Where((_, other) => other != at), box.Meets);
            Assert.Equal(0, room.In(box.Left / Side, box.Top / Side, box.Right / Side, box.Bottom / Side).Kept);
        }
        foreach (var (at, city) in cities.Index())
        {
            var dot = new Box(city.X - MarkPlaces.Dot, city.Y - MarkPlaces.Dot, city.X + MarkPlaces.Dot, city.Y + MarkPlaces.Dot);
            Assert.DoesNotContain(boxes.Where((_, box) => places[at].IsBeside || box / 2 != at), dot.Meets);
        }
        return places;
    }

    [Fact]
    public void A_mark_stands_on_its_place_with_the_name_below_when_there_is_room()
    {
        var place = Check([(200, 100, Short)], new LandDrawing(TestLand.Of((_, _) => Ground.Grass)).Room)[0];
        Assert.Equal((200, 100, false), (place.X, place.Y, place.IsBeside));
        Assert.Equal((175, 225), (place.Name.Left, place.Name.Right));
        Assert.True(place.Name.Top > 100);
    }

    [Theory]
    [InlineData(200, 158, 200, 200)]
    [InlineData(200, 160, 215, 166)]
    [InlineData(120, 165, 125, 150)]
    [InlineData(280, 40, 290, 80)]
    [InlineData(280, 290, 250, 295)]
    public void Nothing_covers_a_river_a_name_or_another_city(double x, double y, double otherX, double otherY) =>
        Check([(x, y, Short), (otherX, otherY, Widest)], new LandDrawing(TestLand.Coast()).Room);

    // On this land, the coast, a river, the stone and both cities are the nearest to each other.
    [Fact]
    public void The_marks_are_clear_on_a_real_place_with_little_room()
    {
        var land = LandPreview.Of(GameChoices.At("naples"));
        Check([(land.Mine.East * Side, land.Mine.South * Side, Short), (land.Neighbors[0].East * Side, land.Neighbors[0].South * Side, Widest)], land.Drawing.Room);

        // Several neighbors have no names, because their flags say who they are.
        Assert.True(land.Neighbors.Count > 1);
        Check([(land.Mine.East * Side, land.Mine.South * Side, Short), .. land.Neighbors.Select(other => (other.East * Side, other.South * Side, 0.0))], land.Drawing.Room);
    }
}

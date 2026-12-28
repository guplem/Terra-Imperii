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

    private static MarkPlace Check((double X, double Y, double Width) city, (double X, double Y)[] others, MapRoom room)
    {
        static Box Around(double x, double y) => new(x - MarkPlaces.Dot, y - MarkPlaces.Dot, x + MarkPlaces.Dot, y + MarkPlaces.Dot);
        Box[] dots = [.. others.Select(other => Around(other.X, other.Y))];
        var place = MarkPlaces.Of(city, dots, Side, room);
        Assert.False(place.Mark.Meets(place.Name));
        foreach (var box in (Box[])[place.Mark, place.Name])
        {
            Assert.True(box.IsInside(0, Side), $"{box} leaves the map");
            Assert.Equal(0, room.In(box.Left / Side, box.Top / Side, box.Right / Side, box.Bottom / Side).Kept);
            Assert.DoesNotContain(place.IsBeside ? dots.Append(Around(city.X, city.Y)) : dots, box.Meets);
        }
        return place;
    }

    [Fact]
    public void A_mark_stands_on_its_place_with_the_name_below_when_there_is_room()
    {
        var place = Check((200, 100, Short), [], new LandDrawing(TestLand.Of((_, _) => Ground.Grass)).Room);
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
    public void The_mark_covers_no_river_and_no_other_city(double x, double y, double otherX, double otherY) =>
        Check((x, y, Widest), [(otherX, otherY)], new LandDrawing(TestLand.Coast()).Room);

    // On this land, the coast, a river, the stone and the cities are the nearest to each other.
    [Fact, Trait("Time", "Long")]
    public void The_mark_is_clear_on_a_real_place_with_little_room()
    {
        var land = LandPreview.Of(GameChoices.At("naples"));
        Assert.True(land.Neighbors.Count > 1);
        Check((land.Mine.East * Side, land.Mine.South * Side, Short), [.. land.Neighbors.Select(other => (other.East * Side, other.South * Side))], land.Drawing.Room);
    }
}

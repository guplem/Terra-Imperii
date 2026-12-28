using System.Numerics;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Sim.Civilizations;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Maps;

/// <summary>The small map in a corner of the large one, which shows where on the Earth a land is.</summary>
public sealed class RegionTests
{
    private const int Wide = 300;

    public static TheoryData<string> Places => [.. RealPlaces.Names];

    // How warm the mean of some pixels around a place is. The paper is warm and the sea is not.
    private static double Warm(RegionPicture picture, Vector2 at)
    {
        var (x, y) = ((int)(at.X * picture.Wide), (int)(at.Y * picture.High));
        return Enumerable.Range(0, 9).Average(i => (((y + (i / 3) - 1) * picture.Wide) + x + (i % 3) - 1) * 4 is var pixel ? picture.Pixels[pixel] - picture.Pixels[pixel + 2] : 0);
    }

    // Anybody who knows the Mediterranean looks for these.
    [Fact]
    public void Each_style_shows_the_lands_and_the_seas_of_the_Mediterranean()
    {
        var region = Region.Of("latium")!;
        (double Lon, double Lat)[] lands = [(-4, 40), (2, 45), (10.5, 45), (16.2, 40.7), (33, 39), (22, 40), (26, 30.8), (9, 34.5), (-5, 33), (14.2, 37.5), (9, 40.1)];
        (double Lon, double Lat)[] seas = [(5, 38.5), (18, 35), (32, 33), (12, 40), (15.5, 43), (34, 43.5), (25, 38.2), (-8, 36)];
        Assert.All(RealPlaces.Styles, style =>
        {
            var picture = RegionDrawing.Draw("latium", style, Wide)!;
            var (coldest, warmest) = (lands.Min(at => Warm(picture, RegionDrawing.On(region, at.Lon, at.Lat))), seas.Max(at => Warm(picture, RegionDrawing.On(region, at.Lon, at.Lat))));
            Assert.True(coldest > warmest + 15, $"{style}: {coldest} {warmest}");
        });
    }

    // On the smallest canvas, a pixel is as large as a pixel of this picture. The ink of two coasts must not close the way.
    [Fact]
    public void A_ship_can_leave_through_Gibraltar()
    {
        const int smallest = 210;
        var region = Region.Of("latium")!;
        Assert.All(RealPlaces.Styles, style =>
        {
            var picture = RegionDrawing.Draw("latium", style, smallest)!;
            var (from, to) = (RegionDrawing.On(region, -6.6, 35.95), RegionDrawing.On(region, -4.6, 36.0));
            Assert.All(Enumerable.Range(0, 21), i =>
            {
                var at = Vector2.Lerp(from, to, i / 20f) * new Vector2(picture.Wide, picture.High);
                var pixel = (((int)at.Y * picture.Wide) + (int)at.X) * 4;
                Assert.True(picture.Pixels[pixel + 2] > picture.Pixels[pixel], $"{style} {i}: {picture.Pixels[pixel]} {picture.Pixels[pixel + 2]}");
            });
        });
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void The_mark_is_at_the_true_place(string place)
    {
        var sides = Region.Of(place)!.Places[place];
        var picture = RegionDrawing.Draw(place, MapStyle.Atlas, Wide)!;
        var middle = RegionDrawing.On(Region.Of(place)!, (sides[0] + sides[1]) / 2, (sides[2] + sides[3]) / 2) * new Vector2(picture.Wide, picture.High);

        // The border is red too, so only what is inside it counts.
        var red = Enumerable.Range(0, picture.Wide * picture.High).Select(at => (X: at % picture.Wide, Y: at / picture.Wide, At: at * 4))
            .Where(pixel => pixel.X > 19 && pixel.Y > 19 && pixel.X < picture.Wide - 19 && pixel.Y < picture.High - 19 && picture.Pixels[pixel.At] > picture.Pixels[pixel.At + 1] + 70).ToArray();
        Assert.True(red.Length > 20, $"{red.Length}");
        Assert.InRange(Vector2.Distance(new((float)red.Average(pixel => pixel.X), (float)red.Average(pixel => pixel.Y)), middle), 0, 2.5);
    }

    [Fact]
    public void A_land_from_a_number_is_not_on_the_Earth()
    {
        Assert.Null(Region.Of(""));
        Assert.Null(RegionDrawing.Draw("", MapStyle.Atlas, Wide));
        Assert.Null(new LandDrawing(TestLand.Coast()).RegionPlace);
    }

    // Also the neighbors that the player did not choose yet, because a mark can come there later.
    [Theory]
    [MemberData(nameof(Places))]
    public void It_stands_in_a_corner_and_hides_nothing(string place)
    {
        var land = LandPreview.Of(GameChoices.At(place));
        var box = land.Drawing.RegionPlace!.Value;
        Assert.True(box.IsInside(-0.03, 1.03), $"{box}");
        Assert.True((box.Left < 0.05 || box.Right > 0.95) && (box.Top < 0.05 || box.Bottom > 0.95), $"{box}");
        Assert.DoesNotContain(land.Drawing.Signs, box.Meets);

        // The rivers and the stones, on a map that keeps no room for the small one yet.
        Assert.Equal(0, new MapRoom(new LandChart(NewGame.Create(GameChoices.At(place), [])), []).In(box.Left, box.Top, box.Right, box.Bottom).Kept);
        Assert.DoesNotContain(land.Neighbors.Append(land.Mine), spot => box.Meets(new(spot.East, spot.South, spot.East, spot.South)));

        // The sizes of the map on the page: the least one, the smallest canvas, 1280x720 and the largest one.
        Assert.All((double[])[320, 378, 473, 600], side =>
        {
            var marks = MapMarks.Of(land, GameChoices.At(place) with { Neighbors = [new(Civilization.Rome, Place: 1)] }, side, 50);
            var here = new Box(box.Left * side, box.Top * side, box.Right * side, box.Bottom * side);
            Assert.DoesNotContain(marks.Numbers.Select(number => number.Box).Append(marks.Mine.Mark).Append(marks.Mine.Name), here.Meets);
        });
    }

    // This strip of sea is too narrow for a ship.
    [Fact]
    public void It_takes_the_corner_with_the_open_sea()
    {
        var sea = new LandDrawing(TestLand.Of((x, y) => x > 0.5 && y > 0.92 ? Ground.Sea : Ground.Grass));
        var box = sea.RoomForRegion(0.4, 0.18);
        Assert.True(box.Left > 0.5 && box.Top > 0.7, $"{box}");
    }

    // The sea is in two corners, and the first people live beside one of them.
    [Theory]
    [InlineData(0.1, false)]
    [InlineData(0.9, true)]
    public void It_leaves_the_place_of_a_city_clear(double start, bool isLeft)
    {
        var land = new LandDrawing(TestLand.Of((x, y) => y > 0.95 && Math.Abs(x - 0.5) > 0.1 ? Ground.Sea : Ground.Grass, start: (start, 0.93)));
        var box = land.RoomForRegion(0.4, 0.18);
        Assert.Equal(isLeft, box.Left < 0);
    }

    // It comes with the sheet of the land, and not a second later, when the game knows the land itself.
    [Theory, Trait("Time", "Long")]
    [MemberData(nameof(Places))]
    public void The_corner_is_known_before_the_land(string place) =>
        Assert.Equal(LandPreview.Of(GameChoices.At(place)).Drawing.FindRegionPlace(), RegionCorner.Known(place));

    [Fact]
    public void A_mark_of_a_city_keeps_away_from_it()
    {
        var land = LandPreview.Of(GameChoices.At("latium"));
        var box = land.Drawing.RegionPlace!.Value;
        Assert.Equal(1, land.Drawing.Room.In(box.Left + 0.01, box.Top + 0.01, box.Right - 0.01, box.Bottom - 0.01).Kept);
    }
}

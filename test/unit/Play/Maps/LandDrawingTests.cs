using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Maps;

public sealed class LandDrawingTests
{
    private const int Side = 200;

    private static readonly Lazy<LandDrawing> _plain = new(() => new(TestLand.Of((_, _) => Ground.Grass)));

    private static (int Red, int Green, int Blue, int Cover) At(byte[] sheet, double x, double y)
    {
        var side = (int)Math.Sqrt(sheet.Length / 4);
        var at = 4 * (((int)(y * side) * side) + (int)(x * side));
        return (sheet[at], sheet[at + 1], sheet[at + 2], sheet[at + 3]);
    }

    [Fact]
    public void The_sea_is_blue_the_land_is_warm_and_a_river_crosses_it()
    {
        var small = new LandDrawing(TestLand.Coast()).Small(MapStyle.Atlas, Side);
        var (sea, land) = (At(small, 0.12, 0.2), At(small, 0.75, 0.15));
        Assert.True(sea.Blue > sea.Red + 20, $"{sea}");
        Assert.True(land.Red > land.Blue + 20, $"{land}");

        // The hand shakes, so the water can be a pixel away.
        Assert.Contains(Enumerable.Range(0, 12).Select(i => At(small, 0.6, 0.47 + (i * 0.005))), river => river.Blue > river.Red + 20);
    }

    // A player who looks for a place to live sees on the map where the pots and the ovens come from.
    [Fact]
    public void Red_ground_has_a_red_sign_of_its_own()
    {
        (int Red, int Other) Sign(Good good)
        {
            var world = TestLand.Of((_, _) => Ground.Grass, hasZones: true);
            world.Set(world.Create(), new Deposit(1, good, 100, 100, new Cell(48, 48).Center));
            var picture = new LandDrawing(world).Large(MapStyle.Atlas, Side);
            var pixels = Enumerable.Range(-14, 29).SelectMany(x => Enumerable.Range(-14, 29).Select(y => At(picture, 0.5 + (x * 0.005), 0.5 + (y * 0.005)))).ToArray();
            return (pixels.Count(pixel => pixel.Red > pixel.Green + 60), pixels.Length);
        }
        Assert.True(Sign(Good.Clay).Red > Sign(Good.Stone).Red + 9, $"{Sign(Good.Clay)} {Sign(Good.Stone)}");
    }

    // The hill of a quarry, such as Montjuïc, tells the player where he is. So its stones do not take its place on the map.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_hill_that_stands_alone_rises_behind_its_quarry(bool isSmall)
    {
        int BrownAbove(int high)
        {
            var world = TestLand.Of((_, _) => Ground.Grass, (x, y) => 5 + (int)(high * Math.Max(0, 1 - (Math.Sqrt(Math.Pow(x - 0.52, 2) + Math.Pow(y - 0.49, 2)) / 0.05))), hasZones: true);
            world.Set(world.Create(), new Deposit(1, Good.Stone, 100, 100, new Cell(48, 48).Center));
            var drawing = new LandDrawing(world);
            var picture = isSmall ? drawing.Small(MapStyle.Atlas, Side) : drawing.Large(MapStyle.Atlas, Side);
            return Enumerable.Range(-20, 41).SelectMany(x => Enumerable.Range(1, 20).Select(y => At(picture, 0.5 + (x * 0.005), 0.49 - (y * 0.005)))).Count(pixel => pixel.Red > pixel.Blue + 90);
        }
        Assert.True(BrownAbove(40) > BrownAbove(0) + 5, $"{BrownAbove(40)} {BrownAbove(0)}");
    }

    [Fact]
    public void A_large_map_has_a_worn_edge_and_a_small_one_fills_its_card()
    {
        var drawing = new LandDrawing(TestLand.Coast());
        var (large, small) = (drawing.Large(MapStyle.Atlas, Side), drawing.Small(MapStyle.Atlas, Side));
        Assert.InRange(At(large, 0, 0.5).Cover, 0, 20);
        Assert.Equal(255, At(large, 0.5, 0.5).Cover);
        Assert.Equal((255, 255), (At(small, 0, 0).Cover, At(small, 0.999, 0.999).Cover));
    }

    [Fact]
    public void The_same_land_gives_the_same_drawing() =>
        Assert.Equal(new LandDrawing(TestLand.Coast()).Large(MapStyle.Atlas, Side), new LandDrawing(TestLand.Coast()).Large(MapStyle.Atlas, Side));

    // A player can choose any region of the Earth later, so no form of land may stop the hand, in no style.
    [Theory]
    [InlineData("mountains")]
    [InlineData("desert")]
    [InlineData("sea")]
    [InlineData("islands")]
    [InlineData("wood")]
    public void Each_kind_of_land_looks_like_itself(string kind)
    {
        var land = new LandDrawing(kind switch
        {
            "mountains" => TestLand.Of((_, _) => Ground.Grass, (x, y) => (int)(400 * (1 + Math.Sin(x * 20)) * (1 + Math.Cos(y * 17)))),
            "desert" => TestLand.Of((_, _) => Ground.Sand),
            "sea" => TestLand.Of((_, _) => Ground.Sea),
            "islands" => TestLand.Of((x, y) => Math.Sin(x * 30) * Math.Sin(y * 30) > 0.5 ? Ground.Grass : Ground.Sea),
            "wood" => TestLand.Of((_, _) => Ground.Grass, null, (_, _) => true),
            _ => throw new ArgumentException(kind),
        });

        // The pixels inside the border that are clearly not as on the other land.
        static int Differ(byte[] one, byte[] other) => Enumerable.Range(0, Side * Side).Count(at =>
            at % Side is > 20 and < 180 && at / Side is > 20 and < 180 && Enumerable.Range(0, 3).Sum(part => Math.Abs(one[(4 * at) + part] - other[(4 * at) + part])) > 40);
        Assert.All(Enum.GetValues<MapStyle>(), style =>
        {
            var differ = Differ(land.Large(style, Side), _plain.Value.Large(style, Side));
            Assert.True(differ > 150, $"{style}: {differ}");
        });
    }

    [Fact]
    public void Each_arm_of_a_river_has_water()
    {
        // It comes from the west, parts in two, and both arms leave in the east.
        bool IsWet(double column, double row) =>
            (column <= 0.3 && Math.Abs(row - 0.5) < 0.03) || (column >= 0.27 && column <= 0.33 && row is > 0.28 and < 0.72) || (column >= 0.3 && (Math.Abs(row - 0.3) < 0.03 || Math.Abs(row - 0.7) < 0.03));
        var drawing = new LandDrawing(TestLand.Of((column, row) => IsWet(column, row) ? Ground.River : Ground.Grass));
        var picture = drawing.Small(MapStyle.Atlas, Side);
        Assert.All(new[] { (0.5, 0.3), (0.5, 0.7), (0.15, 0.5) }, arm =>
            Assert.Contains(Enumerable.Range(-12, 25).Select(i => At(picture, arm.Item1, arm.Item2 + (i * 0.005))), river => river.Blue > river.Red + 20));

        // The other side of the land has no water, also where the river leaves the map.
        Assert.Equal(0, drawing.Room.In(0.08, 0.65, 0.12, 0.8).Kept);
    }

    [Fact]
    public void A_river_around_an_island_has_no_hole()
    {
        bool IsWet(double x, double y) => Math.Abs(Math.Sqrt(Math.Pow(x - 0.5, 2) + Math.Pow(y - 0.5, 2)) - 0.3) < 0.02 || (Math.Abs(y - 0.5) < 0.02 && Math.Abs(x - 0.5) > 0.3);
        var room = new LandDrawing(TestLand.Of((x, y) => IsWet(x, y) ? Ground.River : Ground.Grass)).Room;
        Assert.All(Enumerable.Range(0, 24).Select(i => i * Math.Tau / 24), angle =>
        {
            var (x, y) = (0.5 + (0.263 * Math.Cos(angle)), 0.5 + (0.263 * Math.Sin(angle)));
            Assert.NotEqual(0, room.In(x - 0.03, y - 0.03, x + 0.03, y + 0.03).Kept);
        });
    }

    [Fact]
    public void A_wide_river_is_one_line()
    {
        var room = new LandDrawing(TestLand.Of((_, y) => Math.Abs(y - 0.5) < 0.2 ? Ground.River : Ground.Grass)).Room;
        Assert.InRange(room.In(0.1, 0.33, 0.9, 0.67).Kept, 0.05, 0.2);
    }

    [Fact]
    public void A_land_that_is_not_a_square_has_no_map()
    {
        const int columns = 20, rows = 30, corners = (columns + 1) * (rows + 1);
        var world = new World(1, []);
        world.Set(world.Create(), new Land(columns, rows, new Position(0, 0), new int[corners], new int[corners], new Ground[corners], new int[corners]));
        Assert.Throws<ArgumentException>(() => new LandDrawing(world));
    }

    [Fact]
    public void Each_style_draws_the_same_land_in_its_own_way()
    {
        var drawing = new LandDrawing(TestLand.Coast());
        byte[][] sheets = [.. Enum.GetValues<MapStyle>().Select(style => drawing.Large(style, Side))];

        // The mean of some places beside the coast, because a line can cross one of them.
        double Warm(byte[] sheet, double x) => Enumerable.Range(0, 60).Average(i => At(sheet, x + (i % 6 * 0.005), 0.15 + (i / 6 * 0.02)) is var pixel ? pixel.Red - pixel.Blue : 0);
        Assert.All(sheets, sheet => Assert.True(Warm(sheet, 0.27) < Warm(sheet, 0.4) - 8, $"{Warm(sheet, 0.27)} {Warm(sheet, 0.4)}"));
        Assert.Equal(sheets.Length, sheets.Select(sheet => At(sheet, 0.2, 0.3)).Distinct().Count());
    }

    [Fact]
    public void Each_zone_of_stone_has_its_stones()
    {
        byte[] Draw(params double[] zones) => new LandDrawing(TestLand.Of((x, y) => Math.Abs(y - 0.7) < 0.05 && zones.Any(zone => Math.Abs(x - zone) < 0.05) ? Ground.Stone : Ground.Grass)).Small(MapStyle.Atlas, Side);
        var (none, both) = (Draw(), Draw(0.2, 0.8));

        // The gray of a stone has less red than the bare paper.
        int Gray(byte[] sheet, double x) => Enumerable.Range(0, 400).Count(i => At(sheet, x - 0.05 + (i % 20 * 0.005), 0.65 + (i / 20 * 0.005)) is var pixel && pixel.Red - pixel.Blue < 30);
        Assert.All((double[])[0.2, 0.8], x => Assert.True(Gray(both, x) > Gray(none, x) + 60, $"{x}: {Gray(both, x)} {Gray(none, x)}"));
    }

    [Fact]
    public void A_land_with_woods_is_greener_than_a_bare_one()
    {
        double Green(bool hasTrees) => new LandDrawing(TestLand.Of((_, _) => Ground.Grass, null, (_, _) => hasTrees)).Small(MapStyle.Atlas, Side).Chunk(4).Average(pixel => pixel[1] - pixel[0]);
        Assert.True(Green(true) > Green(false) + 10);
    }

    [Fact]
    public void A_mark_knows_the_sea_its_signs_the_rivers_and_the_stone()
    {
        var drawing = new LandDrawing(TestLand.Of((x, y) => x < 0.3 ? Ground.Sea : Math.Abs(y - 0.5) < 0.02 ? Ground.River : x > 0.7 && x < 0.8 && y > 0.8 && y < 0.9 ? Ground.Stone : Ground.Grass));
        var room = drawing.Room;

        // Up and down the sea, each place is bare water or has a part of the ship or the rose.
        Box[] seas = [.. Enumerable.Range(2, 16).Select(at => new Box(0.14, at * 0.05, 0.16, (at * 0.05) + 0.02))];
        Assert.All(seas, sea => Assert.Equal(drawing.Signs.Any(sign => sign.Meets(new(sea.Left - 0.01, sea.Top - 0.01, sea.Right + 0.01, sea.Bottom + 0.01))), room.In(sea.Left, sea.Top, sea.Right, sea.Bottom) != (0, 1)));
        Assert.Contains(seas, sea => room.In(sea.Left, sea.Top, sea.Right, sea.Bottom) == (0, 1));
        Assert.Equal((0, 0), room.In(0.6, 0.1, 0.8, 0.3));
        Assert.True(room.In(0.6, 0.45, 0.7, 0.55).Kept > 0.1);
        Assert.True(room.In(0.68, 0.76, 0.76, 0.84).Kept > 0.3);
    }

    [Fact]
    public void The_color_of_the_paper_is_for_the_edge_of_a_name() => Assert.Equal("efdcb2", LandDrawing.PaperOf(MapStyle.Atlas));

    [Fact]
    public void The_mark_of_a_city_has_its_color_and_nothing_around_it()
    {
        var mark = CityMark.Draw(168, "2f6fb0", MapStyle.Atlas);
        Assert.Equal(0, At(mark, 0, 0).Cover);
        var flag = At(mark, 0.62, 0.17);
        Assert.True(flag.Blue > flag.Red + 60, $"{flag}");
        Assert.Equal(255, At(mark, 0.5, CityMark.FootShare).Cover);
    }
}

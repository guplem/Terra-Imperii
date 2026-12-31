using Terra.Play.Build;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Notices;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Water;
using Terra.Sim.Wilds;
using Xunit;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Tests;

public sealed class LandWordTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Building Camp = new(BuildingType.WoodCamp, 30, 30, 0);

    private static (string?, bool?) Say(SmallTown town, Building place) =>
        LandWord.Of(town.World, English, place, new()) is { } word ? (word.Text, word.IsGood) : (null, null);

    private static void Wood(SmallTown town, int trees)
    {
        for (var i = 0; i < trees; i++)
        {
            town.Tree(36 + (i % 12), 22 + (i / 12));
        }
    }

    [Theory]
    [InlineData(0, "No trees near: nothing to cut here", false)]
    [InlineData(1, "Very few trees: wood for less than four days", false)]
    [InlineData(10, "Very few trees: wood for less than four days", false)]
    [InlineData(43, "Few trees: wood for about 8 days", false)]
    [InlineData(120, "Good forest: it grows back as fast as you cut it", true)]
    public void A_camp_says_how_much_wood_it_finds(int trees, string words, bool isGood)
    {
        var town = new SmallTown(100);
        Wood(town, trees);
        Assert.Equal((words, isGood), Say(town, Camp));

        // The panel of a ready camp has only what the player should know: the state line tells the rest.
        var camp = town.Building(Camp.Type, Camp.Column, Camp.Row);
        Assert.True(LandWord.HasOne(town.World, Camp));
        Assert.Equal(isGood || trees == 0 ? null : words, LandWord.OfBuilding(town.World, English, Camp, new(), camp)?.Text);
    }

    [Fact]
    public void A_well_says_if_the_water_is_near_and_other_buildings_say_nothing()
    {
        var town = new SmallTown(200, ground: (c, _) => c < 6 ? Ground.River : Ground.Grass, climate: new(20, 10, 15, 30, 0, 3));
        Assert.Equal(("Water is near", true), Say(town, new(BuildingType.Well, 14, 50, 0)));
        Assert.Equal((null, null), Say(town, new(BuildingType.Hut, 14, 50, 0)));
        Assert.Equal((null, null), Say(new SmallTown(), new(BuildingType.Well, 14, 50, 0)));
        Assert.Equal((LandWish.Water, LandWish.Wood, LandWish.None),
            (GiftPicture.Of(town.World, BuildingType.Well), GiftPicture.Of(town.World, BuildingType.WoodCamp), GiftPicture.Of(town.World, BuildingType.Hut)));
    }

    // The color and the click must never say two things.
    [Fact]
    public void The_blue_ground_is_where_a_well_fits()
    {
        var town = new SmallTown(200, ground: (c, _) => c < 6 ? Ground.River : Ground.Grass, climate: new(20, 10, 15, 30, 0, 3));
        var picture = GiftPicture.Make(town.World, LandWish.Water);
        for (var i = 0; i < picture.Shades.Length; i++)
        {
            var cell = new Cell(i % picture.Width, i / picture.Width);
            var shade = picture.Shades[i];
            var expected = cell.C < 6 ? WaterBelow.None : GroundWater.At(town.World, cell.Center);
            if (cell.C is < 5 or > 7)
            {
                Assert.Equal(expected, shade >= GiftPicture.Good ? WaterBelow.Near : shade >= GiftPicture.Fair ? WaterBelow.Deep : WaterBelow.None);
            }
        }
    }

    [Fact]
    public void The_green_ground_is_in_the_wood_and_never_in_the_open_field()
    {
        var town = new SmallTown(200);
        Wood(town, 144);
        var picture = GiftPicture.Make(town.World, LandWish.Wood);
        int Shade(int c, int r) => picture.Shades[(r / 4 * picture.Width) + (c / 4)];
        Assert.True(Shade(42, 28) >= GiftPicture.Good);
        Assert.InRange(Shade(42, 72), GiftPicture.Fair, GiftPicture.Good - 1);
        Assert.Equal(0, Shade(150, 150));
    }

    [Fact]
    public void A_camp_of_gatherers_says_when_nothing_is_near()
    {
        var town = new SmallTown(200);
        var plan = new Building(BuildingType.GatherersCamp, 40, 40, 0);
        Assert.Equal(("Nothing to gather near this place", false), Say(town, plan));

        var bush = town.World.Create();
        town.World.Set(bush, SmallTown.At(60, 40));
        town.World.Set(bush, new Wild(WildType.BerryBush, 1000, 0, 4));
        // No berry is ripe in spring.
        Assert.Equal(("Nothing to gather now, but it grows here", false), Say(town, plan));
    }

    [Theory]
    [InlineData(14, "1 home is far from water. Dig a well near them")]
    [InlineData(150, "1 home is far from water. No well finds water near them. Build the next homes nearer to water")]
    public void Nobody_advises_a_well_where_it_finds_nothing(int column, string words)
    {
        // Deserts have hidden water too, so the test looks for a row with none.
        var town = new SmallTown(200, ground: (c, _) => c < 6 ? Ground.River : Ground.Grass, climate: new(20, 10, 15, 30, 0, 3));
        var at = Enumerable.Range(20, 160).Select(row => SmallTown.At(column, row)).First(at => GroundWater.IsAround(town.World, at, 60_000) == column < 100);
        town.World.Set(town.World.Create(), new RuleNotice(NoticeKind.WaterFar, Severity.Warning, at, 0, 1, 0, 0));
        Assert.Equal(words, Assert.Single(CityWords.AllNotices(town.World, English), notice => notice.Key == "notice.WaterFar").Text);
    }

    [Fact]
    public void The_early_notice_names_the_camp_and_is_short()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 20, 30);
        town.World.Set(town.World.Create(), new RuleNotice(NoticeKind.FewTrees, Severity.Info, SmallTown.At(9, 9), camp.Id, 24, 0, 0));
        var notice = Assert.Single(CityWords.Notices(town.World, English), notice => notice.Key == "notice.FewTrees");
        Assert.Equal(camp.Id, notice.Target);
        Assert.StartsWith("The wood camp has few trees left", notice.Text, StringComparison.Ordinal);
    }
}

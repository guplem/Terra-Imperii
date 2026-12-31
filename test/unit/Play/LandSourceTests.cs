using Terra.Play.Build;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Water;
using Terra.Sim.Wilds;
using Xunit;

namespace Terra.Play.Tests;

public sealed class LandSourceTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Building Camp = new(BuildingType.GatherersCamp, 30, 30, 0);

    private static int Shade(GiftPicture picture, int c, int r) => picture.Shades[((r / 4) * picture.Width) + (c / 4)];

    [Fact]
    public void A_place_with_only_berries_is_yellow_and_says_that_the_straw_is_missing()
    {
        var town = new SmallTown(100);
        town.Wild(WildType.BerryBush, 36, 30);
        town.Site(BuildingType.Hut, 10, 80);
        var sources = new WildNear(new Ways()).Of(town.World, Camp, 0);
        Assert.Single(sources);

        var word = WildWords.Land(English, sources, Good.Straw);
        Assert.Equal(("No straw here, and your people need it", false), (word.Text, word.IsGood));
        var shade = Shade(GiftPicture.Make(town.World, LandWish.Gather, Good.Straw), 30, 30);
        Assert.InRange(shade, GiftPicture.Fair, GiftPicture.Good - 1);

        for (var i = 0; i < 4; i++)
        {
            town.Wild(WildType.HighGrass, 36 + (i * 2), 34);
        }
        sources = new WildNear(new Ways()).Of(town.World, Camp, 0);
        Assert.Equal("There is straw here, and your people need it", WildWords.Land(English, sources, Good.Straw).Text);
        Assert.InRange(Shade(GiftPicture.Make(town.World, LandWish.Gather, Good.Straw), 30, 30), GiftPicture.Good, byte.MaxValue);
    }

    [Fact]
    public void The_row_has_what_is_there_now_and_names_the_season_of_the_rest()
    {
        var town = new SmallTown(100);
        town.Wild(WildType.HighGrass, 36, 30);
        town.Wild(WildType.BerryBush, 36, 34);
        var sources = new WildNear(new Ways()).Of(town.World, Camp, 0);
        var signs = WildWords.Row(town.World, English, sources).Signs;
        Assert.Equal(
            [(Good.Straw, "4", false), (Good.Stone, "0", true), (Good.Berries, "4 in summer", true), (Good.Greens, "0", true)],
            signs.Select(sign => (sign.Good, sign.Number, sign.IsPale)));
        var shine = WildNear.Shine(Camp, sources);
        Assert.Equal([100, 255], shine.Where(value => value > 0).Order().Select(value => (int)value));
    }

    [Fact]
    public void Plants_across_a_river_or_far_away_do_not_count()
    {
        var town = new SmallTown(100, ground: (c, _) => c is >= 40 and < 44 ? Ground.River : Ground.Grass);
        town.Wild(WildType.HighGrass, 46, 30);
        town.Wild(WildType.HighGrass, 30, 92);
        Assert.Empty(new WildNear(new Ways()).Of(town.World, Camp, 0));
    }

    [Fact]
    public void Each_building_that_lives_from_the_land_colors_the_ground()
    {
        var town = new SmallTown(100, climate: new(20, 10, 15, 30, 0, 3));
        Role[] roles = [Role.Wood, Role.Gather, Role.Hunt, Role.Farm, Role.Herd, Role.Water, Role.Stone, Role.Clay, Role.Blocks];
        foreach (var type in Enum.GetValues<BuildingType>().Where(type => roles.Contains(BuildingKinds.RoleOf(type))))
        {
            // A place that digs has the colors of its zones.
            Assert.True(GiftPicture.Of(town.World, type) != LandWish.None || BuildingKinds.Shared(type).Digs != Good.None, $"{type}");
        }
    }

    [Fact]
    public void A_farm_and_a_sheepfold_see_their_ground()
    {
        var town = new SmallTown(100);
        Assert.Contains(GiftPicture.Make(town.World, LandWish.Soil).Shades, shade => shade >= GiftPicture.Good);
        Assert.Contains(GiftPicture.Make(town.World, LandWish.Grazing).Shades, shade => shade >= GiftPicture.Fair);
        var fold = new Building(BuildingType.Sheepfold, 30, 30, 0);
        Assert.Equal("No water near: the sheep cannot drink", LandWord.Of(town.World, English, fold, new())!.Text);
    }
}

using Terra.Play.Build;
using Terra.Play.Maps;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;
using Notice = Terra.Play.Words.Notice;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Tests;

public sealed class DigWordTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Building Poor = new(BuildingType.Quarry, 6, 28, 0);

    // The poor zone is in the west and the rich one in the northeast.
    private static (SmallTown Town, Entity West) Land(int left, int other = 1_000)
    {
        var town = new SmallTown(ground: (c, _) => c is < 16 or >= 48 ? Ground.Stone : Ground.Grass, zones: (c, _) => c < 16 ? (1, 10) : c >= 48 ? (2, 100) : (0, 0));
        var west = town.Deposit(1, 1_000);
        town.World.Set(west, new Deposit(1, Good.Stone, left, 1_000, SmallTown.At(8, 40)));
        town.World.Set(town.Deposit(2, 1_000), new Deposit(2, Good.Stone, other, 1_000, SmallTown.At(56, 10)));
        return (town, west);
    }

    // Ore lies far from the start, and the workers walk home for each meal.
    [Fact]
    public void A_plan_far_from_the_food_says_how_far_it_is()
    {
        var town = new SmallTown(130, (c, _) => c < 16 ? Ground.Ore : Ground.Grass, zones: (c, _) => c < 16 ? (1, 100) : (0, 0));
        town.Deposit(1, 1_000, Good.Ore);
        var mine = new Building(BuildingType.Mine, 6, 28, 0);
        Assert.DoesNotContain("food", DigWords.Ground(town.World, English, mine)!.Value.Text, StringComparison.Ordinal);
        town.Building(BuildingType.Store, 106, 28);
        Assert.Matches(@"^Rich ground: [0-9]+% of the usual speed\. The nearest store with food is (190|200) m away$", DigWords.Ground(town.World, English, mine)!.Value.Text);
        town.Building(BuildingType.Shelter, 24, 28);
        Assert.DoesNotContain("food", DigWords.Ground(town.World, English, mine)!.Value.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_plan_says_how_rich_the_ground_is_and_what_is_left()
    {
        var world = Land(300).Town.World;
        Assert.Equal("Poor ground: 60% of the usual speed", DigWords.Ground(world, English, Poor)?.Text);
        Assert.Equal("Rich ground: 150% of the usual speed", DigWords.Ground(world, English, Poor with { Column = 52 })?.Text);
        Assert.Equal("The ground still has 300 stones", DigWords.Left(world, English, Poor));
        Assert.Null(DigWords.Ground(world, English, new(BuildingType.Hut, 30, 30, 0)));
        Assert.Null(DigWords.Left(world, English, new(BuildingType.Hut, 30, 30, 0)));
    }

    [Fact]
    public void After_some_work_the_panel_says_for_how_many_years_the_ground_is_enough()
    {
        var (town, west) = Land(1_000);
        var quarry = town.Building(BuildingType.Quarry, 6, 28, 0, (Good.StonePick, 5));
        town.World.Set(town.Person(10, 34), new Job(quarry.Id, true));
        town.Run(Calendar.TicksPerDay + 200);
        var dug = 1_000 - town.World.Get<Deposit>(west).Left;
        Assert.True(dug > 0, $"{dug}");
        var words = DigWords.Left(town.World, English, Poor)!;
        var years = int.Parse(words[(words.IndexOf("about ", StringComparison.Ordinal) + 6)..words.LastIndexOf(' ')], System.Globalization.CultureInfo.InvariantCulture);

        // The same count from the whole time. The history looks a few times in a day, so it is not exact.
        var expected = (1_000.0 - dug) * town.World.Now / dug / Calendar.TicksPerYear;
        Assert.InRange(years, (expected * 0.6) - 1, (expected * 1.5) + 1);
    }

    [Fact]
    public void An_empty_quarry_says_what_to_do()
    {
        var (town, _) = Land(0);
        var quarry = town.Building(BuildingType.Quarry, 6, 28);
        // The state says it once. What the quarry made, and how fast, is no news any more.
        Assert.Equal((null, null, null), (DigWords.Left(town.World, English, Poor), DigWords.Ground(town.World, English, Poor)?.Text, BuildingWords.Recipe(town.World, English, Poor)));
        Assert.Equal("Makes 1 stone each time", BuildingWords.Recipe(Land(1).Town.World, English, Poor));
        Assert.StartsWith("The ground is empty. Take this down", BuildingWords.State(town.World, English, quarry.Id), StringComparison.Ordinal);
    }

    // The end of a zone is years away, so each place says it once. An empty quarry says it until somebody takes it down.
    [Theory]
    [InlineData(NoticeKind.LittleLeftToDig, 2_900, true)]
    [InlineData(NoticeKind.LittleLeftToDig, Calendar.TicksPerYear, false)]
    [InlineData(NoticeKind.FewTrees, 2_900, true)]
    [InlineData(NoticeKind.FewTrees, Calendar.TicksPerYear, false)]
    [InlineData(NoticeKind.NothingLeftToDig, Calendar.TicksPerYear / 2, true)]
    public void A_notice_about_the_ground_comes_once_and_an_empty_place_stays(NoticeKind kind, int age, bool isShown)
    {
        var (town, _) = Land(120);
        var quarry = town.Building(BuildingType.Quarry, 6, 28);
        town.World.Set(town.World.Create(), new RuleNotice(kind, Severity.Info, SmallTown.At(6, 28), quarry.Id, 1, town.World.Now - age, 0));
        Assert.Equal(isShown, CityWords.AllNotices(town.World, English).Any(notice => notice.Key == $"notice.{kind}"));
    }

    private static async Task<Notice> Read(SmallTown town, Texts texts, NoticeKind kind, int count, Entity quarry)
    {
        town.World.Set(town.World.Create(), new RuleNotice(kind, Severity.Info, SmallTown.At(6, 28), quarry.Id, count, 0, 0));
        Notice Now() => CityWords.AllNotices(town.World, texts).Single(notice => notice.Key == $"notice.{kind}");
        _ = Now();
        await DigGround.Of(town.World, BuildingType.Quarry).Look();
        return Now();
    }

    [Theory]
    [InlineData(NoticeKind.LittleLeftToDig, 120, 1_000, "Stone pit: the ground comes to its end. It has 120 stones. The next zone is 80 m to the east. Dig a stone pit there", true)]
    [InlineData(NoticeKind.LittleLeftToDig, 120, 0, "Stone pit: the ground comes to its end. It has 120 stones. There is no other good place. A neighbor can bring you stone", false)]
    [InlineData(NoticeKind.NothingLeftToDig, 1, 1_000, "Stone pit: the ground is empty. The next zone is 80 m to the east. Dig a stone pit there", true)]
    public async Task The_notice_names_the_next_zone(NoticeKind kind, int count, int other, string text, bool builds)
    {
        var (town, _) = Land(120, other);
        var notice = await Read(town, English, kind, count, town.Building(BuildingType.Quarry, 6, 28));
        Assert.Equal((text, builds), (notice.Text, notice.Build == BuildingType.Quarry));
    }

    // The heart of the middle zone is the nearest one, but it lies on a cliff where no quarry fits.
    [Fact]
    public async Task The_notice_and_the_guide_lead_to_the_same_zone_and_a_quarry_fits_there()
    {
        var town = new SmallTown(
            ground: (c, _) => c is < 16 or (>= 24 and < 34) or >= 48 ? Ground.Stone : Ground.Grass,
            height: (c, r) => c is >= 24 and < 34 ? 5_000 + (r % 2 * 4_000) : 5_000,
            zones: (c, _) => c < 16 ? (1, 10) : c is >= 24 and < 34 ? (2, 100) : c >= 48 ? (3, 100) : (0, 0));
        foreach (var (zone, left, column) in ((int, int, int)[])[(1, 120, 8), (2, 1_000, 29), (3, 1_000, 56)])
        {
            town.World.Set(town.Deposit(zone, 1_000), new Deposit(zone, Good.Stone, left, 1_000, SmallTown.At(column, 30)));
        }
        town.Building(BuildingType.Store, 38, 28);
        var quarry = town.Building(BuildingType.Quarry, 6, 28);
        var notice = await Read(town, English, NoticeKind.LittleLeftToDig, 120, quarry);
        var ground = DigGround.Of(town.World, BuildingType.Quarry);
        var place = ground.Nearest!;
        Assert.Equal(3, Digging.Under(town.World, place)!.Value.Deposit.Zone);
        Assert.Equal(Refusal.None, Placement.Check(town.World, place, Terra.Sim.Cities.Ownership.FirstCity));
        var metres = Digging.Apart(town.World.Get<Building>(quarry).Middle, place.Middle);
        Assert.Contains($"{(metres + 5) / 10 * 10} m to the {English[$"way.{DigWords.Way(town.World.Get<Building>(quarry).Middle, place.Middle)}"]}", notice.Text, StringComparison.Ordinal);
    }

    // The rich zone lies where nobody was. The message must not tell it.
    [Theory]
    [InlineData("en", "Stone pit: the ground is empty. We know no other zone. To look for one, select somebody and right-click far away")]
    [InlineData("es", "Cantera pequeña: el suelo está vacío. No conocemos otra zona. Para buscarla, selecciona a alguien y haz clic derecho lejos")]
    public async Task On_a_map_to_explore_the_notice_says_that_we_must_look_for_the_next_zone(string language, string text)
    {
        var zones = (int c, int r) => c < 16 ? (1, 10) : c >= 118 ? (2, 100) : (0, 0);
        var town = new SmallTown(130, (c, r) => zones(c, r).Item1 > 0 ? Ground.Stone : Ground.Grass, zones: zones);
        town.World.Set(town.Deposit(1, 1_000), new Deposit(1, Good.Stone, 0, 1_000, SmallTown.At(8, 30)));
        town.Deposit(2, 1_000, heart: SmallTown.At(124, 30));
        town.Building(BuildingType.Store, 24, 28);
        var quarry = town.Building(BuildingType.Quarry, 6, 28);
        Sights.Begin(town.World, new(IsMapKnown: false, HasFog: true));
        var notice = await Read(town, Texts.Load(language), NoticeKind.NothingLeftToDig, 1, quarry);
        Assert.Equal((text, null), (notice.Text, notice.Build));
    }

    [Fact]
    public async Task A_neighbor_brings_the_stone_also_in_spanish()
    {
        var (town, _) = Land(120, 0);
        var notice = await Read(town, Texts.Load("es"), NoticeKind.LittleLeftToDig, 120, town.Building(BuildingType.Quarry, 6, 28));
        Assert.EndsWith("Un vecino te puede traer piedra", notice.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, -9, "North")]
    [InlineData(9, -9, "NorthEast")]
    [InlineData(9, 1, "East")]
    [InlineData(-5, 9, "SouthWest")]
    [InlineData(-9, 3, "West")]
    public void A_direction_has_one_of_eight_words(int east, int south, string way) =>
        Assert.Equal(way, DigWords.Way(new(0, 0), new(east * 1_000, south * 1_000)));

    [Fact]
    public void The_picture_of_the_ground_opens_the_rich_part_first()
    {
        var town = new SmallTown(ground: (_, _) => Ground.Stone, zones: (c, _) => (1, 20 + c));
        var zone = town.Deposit(1, 1_000);
        var picture = new DugPicture(town.World);
        (int Used, int Rich) At(int c) => (picture.Pixels[c * 2], picture.Pixels[(c * 2) + 1]);
        Assert.Equal(((0, 53), (0, 209)), (At(1), At(62)));
        Assert.False(picture.Refresh(town.World));

        town.World.Set(zone, town.World.Get<Deposit>(zone) with { Left = 700 });
        Assert.True(picture.Refresh(town.World));
        Assert.Equal(30, picture.Used(1));
        Assert.Equal((255, 0), (At(62).Used, At(1).Used));

        // The player sees that a rest is still there.
        town.World.Set(zone, town.World.Get<Deposit>(zone) with { Left = 150 });
        picture.Refresh(town.World);
        Assert.Equal((255, 0), (At(62).Used, At(1).Used));
        Assert.InRange(Enumerable.Range(0, 64).Count(c => At(c).Used == 255), 45, 58);

        town.World.Set(zone, town.World.Get<Deposit>(zone) with { Left = 0 });
        picture.Refresh(town.World);
        Assert.All(Enumerable.Range(0, 64), c => Assert.Equal(255, At(c).Used));
    }
}

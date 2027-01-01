using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// Before format 55, a season had one day of 9,000 ticks.
public sealed class LongerSeasonTests
{
    private const int Day = 9_000;
    private const int OldYear = 4 * Day;
    private const int NewYear = 12 * Day;

    // The middle of the light of the autumn of year 3.
    private const long OldNow = (2 * OldYear) + (2 * Day) + 3_000;
    private const long Now = (2 * NewYear) + (6 * Day) + 3_000;

    private static World Opened(long now, params object[] components)
    {
        var world = World.Restore([], now, 1, 1, []);
        foreach (var component in components)
        {
            SaveTests.Put(world, component);
        }
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        LongerSeasons.Begin(saved);
        return saved.Build([]);
    }

    private static T After<T>(T component) where T : class => Opened(OldNow, component).All<T>().Single().Component;

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 3)]
    [InlineData(2, 6)]
    [InlineData(3, 11)] // The last day of the winter: nobody could prepare for three.
    [InlineData(4, 12)]
    public void The_city_wakes_up_in_its_season_with_time_for_the_winter(int oldDay, int day) =>
        Assert.Equal((day * Day) + 3_000, Opened((oldDay * Day) + 3_000).Now);

    [Fact]
    public void A_date_stays_in_its_season_and_a_length_stays_as_long()
    {
        Assert.Equal((11 * Day) + 5, After(new LifeLine(LifeEvent.Came, (3 * Day) + 5)).At);
        Assert.Equal((3 * NewYear) + 3_000, After(new Garment((3 * OldYear) + 3_000)).Until);
        Assert.Equal(Now + 500, After(new Hearth(OldNow + 500)).LitUntil);
        Assert.Equal(Now - Day, After(new Pile(Good.Wood, 3, OldNow - Day)).Since);
        Assert.Equal((Now - 400, -1), (After(new Mood(3, MoodReasons.None, OldNow - 400)).LowSince, After(new Mood(3, MoodReasons.None)).LowSince));
    }

    [Fact]
    public void Nobody_gets_older_and_a_work_of_two_years_stays_one()
    {
        var before = new Citizen(Sex.Male, OldNow - Body.Adulthood - (20L * Calendar.TicksPerAge), 50, 50, 50);
        Assert.Equal(Body.Age(before, OldNow), Body.Age(After(before), Now));
        Assert.Equal(long.MinValue, After(new Family(1, 2, 3)).LastBirth);
        var grave = After(new Grave(new(5, Sex.Female, 0), before.Born, Day, DeathCause.OldAge, 0, 0, Civilization.Rome, false, Grave.NoPlace));
        Assert.Equal((3 * Day, Body.Age(before, Day)), (grave.Died, grave.Age));

        var line = After(new LifeLine(LifeEvent.Worked, 5, null, null, Skill.Baking, 8, (int)(OldNow / Day) - 1));
        Assert.Equal((24, (int)(Now / Day) - 1), (line.Days, line.Last));
    }

    // The version before the longer seasons wrote this file, at noon of the first winter of a new game with no orders.
    [Fact, Trait("Time", "Long")]
    public void A_real_village_from_the_winter_of_an_older_version_lives_on_with_the_same_ages()
    {
        var world = SaveFile.Read(File.ReadAllBytes(Path.Combine(SaveTests.Here(), "winter-53-village.terra")), GameRules.Systems());
        int[] ages = [33, 38, 31, 40, 29, 24, 25, 34, 44, 33, 11, 14, 14, 12, 7];
        var people = world.All<Citizen>().Select(item => item.Entity).ToArray();
        int[] Ages() => [.. people.Select(person => Body.Age(world.Get<Citizen>(person), world.Now))];
        Assert.Equal(ages, Ages());
        Assert.Equal((Season.Winter, Calendar.DaysPerSeason - 1), (Clock.SeasonOf(world.Now), Clock.DayOfSeason(world.Now)));
        for (var i = 0; i < 2 * Day; i++)
        {
            world.Tick();
        }
        Assert.All(people, person => Assert.True(world.Has<Needs>(person)));

        // A child grows three times faster than an adult.
        Assert.All(Ages().Zip(ages), age => Assert.InRange(age.First - age.Second, 0, (3 * 2 * Day / Calendar.TicksPerAge) + 1));
    }

    [Fact]
    public void A_young_tree_keeps_its_size()
    {
        // 21,000 warm ticks of this year, and 4,000 of the autumn before the last winter.
        var since = (2 * OldYear) - Day - 4_000;
        Assert.Equal(25_000 * 1000 / 54_000, After(new Sapling(TreeKind.Pine, 900, 0, since)).Grown(Now));
    }

    // A time that a later version adds is in its own calendar, so only the fields of format 54 count.
    [Fact]
    public void The_step_knows_each_number_that_can_be_a_time()
    {
        var old = NameList.Read(File.ReadAllLines(Path.Combine(SaveTests.Here(), "format-54-names.txt")));
        string Short(Type type) => type.FullName!["Terra.Sim.".Length..];
        var fields = SaveTests.Records.SelectMany(type => type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Where(field => field.FieldType == typeof(long)).Select(field => (Kind: type.FullName!, Field: field.Name.Split('>')[0].Trim('<'), Name: $"{Short(type)}.{field.Name.Split('>')[0].Trim('<')}")))
            .Where(item => old.Any(kind => kind.Kind == item.Kind && kind.Names.Any(name => name.Split(' ')[0] == item.Field))).Select(item => item.Name);
        string[] amounts = ["Money.CoinDay.", "Money.PurseDay.", "Money.TillDay.", "Money.SitePay.", "Money.Pay.Coins", "Money.Purse.Coins", "Money.Income.", "Money.Stint.",
            "Money.Chest.Coins", "Money.Chest.Struck", "Money.Chest.Gone", "Money.Chest.Shops", "Water.Climate.Seed", "Terrain.GameChoices.Number", "History.Statistics.Year"];
        Assert.Equal([], fields.Except(LongerSeasons.Known).Where(name => !amounts.Any(name.StartsWith)));
    }
}

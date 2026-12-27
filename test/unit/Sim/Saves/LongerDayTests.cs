using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// Before format 40, a day had 6,000 ticks. A city from that time must wake up at the same hour of the same day.
public sealed class LongerDayTests
{
    private const int OldDay = 6_000;
    private const int OldYear = 4 * OldDay;

    // The middle of the afternoon in the autumn of year 3.
    private const long OldNow = (2 * OldYear) + (2 * OldDay) + 3_000;
    private const long Now = OldNow * 3 / 2;

    // A thing as the game before wrote it: the step sees the old numbers, and the world gets the new ones.
    private static World Opened(params object[] components)
    {
        var world = World.Restore([], OldNow, 1, 1, []);
        foreach (var component in components)
        {
            SaveTests.Put(world, component);
        }
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        LongerDays.Stretch(saved);
        return saved.Build([]);
    }

    private static T After<T>(T component) where T : class => Opened(component).All<T>().Single().Component;

    [Fact]
    public void The_hour_and_the_date_stay()
    {
        var world = Opened(new Grief(OldNow));
        Assert.Equal(Now, world.Now);
        Assert.Equal((Season.Autumn, 2), (Clock.SeasonOf(world.Now), (int)(world.Now / Calendar.TicksPerYear)));
        Assert.Equal(Calendar.TicksPerDay / 2, Clock.TimeOfDay(world.Now));
    }

    [Fact]
    public void What_the_calendar_counts_gets_longer_with_it()
    {
        Assert.Equal((OldNow - OldDay) * 3 / 2, After(new Grief(OldNow - OldDay)).Since);
        Assert.Equal(Now + (Calendar.TicksPerYear / 2), After(new Garment(OldNow + (OldYear / 2))).Until);
        Assert.Equal(Now + Hearth.LogTicks, After(new Hearth(OldNow + 800)).LitUntil);

        // A field is as ripe as before.
        Assert.Equal(Now - (Calendar.TicksPerDay / 4), After(new Plot(3, 80, OldNow - (OldDay / 4))).SownAt);
        Assert.Equal(Flocks.FullFleece, After(new Flock(12, new(0, 0), 5_000, OldNow, 2, 0)).Fleece);
        Assert.Equal(1_500, After(new ToolWear(Amounts.Of((Good.StoneAxe, 1_000)))).Ticks[Good.StoneAxe]);
        Assert.Equal(((int)OldNow / 2 * 3) - 1_500, After(new Table(Amounts.Of((Good.Bread, (int)OldNow - 1_000)))).Last[Good.Bread]);
    }

    [Fact]
    public void A_person_and_a_tree_keep_their_age()
    {
        var before = new Citizen(Sex.Male, OldNow - Body.Adulthood - (20 * OldYear), 50, 50, 50);
        Assert.Equal(Body.Age(before, OldNow), Body.Age(After(before), Now));
        Assert.Equal(Now - 500, After(new Family(1, 2, 3, OldNow - 500)).LastBirth);
        Assert.Equal(long.MinValue, After(new Family(1, 2, 3)).LastBirth);

        var grave = After(new Grave(new(5, Sex.Female, 0), before.Born, OldNow - OldDay, DeathCause.OldAge, 0, 0, Civilization.Rome, false, Grave.NoPlace));
        Assert.Equal(Body.Age(before, OldNow - OldDay), grave.Age);
        Assert.Equal((Now - Calendar.TicksPerDay, Grave.NoPlace), (grave.Died, grave.Laid));

        // Half of the old 54,000 warm ticks are gone.
        Assert.InRange(After(new Sapling(TreeKind.Pine, 900, 0, OldNow - 27_000 - OldDay)).Grown(Now), 420, 580);
    }

    [Fact]
    public void Who_does_something_now_goes_on_with_it()
    {
        var doing = After(new Doing(Act.Wait(100), OldNow - 40, OldNow + 60));
        Assert.Equal((Now - 40, Now + 60), (doing.Since, doing.Until));

        // Zero means "until somebody ends it", and the numbers below zero mean "never".
        Assert.Equal(0, After(new Doing(Act.Wait(100), OldNow, 0)).Until);
        Assert.Equal(-1, After(new Mood(3, MoodReasons.None)).LowSince);
    }

    // A new time in a record is in the calendar of its own version, so only the records of the old game count here.
    [Fact]
    public void The_step_knows_each_number_that_can_be_a_time()
    {
        var old = NameList.Read(File.ReadAllLines(Path.Combine(SaveTests.Here(), "format-39-names.txt")));
        var fields = SaveTests.Records.SelectMany(type => type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Where(field => field.FieldType == typeof(long)).Select(field => $"{type.FullName!["Terra.Sim.".Length..]}.{field.Name.Split('>')[0].Trim('<')}"))
            .Where(name => old.Any(kind => name.StartsWith($"{kind.Kind["Terra.Sim.".Length..]}.", StringComparison.Ordinal) && kind.Names.Any(field => name == $"{kind.Kind["Terra.Sim.".Length..]}.{field.Split(' ')[0]}")));
        string[] noTimes = ["Money.Chest.", "Money.CoinDay.", "Money.PurseDay.", "Money.Purse.", "Money.Till", "Money.SitePay.", "Money.Pay.Coins", "Water.Climate.Seed", "Terrain.GameChoices.Number"];
        Assert.Equal([], fields.Except(LongerDays.Known).Where(name => !noTimes.Any(name.StartsWith)));
    }
}

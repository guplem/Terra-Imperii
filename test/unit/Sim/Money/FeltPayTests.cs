using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Xunit;

namespace Terra.Sim.Tests.Money;

// What a family really earned against the usual pay for the same work, and what it does to the mood.
public sealed class FeltPayTests
{
    private static readonly PurseDay Usual = Day(100, 100);

    [Theory]
    [InlineData(100, 0)]
    [InlineData(80, -3)]
    [InlineData(50, -8)]
    [InlineData(10, -14)]
    [InlineData(0, -14)]
    [InlineData(120, 3)]
    [InlineData(300, 3)]
    public void The_worse_the_pay_the_worse_the_mood(int percent, int value) => Assert.Equal(value, FeltPay.Value(percent, false));

    [Fact]
    public void A_good_pay_pays_back_a_part_of_a_hard_life() => Assert.Equal((3, 6), (FeltPay.Value(120, true), FeltPay.Value(150, true)));

    // The number of the player and the chest are one thing: half of the number from half of a chest is a quarter.
    [Theory]
    [InlineData(70, 100, 70)]
    [InlineData(70, 120, 84)]
    [InlineData(70, 200, 100)]
    [InlineData(100, 200, 100)]
    [InlineData(120, 200, 120)]
    [InlineData(100, 50, 50)]
    [InlineData(50, 50, 25)]
    public void The_number_and_the_chest_count_as_one_thing(int number, int chest, int felt)
    {
        Assert.Equal(felt, FeltPay.Promise(number, chest));
        var days = Purse(Day(number, chest), Day(number, chest), Day(number, chest), Day(number, chest));
        Assert.Equal(felt, FeltPay.Of(days, 0)?.Percent);
    }

    [Fact]
    public void One_day_with_an_empty_chest_is_soon_forgiven()
    {
        var bad = Day(100, 10);
        static int Percent(params PurseDay[] days) => FeltPay.Of(Purse(days), 0)!.Value.Percent;
        Assert.InRange(FeltPay.Value(Percent(Usual, Usual, Usual, bad), false), -3, -1);
        Assert.Equal(-14, FeltPay.Value(Percent(bad, bad, bad, bad), false));
        Assert.Equal(0, FeltPay.Value(Percent(bad, bad, Usual, Usual), false));

        // A new family knows only one day, and it does not judge the city by it.
        Assert.InRange(FeltPay.Value(FeltPay.Of(new Purse(0, 0, bad, PurseDay.None), 0)!.Value.Percent, false), -4, -1);
    }

    [Fact]
    public void Who_did_no_work_has_no_opinion() => Assert.Null(FeltPay.Of(Purse(Usual, Usual, PurseDay.None, PurseDay.None), 0));

    [Fact]
    public void Cheap_goods_do_not_hide_a_low_pay()
    {
        int Mood(int pay, int? goods) => CoinMood.Of(Budget.Normal, new(goods, pay, false, false, false)).Sum(reason => reason.Value);
        Assert.Equal(CoinMood.Most, Mood(100, 28));
        Assert.Equal(-9, Mood(10, 28));
        Assert.True(Mood(50, 28) <= -4);
        for (var pay = 99; pay >= 0; pay--)
        {
            Assert.True(Mood(pay, 28) <= Mood(pay + 1, 28), $"{pay}");
            Assert.True(Mood(pay, 0) <= Mood(pay + 1, 0), $"{pay}");
        }
    }

    [Theory]
    [InlineData(50, 100, MoodCause.LowPay)]
    [InlineData(100, 50, MoodCause.LessPay)]
    [InlineData(40, 90, MoodCause.LowPay)]
    public void The_reason_names_the_number_or_the_chest(int number, int chest, MoodCause cause)
    {
        var (town, worker) = Family(Day(number, chest));
        var reasons = CoinMood.Of(town.World, worker).Where(reason => reason.Value < 0);
        Assert.Equal(cause, Assert.Single(reasons).Cause);
    }

    // Nobody leaves for a half pay, for one bad day, or while the goods cost nothing.
    [Theory]
    [InlineData(10, 3, true)]
    [InlineData(10, 1, false)]
    [InlineData(50, 3, false)]
    public void Only_nearly_no_pay_for_days_is_a_reason_to_leave(int number, int days, bool leaves)
    {
        var (town, worker) = Family([.. Enumerable.Repeat(Usual, 4 - days), .. Enumerable.Repeat(Day(number, 100), days)]);
        PayRules.Choose(town.World, 0, PaidWork.Place, BuildingType.Quarry, new(PayWay.Thing, 7 * number / 100, 0));
        Assert.Equal(leaves, FeltPay.IsUnpaid(town.World, worker));
        if (!leaves)
        {
            return;
        }
        var budget = Budget.Normal;
        foreach (var good in PriceRules.Sold)
        {
            budget = budget.With(good, 0);
        }
        CoinRules.Change(town.World, 0, chest => chest with { Budget = budget });
        Assert.False(FeltPay.IsUnpaid(town.World, worker));
        CoinRules.Change(town.World, 0, chest => chest with { Budget = Budget.Normal });

        // The city promises a normal pay, so the family stays before it has the first coin.
        PayRules.Choose(town.World, 0, PaidWork.Place, BuildingType.Quarry, PayRules.KindOf(PaidWork.Place, BuildingType.Quarry).Usual);
        Assert.False(FeltPay.IsUnpaid(town.World, worker));
    }

    [Fact]
    public void A_happy_family_with_no_pay_thinks_of_leaving_with_a_notice_and_stays_for_a_good_pay()
    {
        var (town, worker) = Family(Day(10, 100));
        PayRules.Choose(town.World, 0, PaidWork.Place, BuildingType.Quarry, new(PayWay.Thing, 0, 0));
        var home = town.Building(BuildingType.Hut, 40, 30, goods: [(Good.Bread, 20), (Good.Wood, 20)]);
        town.World.Set(worker, new Terra.Sim.Homes.Resident(home.Id));
        town.Run(MoodSystem.Interval);
        Assert.True(Mood.Of(town.World, worker) is { ThinksOfLeaving: true, Value: > Mood.Bearable });
        Assert.False(Tells());
        town.Until(Tells, PeopleProblems.BadDay + 200);
        Assert.DoesNotContain(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.Unhappy);

        PayRules.Choose(town.World, 0, PaidWork.Place, BuildingType.Quarry, PayRules.KindOf(PaidWork.Place, BuildingType.Quarry).Usual);
        town.Run(MoodSystem.Interval);
        Assert.False(Mood.Of(town.World, worker).ThinksOfLeaving);

        bool Tells() => town.World.All<Notice>().Any(item => item.Component.Kind == NoticeKind.NoPay);
    }

    // Somebody of a quarry with these last four whole days. The food of each day cost 30 coins.
    private static (SmallTown Town, Entity Worker) Family(params PurseDay[] days)
    {
        var town = new PayTown().Town;
        var worker = town.Person(30, 30);
        var quarry = town.Building(BuildingType.Quarry, 30, 40);
        town.World.Set(worker, new Terra.Sim.Work.Job(quarry.Id, true));
        town.World.Set(worker, Terra.Sim.Living.Needs.Fresh);
        CoinRules.Change(town.World, 0, chest => chest with { SaleSince = 0 });
        PurseDay[] all = days.Length == 1 ? [.. Enumerable.Repeat(days[0], 4)] : days;
        town.World.Set(worker, Purse([.. all.Select(day => day with { Food = 3_000, AtBase = Amounts.Of((Good.Bread, 3_000)) })]));
        return (town, worker);
    }

    private static PurseDay Day(int number, int chest) => new(4_000L * number / 100 * chest / 100, 0, 0) { Work = 4_000L * number / 100, Usual = 4_000 };

    // The sun just rose.
    private static Purse Purse(params PurseDay[] days) => new(10_000, 0, PurseDay.None, days[^1]) { Past = new(days) };
}

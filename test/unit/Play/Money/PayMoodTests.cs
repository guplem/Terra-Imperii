using Terra.Play.Build;
using Terra.Play.Money;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Money;

// The player reads what a pay does, before the click and after it.
public sealed class PayMoodTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new(64);
    private readonly Entity _quarry;
    private readonly Entity _worker;

    public PayMoodTests()
    {
        CoinRules.Allow(World);
        CoinRules.Change(World, 0, chest => chest with { PaySince = 0, SaleSince = 0, Coins = 10_000_000 });
        _quarry = _town.Building(BuildingType.Quarry, 30, 30);
        _worker = _town.Person(30, 40);
        World.Set(_worker, new Job(_quarry.Id));
    }

    private World World => _town.World;

    private void Earn(int number, int chest)
    {
        var day = new PurseDay(40L * number * chest / 100, 0, 0) { Work = 40L * number, Usual = 4_000, Food = 3_000, AtBase = Terra.Sim.Goods.Amounts.Of((Terra.Sim.Goods.Good.Bread, 3_000)) };
        World.Set(_worker, new Purse(10_000, 0, PurseDay.None, day) { Past = new([day, day, day, day]) });
    }

    private string Meaning(int coins, int chest = 100)
    {
        CoinRules.Change(World, 0, now => now with { Percent = chest });
        return PayMood.Meaning(World, English, PaySheet.Of(World, [], _quarry)! with { Rate = new(PayWay.Thing, coins, 0) });
    }

    [Fact]
    public void The_slider_says_what_the_pay_does_before_the_click()
    {
        Assert.Equal("That is about the usual pay, so nobody complains.", Meaning(7));
        Assert.Equal("That is 57 % of the usual pay. Its people become unhappy. Who came alone goes to better paid work after two days.", Meaning(4));
        Assert.StartsWith("That is nearly nothing. Its people become very unhappy, and a family that cannot live from it leaves", Meaning(1), StringComparison.Ordinal);
        Assert.Contains("others come from work with a lower pay", Meaning(14), StringComparison.Ordinal);

        // The number is the usual one, but the chest does not give it. No other work is better then.
        Assert.Equal("That is half of the usual pay. Its people become unhappy. The chest is nearly empty and gives only 50 % of each pay.", Meaning(7, 50));
    }

    [Theory]
    [InlineData(50, 100, "Earns half of the usual pay for this work. Raise the pay of this work.")]
    [InlineData(100, 50, "Earns half of the usual pay, because the chest is nearly empty. Fill it with a tax or higher prices.")]
    [InlineData(100, 100, "")]
    public void The_panel_of_a_person_names_the_pay_and_the_way_out(int number, int chest, string words)
    {
        Earn(number, chest);
        Assert.Equal(words, PayMood.Felt(World, English, _worker));
        World.Set(_worker, Mood.Neutral with { Reasons = new(CoinMood.Of(World, _worker)) });
        Assert.Equal(words.Length > 0, PersonTroubles.Of(World, English, _worker.Id).Any(trouble => trouble.More == words));
    }

    [Fact]
    public void Who_thinks_of_leaving_because_of_the_pay_says_it()
    {
        Earn(10, 100);
        PayRules.ChooseOwn(World, 0, _quarry, new(PayWay.Thing, 0, 0));
        World.Set(_worker, new Mood(40, MoodReasons.None, 0));
        var trouble = PersonTroubles.Of(World, English, _worker.Id)[0];
        Assert.True(trouble.IsDanger);
        Assert.Contains("if the pay stays like this. Earns nearly nothing for this work. Raise the pay", trouble.More, StringComparison.Ordinal);

        World.Set(World.Create(), new Terra.Sim.Notices.Notice(NoticeKind.NoPay, Severity.Warning, new(0, 0), _worker.Id, 3, 0, 0));
        var notice = CityWords.AllNotices(World, English).Single(item => item.Key == "notice.NoPay");
        Assert.Equal("3 earn nearly nothing", notice.Line);
        Assert.Equal(StepKind.Coins, NextSteps.Of(World, English, [notice], _worker.Id)?.Kind);
    }

    [Fact]
    public void A_move_to_better_paid_work_can_be_read_at_the_person_and_at_the_place()
    {
        Assert.Equal(("", null), (PayMood.Moved(World, English, _worker), PayMood.Left(World, English, _quarry)));
        World.Set(_worker, new PayWish(_quarry.Id, 0, true));
        Assert.StartsWith("Left other work for a better pay: ", PayMood.Moved(World, English, _worker), StringComparison.Ordinal);
        Assert.Equal("1 person left for a better pay", PayMood.Left(World, English, _quarry)?.Words);
    }
}

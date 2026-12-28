using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Money;

public sealed class BudgetTests
{
    // A town that pays and sells, with these choices from the first sale on.
    private static CoinTown Town(params (CoinLever Lever, int Step)[] choices)
    {
        var town = new CoinTown(hasWork: true);
        town.UntilSale();
        foreach (var (lever, step) in choices)
        {
            town.Town.Order(new ChooseCoins(lever, step));
        }
        town.Town.Run(1);
        return town;
    }

    private static long Purses(CoinTown town) => town.World.All<Purse>().Sum(item => item.Component.Coins);

    private static double MoodFromCoins(CoinTown town) => town.World.All<Mood>()
        .Average(item => item.Component.Reasons.Items.Where(reason => CoinMood.Causes.Contains(reason.Cause)).Sum(reason => reason.Value));

    [Theory]
    [InlineData(CoinLever.Food, Good.Bread, 3, 4, 5)]
    [InlineData(CoinLever.Fuel, Good.Wood, 6, 8, 10)]
    [InlineData(CoinLever.Comfort, Good.Pot, 9, 12, 15)]
    public void A_step_of_a_price_is_a_whole_coin(CoinLever lever, Good good, int cheap, int normal, int dear)
    {
        var coins = new[] { cheap, normal, dear };
        for (var step = 0; step < coins.Length; step++)
        {
            Assert.Equal(coins[step] * CoinRules.Hundred, CoinRules.Price(good, Budget.Normal.With(lever, step)));
        }
    }

    [Fact]
    public void Each_price_of_a_home_stays_a_whole_coin()
    {
        foreach (var good in GoodKinds.All)
        {
            foreach (var step in (int[])[0, 1, 2])
            {
                Assert.Equal(0, CoinRules.Price(good, new Budget(step, step, step)) % CoinRules.Hundred);
            }
        }
    }

    [Fact]
    public void The_player_chooses_only_in_a_city_that_pays()
    {
        var town = new CoinTown(hasMarket: false);
        town.Town.Order(new ChooseCoins(CoinLever.Tax, 3));
        town.Town.Run(1);
        Assert.Equal(Budget.Normal, town.Chest.Budget);
        Assert.Contains(town.World.All<RefusedOrder>(), item => item.Component.Reason == Refusal.WrongPlace);

        town = Town((CoinLever.Tax, 3), (CoinLever.Pay, 0), (CoinLever.First, (int)WorkPart.Carry));
        Assert.Equal(new Budget(Pay: 0, Tax: 3, First: WorkPart.Carry), town.Chest.Budget);
    }

    [Fact, Trait("Time", "Long")]
    public void A_high_tax_fills_the_chest_and_lowers_the_mood()
    {
        var (free, taxed) = (Town(), Town((CoinLever.Tax, 3)));
        free.Days(6);
        taxed.Days(6);
        Assert.True(taxed.Chest.Coins > free.Chest.Coins, $"{taxed.Chest.Coins} is not more than {free.Chest.Coins}.");
        Assert.True(Purses(taxed) < Purses(free));
        Assert.True(MoodFromCoins(taxed) <= MoodFromCoins(free) - 8);
        Assert.True(taxed.Chest.Yesterday.Tax > 0);
        Assert.Equal(CoinRules.All(taxed.World), taxed.Chest.Struck - taxed.Chest.Gone);
    }

    [Fact]
    public void With_no_tax_and_no_comforts_the_purses_grow_until_the_pay_is_short()
    {
        var town = Town((CoinLever.Pay, 3));
        var before = Purses(town);

        // Each new family brings new coins, so the homes are full first.
        town.Days(8);
        CoinRules.Change(town.World, Ownership.FirstCity, chest => chest with { Coins = 75_000 });
        var (foretold, hasNotice) = (0, false);
        for (var day = 0; day < 40 && town.Chest.Percent == 100; day++)
        {
            foretold = Math.Max(foretold, town.Chest.ShortIn);
            hasNotice |= town.World.All<Notice>().Any(item => item.Component.Kind == NoticeKind.ChestFalls);
            town.Days(1);
        }
        Assert.True(town.Chest.Percent < 100);

        // The city knew it some days before.
        Assert.True(foretold >= 2);
        Assert.True(hasNotice);
        Assert.True(Purses(town) > before);
    }

    [Fact]
    public void Dear_goods_and_low_pay_lower_the_mood_and_bring_fewer_families()
    {
        var (normal, hard) = (Town(), Town((CoinLever.Food, 2), (CoinLever.Fuel, 2), (CoinLever.Pay, 0)));
        normal.Days(3);
        hard.Days(3);
        normal.Bake(300);
        hard.Bake(300);
        Assert.True(MoodFromCoins(hard) <= MoodFromCoins(normal) - 8);
        Assert.InRange(MigrationSystem.Chance(hard.World, 0), 1, MigrationSystem.Chance(normal.World, 0) / 2);
        Assert.True(hard.World.All<Needs>().Count >= 12);
    }

    [Fact]
    public void Money_alone_makes_nobody_leave_and_nobody_very_happy()
    {
        foreach (var budget in All())
        {
            foreach (var isShort in (bool[])[false, true])
            {
                var sum = CoinMood.Of(budget, isShort, new(true, true, true, true)).Sum(reason => reason.Value);
                Assert.InRange(sum, Mood.VeryLow + 1, CoinMood.Most);
            }
        }
    }

    [Fact]
    public void The_pay_follows_its_step()
    {
        var (low, high) = (Town((CoinLever.Pay, 0)), Town((CoinLever.Pay, 2)));
        low.Days(2);
        high.Days(2);
        Assert.InRange(low.Chest.Yesterday.Paid * 100 / high.Chest.Yesterday.Paid, 55, 80);
        Assert.Equal(32, CoinRules.DayPay * CoinRules.PayPercent(low.World) / 100);
        Assert.Equal(48, CoinRules.DayPay * CoinRules.PayPercent(high.World) / 100);
    }

    [Fact, Trait("Time", "Long")]
    public void A_look_into_the_future_changes_nothing()
    {
        var town = Town();
        town.Days(4);
        var before = town.World.StateHash();
        var year = CoinYear.Of(town.World);
        foreach (var budget in All())
        {
            Assert.NotNull(year.With(budget));
        }
        Assert.Equal(before, town.World.StateHash());
    }

    [Fact, Trait("Time", "Long")]
    public void The_forecast_says_what_then_happens()
    {
        var town = Town();
        town.Days(4);
        var year = CoinYear.Of(town.World);
        var (same, taxed) = (year.With(Budget.Normal)!, year.With(Budget.Normal with { Tax = 3 })!);
        Assert.True(taxed.Chest > same.Chest);
        Assert.True(taxed.Mood < same.Mood);
        town.Town.Order(new ChooseCoins(CoinLever.Tax, 3));
        town.Days(4);

        // The people do not live the same year twice, but the direction and the size are right.
        Assert.InRange(town.Chest.Coins, taxed.Chest * 7 / 10, taxed.Chest * 13 / 10);
        Assert.True(Math.Abs(town.Chest.Coins - taxed.Chest) < Math.Abs(town.Chest.Coins - same.Chest));
    }

    // Else the city would see a year with no work after each wedding.
    [Fact, Trait("Time", "Long")]
    public void The_days_of_a_family_go_on_after_a_wedding()
    {
        var town = Town();
        town.Days(4);
        long Known() => town.World.All<Purse>().Sum(item => item.Component.At(town.World.Now).Past.Items.Sum(day => day.Work));
        var (wife, man) = town.Couples[0];
        var (before, coins) = (Known(), CoinRules.All(town.World));
        Terra.Sim.Money.Purses.Marry(town.World, wife, man, () => town.World.Remove<Family>(wife));
        Assert.InRange(Known(), before * 99 / 100, before);
        Assert.Equal(coins, CoinRules.All(town.World));
        Assert.All(town.World.All<Purse>(), item => Assert.InRange(item.Component.Past.Items.Count, 0, Calendar.DaysPerYear));
    }

    [Fact]
    public void A_full_chest_can_give_a_feast()
    {
        var town = Town();
        CoinRules.Change(town.World, 0, chest => chest with { Coins = 0 });
        Assert.Equal(Refusal.NotEnoughCoins, CityFeast.Check(town.World));
        CoinRules.Change(town.World, 0, chest => chest with { Coins = 500_000 });
        Assert.Equal(Refusal.None, CityFeast.Check(town.World));
        var all = CoinRules.All(town.World);
        town.Town.Order(new HoldFeast());
        town.Town.Run(1);
        Assert.Equal(all, CoinRules.All(town.World));
        Assert.Equal(CityFeast.Cost(town.World), town.Chest.Today.Feast);
        Assert.Equal(Refusal.TooSoon, CityFeast.Check(town.World));
        town.Days(2);
        Assert.Contains(town.World.All<Mood>(), item => item.Component.Reasons.Items.Any(reason => reason.Cause == MoodCause.Feast));
    }

    [Fact]
    public void The_chest_tells_of_its_riches_only_after_a_year()
    {
        var town = Town((CoinLever.Tax, 2), (CoinLever.Pay, 0));
        bool Tells() => town.World.All<Notice>().Any(item => item.Component.Kind == NoticeKind.ChestFull);
        town.Days(2);
        Assert.Equal(Refusal.None, CityFeast.Check(town.World));
        Assert.False(Tells());
        town.Days(3);
        Assert.True(Tells());
        town.Town.Order(new HoldFeast());
        town.Town.Run(200);
        Assert.False(Tells());
    }

    [Fact]
    public void The_work_that_comes_first_pays_a_quarter_more()
    {
        var (normal, gather) = (Town(), Town((CoinLever.First, (int)WorkPart.Gather)));
        normal.Days(4);
        gather.Days(4);
        Assert.True(Share(gather) > Share(normal) * 11 / 10, $"{Share(gather)} against {Share(normal)}");

        static long Share(CoinTown town) => town.Chest.Past.Items.TakeLast(3).Sum(day => day.Made) * 1_000 / town.Chest.Past.Items.TakeLast(3).Sum(day => day.Paid);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(120)]
    public void The_work_that_comes_first_gets_more_people(int people)
    {
        var adults = people * 2 / 3;
        var usual = StoreWork.LeastFree(people, adults, 0);
        Assert.True(StoreWork.LeastFree(people, adults, 0, WorkPart.Gather) < usual);
        Assert.True(StoreWork.LeastFree(people, adults, 0, WorkPart.Build) > usual);
        Assert.Equal(usual, StoreWork.LeastFree(people, adults, 0, WorkPart.Carry));
        var waiting = new StoreWait { Ticks = people * 20, HasLoad = true };
        Assert.True(StoreWork.People(waiting, 8, WorkPart.Carry) > StoreWork.People(waiting, 8));
    }

    private static IEnumerable<Budget> All() =>
        from food in Enumerable.Range(0, 3)
        from fuel in Enumerable.Range(0, 3)
        from comfort in Enumerable.Range(0, 3)
        from pay in Enumerable.Range(0, 3)
        from tax in Enumerable.Range(0, 4)
        select new Budget(food, fuel, comfort, pay, tax);
}

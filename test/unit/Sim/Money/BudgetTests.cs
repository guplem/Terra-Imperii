using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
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

    private static double InChest(CoinTown town) => town.Chest.Coins / (double)CoinRules.All(town.World);

    private static double MoodFromCoins(CoinTown town) => town.World.All<Mood>()
        .Average(item => item.Component.Reasons.Items.Where(reason => CoinMood.Causes.Contains(reason.Cause)).Sum(reason => reason.Value));

    [Theory]
    [InlineData(CoinLever.Food, Good.Bread, 3, 4, 5)]
    [InlineData(CoinLever.Fuel, Good.Wood, 6, 8, 10)]
    [InlineData(CoinLever.Comfort, Good.Pot, 12, 16, 20)]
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

        town = Town((CoinLever.Tax, 3), (CoinLever.Fuel, 0));
        Assert.Equal(new Budget(Fuel: 0, Tax: 3), town.Chest.Budget);
    }

    [Fact, Trait("Time", "Long")]
    public void A_high_tax_fills_the_chest_and_lowers_the_mood()
    {
        var (free, taxed) = (Town(), Town((CoinLever.Tax, 3)));
        free.Days(6);
        taxed.Days(6);

        // Each family that comes brings new coins, and the towns do not get the same number of families. So the part of all coins counts.
        Assert.True(InChest(taxed) > InChest(free) + 0.05, $"{InChest(taxed):F2} is not more than {InChest(free):F2}.");
        Assert.True(Purses(taxed) < Purses(free));
        Assert.True(MoodFromCoins(taxed) <= MoodFromCoins(free) - 8);
        Assert.True(taxed.Chest.Yesterday.Tax > 0);
        Assert.Equal(CoinRules.All(taxed.World), taxed.Chest.Struck - taxed.Chest.Gone);
    }

    [Fact]
    public void With_no_tax_and_no_comforts_the_purses_grow_until_the_pay_is_short()
    {
        var town = Town();
        PayAll(town, 140);
        var before = Purses(town);

        // Each new family brings new coins, so the homes are full first.
        town.Days(7);
        CoinRules.Change(town.World, Ownership.FirstCity, chest => chest with { Coins = 200_000 });
        var (foretold, hasNotice) = (0, false);
        for (var day = 0; day < 40 && town.Chest.Percent >= 100; day++)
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
        var (normal, hard) = (Town(), Town((CoinLever.Food, 2), (CoinLever.Fuel, 2)));
        PayAll(hard, 70);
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
                foreach (var pay in (int[])[0, 90, 100, 500])
                {
                    var sum = CoinMood.Of(budget, isShort, new(true, true, true, true, pay)).Sum(reason => reason.Value);
                    Assert.InRange(sum, Mood.VeryLow + 1, CoinMood.Most);
                }
            }
        }
    }

    [Fact]
    public void The_mood_follows_the_numbers_of_the_player()
    {
        var (low, high) = (Town(), Town());
        PayAll(low, 60);
        PayAll(high, 150);
        low.Days(2);
        high.Days(2);
        Assert.InRange(low.Chest.Yesterday.Paid * 100 / high.Chest.Yesterday.Paid, 25, 60);
        Assert.Contains(low.World.All<Mood>(), item => item.Component.Reasons.Items.Any(reason => reason is { Cause: MoodCause.LowPay, Value: -5 }));
        Assert.Contains(high.World.All<Mood>(), item => item.Component.Reasons.Items.Any(reason => reason is { Cause: MoodCause.GoodPay, Value: 3 }));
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
        // The forecast plays the last days again. In winter the next days are most like them, because the season has just begun.
        town.Days(8);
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

    // The chest pays more as soon as a whole year of pay is known, and the forecast must see that coming.
    [Fact, Trait("Time", "Long")]
    public void The_forecast_knows_that_a_very_full_chest_pays_more()
    {
        var town = Town();
        town.Days(7);
        CoinRules.Change(town.World, 0, chest => chest with { Coins = chest.Coins + 1_500_000, Struck = chest.Struck + 1_500_000 });
        var year = CoinYear.Of(town.World).With(Budget.Normal)!;
        Assert.True(year.Percent > 100);
        town.Days(Budget.Days);
        Assert.True(town.Chest.Percent > 100);
        Assert.InRange(town.Chest.Coins, year.Chest * 8 / 10, year.Chest * 12 / 10);
    }

    // A low number of the player in a city with a full chest: people get their usual coins, so nobody says that the pay is low.
    [Theory]
    [InlineData(70, 100, 70)]
    [InlineData(70, 120, 84)]
    [InlineData(70, 200, 100)]
    [InlineData(100, 200, 100)]
    [InlineData(120, 200, 120)]
    [InlineData(100, 50, 100)]
    public void A_full_chest_makes_good_a_low_number(int pay, int part, int felt) => Assert.Equal(felt, CoinMood.PercentOf(pay, 100, part));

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
    public void The_chest_tells_of_its_riches_only_after_four_days()
    {
        var town = Town((CoinLever.Tax, 2));
        PayAll(town, 80);

        // The first summer has long days of work and sells no wood, so a chest of the usual size is not rich for four days.
        CoinRules.Change(town.World, 0, chest => chest with { Coins = chest.Coins * 3, Struck = chest.Struck + (chest.Coins * 2) });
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

    // Each number of the city moves by the same part.
    private static void PayAll(CoinTown town, int percent)
    {
        int Of(int coins) => coins * percent / 100;
        // Only what stands in the town: a pay for each building of the game would change the numbers of all people who come later.
        foreach (var type in town.World.All<Building>().Select(item => item.Component.Type).Where(type => BuildingKinds.Of(type, default).Jobs > 0 || type == BuildingType.Market).Distinct().Order().ToArray())
        {
            var usual = PayRules.KindOf(PaidWork.Place, type).Usual;
            PayRules.Choose(town.World, Ownership.FirstCity, PaidWork.Place, type, usual with { Coins = Of(usual.Coins), Bring = Of(usual.Bring) });
        }
    }

    private static IEnumerable<Budget> All() =>
        from food in Enumerable.Range(0, 3)
        from fuel in Enumerable.Range(0, 3)
        from comfort in Enumerable.Range(0, 3)
        from tax in Enumerable.Range(0, 4)
        select new Budget(food, fuel, comfort, tax);
}

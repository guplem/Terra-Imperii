using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Money;
using Xunit;

namespace Terra.Play.Tests.Money;

public sealed class CoinSheetTests
{
    private static readonly Texts English = Texts.Load("en");

    [Fact]
    public void The_ring_has_the_true_coins_of_yesterday()
    {
        var town = Selling();
        town.Days(3);
        var (sheet, day) = (Look(town), town.Chest.Yesterday);
        Assert.Equal(CoinWords.Whole(town.Chest.Coins), sheet.Ring.Chest);
        Assert.Equal(CoinWords.Whole(CoinRules.All(town.World) - town.Chest.Coins), sheet.Ring.Homes);
        Assert.Equal((CoinWords.Whole(day.Paid), CoinWords.Whole(day.Sold), 0), (sheet.Ring.Pay, sheet.Ring.Sales, sheet.Ring.Tax));
        Assert.True(sheet.Ring.Pay > 0 && sheet.Ring.Sales > 0);
    }

    [Fact]
    public void Each_control_shows_its_steps_in_coins()
    {
        var sheet = Look(Selling());
        Assert.Equal(["3", "4", "5"], Steps(CoinLever.Food));
        Assert.Equal(["6", "8", "10"], Steps(CoinLever.Fuel));
        Assert.Equal(["None", "2 %", "5 %", "10 %"], Steps(CoinLever.Tax));

        string[] Steps(CoinLever lever) => [.. sheet.Levers.Single(row => row.Lever == lever).Steps];
    }

    // A control for things that nobody makes is only a riddle.
    [Fact]
    public void The_price_of_comforts_shows_when_the_city_has_a_pot()
    {
        var town = Selling();
        Assert.DoesNotContain(Look(town).Levers, row => row.Lever == CoinLever.Comfort);
        var held = town.World.Get<Stock>(town.Store).Held;
        town.World.Set(town.Store, new Stock(held.With(Good.Pot, 2)));
        Assert.Equal(["12", "16", "20"], Look(town).Levers.Single(row => row.Lever == CoinLever.Comfort).Steps);
    }

    [Fact]
    public void The_page_says_how_many_families_the_city_fed_yesterday()
    {
        var town = Selling();
        Assert.DoesNotContain(Look(town).More, line => line.StartsWith("Yesterday the city gave", StringComparison.Ordinal));
        town.World.Set(FamilyUnits.HeadOf(town.World, town.Couples[0].Man), new Purse(0, town.World.Now / Calendar.TicksPerDay, PurseDay.None, PurseDay.None with { Given = 500 }));
        Assert.Contains(English["drain.Fed.families", 1], Look(town).More);
    }

    [Fact]
    public void A_click_counts_at_once_also_while_its_order_waits()
    {
        var town = Selling();
        Assert.Equal(0, Look(town).Levers.Single(row => row.Lever == CoinLever.Tax).Chosen);
        Assert.Equal(2, Look(town, [new ChooseCoins(CoinLever.Tax, 1), new ChooseCoins(CoinLever.Tax, 2)]).Levers.Single(row => row.Lever == CoinLever.Tax).Chosen);
    }

    [Theory, Trait("Time", "Long")]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_step_says_its_result_before_the_click(string language)
    {
        var town = Selling();
        var texts = Texts.Load(language);
        Assert.All(Enum.GetValues<CoinLever>(), lever => Assert.Contains(texts["budget.unknown"], CoinSheet.StepMore(town.World, texts, [], lever, 0), StringComparison.Ordinal));
        town.Days(2);
        foreach (var lever in Enum.GetValues<CoinLever>())
        {
            for (var step = 0; step < Levers.Percents(lever).Length; step++)
            {
                var more = CoinSheet.StepMore(town.World, texts, [], lever, step);
                Assert.DoesNotContain("budget.", more, StringComparison.Ordinal);
                Assert.DoesNotContain("{", more, StringComparison.Ordinal);
                Assert.True(more.Split('\n').Length >= 2, more);
            }
        }
        var high = CoinSheet.StepMore(town.World, texts, [], CoinLever.Tax, 3);
        Assert.Contains(texts["budget.mood.-2"], high, StringComparison.Ordinal);
    }

    [Fact]
    public void A_short_chest_says_the_part_of_the_pay_that_it_gives()
    {
        var town = Selling();
        town.Days(2);
        CoinRules.Change(town.World, 0, chest => chest with { Percent = 20 });
        Assert.Equal("Pay is at 20 %", Look(town).Now.Words);
    }

    // The numbers of each work are higher then, so the player must read why.
    [Fact]
    public void A_very_full_chest_says_that_all_earn_more()
    {
        var town = Selling();
        CoinRules.Change(town.World, 0, chest => chest with { Percent = 140 });
        var words = English["chest.more", 140];
        Assert.Equal(words, Look(town).More[0]);
        Assert.Contains(words, CoinWords.ChestMore(town.World, English), StringComparison.Ordinal);
        Assert.Contains(words, PayWords.More(town.World, English, PaySheet.Of(town.World, [], town.Store)!, canChoose: true), StringComparison.Ordinal);
        Assert.False(CoinWords.IsShort(town.World));
    }

    [Fact]
    public void The_page_names_the_homes_with_no_store_and_the_store_that_can_help()
    {
        var town = Selling();
        Assert.Empty(Look(town).Far.Homes);
        var home = town.Homes[0];
        town.World.Set(home, new NearShops(0, 0, 0, town.World.Now));
        var far = Look(town).Far;
        Assert.Equal([home.Id], far.Homes);
        Assert.Equal(town.Store.Id, far.Store);
        Assert.Contains("1 home", far.Words, StringComparison.Ordinal);
        Assert.Contains(English["budget.far.store"], far.More, StringComparison.Ordinal);

        // It sells already, so only another market helps.
        town.World.Set(town.Store, new Selling());
        Assert.Equal(0, Look(town).Far.Store);
        Assert.Contains(English["budget.far.market"], Look(town).Far.More, StringComparison.Ordinal);
    }

    // Another market helps nobody when the first one only lacks its seller.
    [Fact]
    public void A_place_with_no_seller_is_the_way_out_of_its_homes()
    {
        var town = Selling();
        town.World.Remove<Terra.Sim.Work.Job>(Shops.SellerOf(town.World, town.Market)!.Value);
        var far = Look(town).Far;
        Assert.NotEmpty(far.Homes);
        Assert.Equal(town.Market.Id, far.Store);
        Assert.Contains(English["budget.far.seller"], far.More, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(BuildingType.WoodCamp, "Pays 7 coins for 2 logs", "Paga 7 monedas por 2 troncos")]
    [InlineData(BuildingType.Store, "Pays 7 coins to bring a full load", "Paga 7 monedas por traer una carga completa")]
    [InlineData(BuildingType.School, "Pays 40 coins for a full day", "Paga 40 monedas por un día entero")]
    [InlineData(BuildingType.ToolBench, "Pays 7 coins for 2 tools", "Paga 7 monedas por 2 herramientas")]
    public void A_job_says_what_it_pays_for(BuildingType type, string english, string spanish)
    {
        var town = Selling();
        var place = town.Town.Building(type, 60, 70);
        Assert.Equal(english, CoinWords.Job(town.World, English, place));
        Assert.Equal(spanish, CoinWords.Job(town.World, Texts.Load("es"), place));
    }

    [Fact]
    public void A_site_says_both_numbers()
    {
        var town = Selling();
        Assert.Equal("Pays 25 coins for 5 h of the planned work, and 5 to bring a full load", CoinWords.Job(town.World, English, town.Town.Site(BuildingType.Hut, 60, 70)));
    }

    [Fact]
    public void Each_place_that_sells_has_its_day()
    {
        var town = Selling();
        town.Days(2);
        Assert.Contains(Look(town).Shops, row => row.Place == town.Market.Id && row.Coins.Day.Contains('+', StringComparison.Ordinal));
        Assert.DoesNotContain(Look(town).Shops, row => row.Place == town.Store.Id);

        // All sales are at a place or at a door.
        var atDoors = town.Chest.Yesterday.Sold - Till.Yesterday(town.World, town.Market).Sold;
        Assert.Equal(atDoors >= CoinRules.Hundred, Look(town).Elsewhere.Contains("at their doors", StringComparison.Ordinal));
    }

    [Fact]
    public void Open_sites_say_what_they_still_need()
    {
        var town = Selling();
        var sites = new OpenSites();
        Assert.Equal("", sites.Say(town.World, English));
        for (var i = 0; i < 6; i++)
        {
            town.Town.Site(BuildingType.Hut, 10 + (i * 6), 80);
        }

        // It looks at a few in each look, and the others count as these.
        sites.Look(town.World, _ => CostEstimate.Nothing);
        Assert.Contains("183", sites.Say(town.World, English), StringComparison.Ordinal);
        sites.Look(town.World, _ => null);
        sites.Look(town.World, _ => null);
        sites.Look(town.World, _ => null);
        Assert.Equal("", sites.Say(town.World, English));
    }

    [Fact]
    public void A_falling_chest_says_its_two_largest_reasons()
    {
        var town = Selling();
        town.Days(5);
        var reasons = CoinReasons.Of(town.World);
        Assert.True(reasons.Count >= 2);
        Assert.Equal(reasons.OrderByDescending(reason => reason.Coins), reasons);
        Assert.Contains(reasons, reason => reason.Drain == Drain.Saved);
        town.World.Set(town.World.Create(), new Terra.Sim.Notices.Notice(NoticeKind.ChestFalls, Severity.Warning, new Position(0, 0), 0, 3, town.World.Now, 0));
        var notice = CityWords.AllNotices(town.World, English).Single(item => item.Key == "notice.ChestFalls");
        Assert.Contains(CoinReasons.Say(town.World, English).TrimEnd('.'), notice.Text, StringComparison.Ordinal);
        Assert.InRange(notice.Line.Split(' ').Length, 1, 5);
    }

    [Fact]
    public void The_feast_says_its_price_or_why_not()
    {
        var town = Selling();
        var sheet = Look(town);
        Assert.Equal(Refusal.None, sheet.Feast.Why);
        Assert.Contains($"{CoinWords.Whole(CityFeast.Cost(town.World))}", sheet.Feast.More, StringComparison.Ordinal);
        Assert.True(Look(town, [new HoldFeast()]).Feast.IsOn);
        town.Town.Order(new HoldFeast());
        town.Town.Run(1);
        Assert.True(Look(town).Feast.IsOn);
    }

    [Fact]
    public void The_charts_show_the_chest_and_the_purses()
    {
        var town = Selling();
        town.Days(4);
        var chart = CoinChart.Of(town.World, English)!;
        Assert.Equal(2, chart.Charts[0].Lines.Count);
        Assert.True(chart.Charts[0].Lines[0].Points.Count >= 4);
        Assert.Equal(CoinWords.Whole(town.Chest.Coins), chart.Charts[0].Lines[0].Points[^1].Value);
        Assert.NotEmpty(chart.Axis);
    }

    // The words of a city are those of its people, so an Egyptian city has no coin on the page.
    [Theory]
    [InlineData("en", "coin")]
    [InlineData("es", "moneda")]
    public void An_egyptian_city_counts_grain(string language, string coin)
    {
        var town = Selling();
        Culture.Settle(town.World, Civilization.Egypt);
        town.Days(3);
        var texts = Texts.Load(language);
        var sheet = CoinSheet.Of(town.World, texts, []);
        string[] all = [sheet.Now.Words, sheet.Now.More, sheet.Outlook, sheet.Feast.More, sheet.Far.More, sheet.Slow, CoinReasons.Say(town.World, texts),
            .. sheet.More, .. Enum.GetValues<CoinLever>().Select(lever => CoinSheet.StepMore(town.World, texts, [], lever, 2))];
        Assert.All(all, text => Assert.DoesNotContain(coin, text, StringComparison.OrdinalIgnoreCase));
    }

    private static CoinTown Selling()
    {
        var town = new CoinTown(hasWork: true);
        town.UntilSale();
        return town;
    }

    private static CoinSheet Look(CoinTown town, IReadOnlyList<Order>? waiting = null) => CoinSheet.Of(town.World, English, waiting ?? []);
}

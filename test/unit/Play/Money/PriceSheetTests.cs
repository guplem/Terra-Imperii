using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Money;
using Xunit;

namespace Terra.Play.Tests.Money;

/// <summary>The prices on the page of the chest and in the panel of a store.</summary>
public sealed class PriceSheetTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly CoinTown _town = new(hasWork: true);

    public PriceSheetTests()
    {
        _town.UntilSale();
        Give(new SellHere(_town.Store.Id, true));
    }

    private World World => _town.World;

    private PriceRow City(Good good, params Order[] waiting) => PriceSheet.City(World, English, waiting).Single(row => row.Good == good);

    private PriceRow Store(Good good, params Order[] waiting) => PriceSheet.Of(World, English, waiting, _town.Store).Single(row => row.Good == good);

    private void Give(Order order)
    {
        _town.Town.Order(order);
        _town.Town.Run(1);
    }

    private void FillPurses(int coins)
    {
        foreach (var (head, purse) in World.All<Purse>())
        {
            World.Set(head, purse with { Coins = coins * CoinRules.Hundred, Today = PurseDay.None, Before = PurseDay.None });
        }
    }

    [Fact]
    public void A_store_shows_the_price_of_the_city_until_it_has_its_own()
    {
        Assert.Equal((4, false, 20, 4), (Store(Good.Bread).Coins, Store(Good.Bread).IsOwn, Store(Good.Bread).Most, Store(Good.Bread).Usual));
        Give(PriceSheet.OrderOf(Store(Good.Bread), 3));
        Give(PriceSheet.OrderOf(City(Good.Bread), 7));
        Assert.Equal((7, 3, true), (City(Good.Bread).Coins, Store(Good.Bread).Coins, Store(Good.Bread).IsOwn));
        Assert.Contains("1 store has its own price", PriceSheet.More(World, English, City(Good.Bread)), StringComparison.Ordinal);
        Give(PriceSheet.Turn(Store(Good.Bread)));
        Assert.Equal((7, false), (Store(Good.Bread).Coins, Store(Good.Bread).IsOwn));

        // A right click on the general price keeps it here.
        Give(PriceSheet.Turn(Store(Good.Bread)));
        Assert.Equal((7, true), (Store(Good.Bread).Coins, Store(Good.Bread).IsOwn));
    }

    [Fact]
    public void A_place_that_does_not_sell_shows_no_price()
    {
        Give(new SellHere(_town.Store.Id, false));
        Assert.Empty(PriceSheet.Of(World, English, [], _town.Store));
        Assert.Empty(PriceSheet.Of(World, English, [], _town.Homes[0]));
    }

    [Fact]
    public void An_order_that_waits_counts_at_once()
    {
        Assert.Equal(9, City(Good.Bread, new ChoosePrice(Good.Bread, 5), new ChoosePrice(Good.Bread, 9)).Coins);
        Assert.Equal((9, false), Store(Good.Bread, new ChoosePrice(Good.Bread, 9)) is var row ? (row.Coins, row.IsOwn) : default);
        Assert.Equal((2, true), Store(Good.Bread, new FixPrice(_town.Store.Id, Good.Bread, 2)) is var own ? (own.Coins, own.IsOwn) : default);
        Assert.False(Store(Good.Bread, new FixPrice(_town.Store.Id, Good.Bread, 2), new FreePrice(_town.Store.Id, Good.Bread)).IsOwn);
    }

    // Two people eat eight loaves in a day. So 80 coins pay them up to a price of 10.
    [Fact]
    public void The_player_reads_before_the_click_how_many_families_can_pay()
    {
        var all = World.All<Purse>().Count;
        FillPurses(80);
        World.Set(World.All<Purse>()[0].Entity, World.All<Purse>()[0].Component with { Coins = 0 });
        string Says(PriceRow row, int coins) => PriceSheet.Meaning(World, English, [], row, coins)[0];
        Assert.Equal($"{all - 1} of {all} families can pay a day of it", Says(City(Good.Bread), 10));
        Assert.Equal($"0 of {all} families can pay a day of it", Says(City(Good.Bread), 11));
        Assert.Equal($"0 of {all} families can pay a winter day of it", Says(City(Good.Wood), 40));

        // The pay of yesterday counts too, because a family buys a part of its bread in the evening.
        World.Set(World.All<Purse>()[0].Entity, World.All<Purse>()[0].Component with { Number = World.Now / Calendar.TicksPerDay, Before = PurseDay.None with { Earned = 8_000 } });
        Assert.Equal($"{all} of {all} families can pay a day of it", Says(City(Good.Bread), 10));
        Assert.Equal("Families get it for nothing", Says(City(Good.Bread), 0));
        Assert.StartsWith("Near here: ", Says(Store(Good.Bread), 10), StringComparison.Ordinal);
    }

    [Fact]
    public void A_price_that_many_families_cannot_pay_has_a_warning_after_the_click_too()
    {
        FillPurses(80);
        Assert.False(City(Good.Bread).IsTooDear);
        Give(new ChoosePrice(Good.Bread, 11));
        Assert.True(City(Good.Bread).IsTooDear && Store(Good.Bread).IsTooDear);

        // Poor families with a usual price are no fault of the price.
        Give(new ChoosePrice(Good.Bread, 4));
        FillPurses(0);
        Assert.False(City(Good.Bread).IsTooDear);
    }

    [Fact]
    public void A_price_says_what_it_does_with_the_chest_and_the_mood()
    {
        _town.Days(2);
        var lines = PriceSheet.Meaning(World, English, [], City(Good.Bread), 8);
        Assert.StartsWith("The chest then has", lines[1], StringComparison.Ordinal);
        Assert.Contains("(+", lines[1], StringComparison.Ordinal);
        Assert.EndsWith(English["budget.mood.-2"], lines[1], StringComparison.Ordinal);
        Assert.Single(PriceSheet.Meaning(World, English, [], Store(Good.Bread), 8));
    }
}

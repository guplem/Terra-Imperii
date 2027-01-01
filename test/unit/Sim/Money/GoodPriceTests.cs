using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Money;

/// <summary>The player sets the exact price of each good, for the city and for one store.</summary>
public sealed class GoodPriceTests
{
    private const int Us = Ownership.FirstCity;

    // The store sells beside the market, and both have bread.
    private static CoinTown Town(params Order[] orders)
    {
        var town = new CoinTown(hasWork: true);
        town.UntilSale();
        town.Town.Order(new SellHere(town.Store.Id, true));
        town.Town.Run(1);
        foreach (var order in orders)
        {
            town.Town.Order(order);
        }
        town.Town.Run(1);
        return town;
    }

    private static int Coins(CoinTown town, Entity place, Good good) => PriceRules.At(town.World, place, good, Us).Coins / CoinRules.Hundred;

    // Each home knows the market at so many metres, and the store at so many. All purses are empty or full.
    private static (CoinTown Town, Entity Home) Between(int toMarket, int toStore, int purse, params Order[] orders)
    {
        var town = Town(orders);
        var home = town.Homes[0];
        town.World.Set(home, new NearShops(toMarket < toStore ? town.Market.Id : town.Store.Id, toMarket < toStore ? town.Store.Id : town.Market.Id, 0, town.World.Now + 1_000_000)
        {
            FirstWay = Cost(Math.Min(toMarket, toStore)),
            SecondWay = Cost(Math.Max(toMarket, toStore)),
        });
        foreach (var (head, now) in town.World.All<Purse>())
        {
            town.World.Set(head, now with { Coins = purse * CoinRules.Hundred });
        }
        foreach (var (person, _) in town.World.All<Errand>())
        {
            town.World.Remove<Errand>(person);
        }
        return (town, home);

        static int Cost(int metres) => Shops.NearCost * metres / Shops.Near;
    }

    [Fact]
    public void Each_good_has_its_own_exact_price()
    {
        var town = Town(new ChoosePrice(Good.Bread, 7));
        Assert.Equal((7, 12, 8), (Coins(town, town.Market, Good.Bread), Coins(town, town.Market, Good.Grain), Coins(town, town.Market, Good.Wood)));
        town.Town.Order(new ChoosePrice(Good.Bread, 4));
        town.Town.Run(1);
        Assert.Equal(Budget.Normal, town.Chest.Budget);
    }

    [Fact]
    public void A_store_follows_the_city_until_the_player_sets_its_own_price()
    {
        var town = Town(new FixPrice(0, Good.Bread, 3));
        Assert.Equal(4, Coins(town, town.Store, Good.Bread));
        Give(new FixPrice(town.Store.Id, Good.Bread, 3));
        Give(new ChoosePrice(Good.Bread, 6));
        Assert.Equal((3, 6), (Coins(town, town.Store, Good.Bread), Coins(town, town.Market, Good.Bread)));
        Assert.True(PriceRules.IsOwn(town.World, town.Store, Good.Bread));

        // A store that sells nothing has no price, and it knows its old one when it opens again.
        Give(new SellHere(town.Store.Id, false));
        Assert.Equal(6, Coins(town, town.Store, Good.Bread));
        Give(new FixPrice(town.Store.Id, Good.Wood, 3));
        Give(new SellHere(town.Store.Id, true));
        Assert.Equal((3, 8), (Coins(town, town.Store, Good.Bread), Coins(town, town.Store, Good.Wood)));
        Give(new FreePrice(town.Store.Id, Good.Bread));
        Assert.Equal(6, Coins(town, town.Store, Good.Bread));
        Assert.Empty(town.World.All<Prices>());

        void Give(Order order)
        {
            town.Town.Order(order);
            town.Town.Run(1);
        }
    }

    [Fact]
    public void The_order_of_another_city_changes_no_price()
    {
        var town = Town();
        var (store, theirs) = (town.Store, new PendingOrder(0, new FixPrice(town.Store.Id, Good.Bread, 0), 1));
        Assert.False(OrderSystem.IsOwn(town.World, theirs));
        Assert.True(OrderSystem.IsOwn(town.World, theirs with { City = Us }));
        Assert.Equal(4, Coins(town, store, Good.Bread));
    }

    // A family of two brings two loaves. With a nearly empty purse, a coin is worth 131 ticks of work, and somebody walks 30 metres in
    // that time. With much money it is worth little.
    [Theory]
    [InlineData(20, 35, 8, 3, true)]
    [InlineData(20, 120, 8, 3, false)]
    [InlineData(20, 35, 3_000, 3, false)]
    [InlineData(20, 35, 8, 4, false)]
    [InlineData(20, 60, 8, 0, true)]
    [InlineData(20, 120, 40, 9, false)]
    [InlineData(120, 20, 40, 9, false)]
    public void A_cheaper_store_wins_when_it_saves_more_than_the_walk_costs(int toMarket, int toStore, int purse, int atStore, bool goesToStore)
    {
        var (town, home) = Between(toMarket, toStore, purse);
        PriceRules.ChooseOwn(town.World, town.Store, Good.Bread, atStore);
        var terms = new Terms(town.World);
        var isFirst = toStore < toMarket;
        Assert.Equal(goesToStore || (isFirst && atStore == 4) ? town.Store : town.Market, terms.ShopFor(home, Good.Bread));

        // With one price, all stores near are good, and the way from where the person is decides.
        Assert.Equal(atStore <= 4, terms.MayTake(home, town.Store, Good.Bread));
        Assert.Equal(!goesToStore, terms.MayTake(home, town.Market, Good.Bread));
        Assert.Equal(goesToStore ? atStore : 4, terms.PriceFor(home, Good.Bread).Coins / CoinRules.Hundred);
    }

    [Fact]
    public void A_family_goes_where_its_purse_is_enough()
    {
        var (town, home) = Between(20, 150, 9);
        PriceRules.Choose(town.World, Us, Good.Bread, 20);
        PriceRules.ChooseOwn(town.World, town.Store, Good.Bread, 4);
        var terms = new Terms(town.World);
        Assert.Equal(town.Store, terms.ShopFor(home, Good.Bread));
        Assert.Equal(2, terms.Affords(home, Good.Bread));
        Assert.False(terms.IsGiven(home, Good.Bread));

        // What other people take away from the cheap store is no reason to wait.
        terms = new(town.World, (store, good) => store == town.Store ? 0 : Storage.Held(town.World, store, good));
        Assert.Equal(town.Market, terms.ShopFor(home, Good.Bread));
    }

    [Fact]
    public void What_is_free_needs_no_coins()
    {
        var (town, home) = Between(20, 150, 0);
        foreach (var good in PriceRules.Sold)
        {
            PriceRules.Choose(town.World, Us, good, 0);
        }
        var terms = new Terms(town.World);
        Assert.Equal(int.MaxValue, terms.Affords(home, Good.Bread));
        Assert.False(terms.IsGiven(home, Good.Bread) || terms.IsGiven(home, Good.Wood));
        Assert.True(Comforts.HomeFor(town.World, [town.Couples[0].Wife], terms) > 1_000);
    }

    [Fact]
    public void Families_pay_the_price_of_the_store_where_they_buy()
    {
        var town = Town();
        foreach (var home in town.Homes)
        {
            town.World.Set(home, new NearShops(town.Market.Id, town.Store.Id, 0, town.World.Now + 1_000_000) { FirstWay = 10, SecondWay = 20 });
        }
        foreach (var good in PriceRules.Sold)
        {
            PriceRules.Choose(town.World, Us, good, PriceRules.Usual(good) * 2);
            PriceRules.ChooseOwn(town.World, town.Store, good, PriceRules.Usual(good) / 2);
        }
        town.Days(1);
        var before = Till.Yesterday(town.World, town.Market).Sold;
        town.Days(1);
        var (market, store) = (Till.Yesterday(town.World, town.Market), Till.Yesterday(town.World, town.Store));
        Assert.True(store.Sold > 0);
        Assert.True(market.Sold <= before && market.Sold < store.Sold, $"{market.Sold} and {store.Sold}");

        // They talk of the price that they paid, and not of the one of the city.
        Assert.Contains(town.World.All<Mood>(), item => item.Component.Reasons.Items.Any(reason => reason.Cause == MoodCause.CheapGoods));
        Assert.DoesNotContain(town.World.All<Mood>(), item => item.Component.Reasons.Items.Any(reason => reason.Cause == MoodCause.DearGoods));
        Assert.Equal(CoinRules.All(town.World), town.Chest.Struck - town.Chest.Gone);
    }

    // The highest price of all goods, in both stores: the city feeds who cannot pay.
    [Fact]
    public void Nobody_starves_beside_a_full_store_because_of_a_price()
    {
        var town = Town([.. PriceRules.Sold.Select(good => new ChoosePrice(good, PriceRules.Most(good)))]);
        var people = town.World.All<Citizen>().Select(item => item.Entity).ToArray();
        var (least, given) = (int.MaxValue, 0L);
        for (var day = 0; day < 8; day++)
        {
            town.Days(1);
            least = Math.Min(least, people.Min(person => town.World.TryGet<Needs>(person, out var needs) ? needs.Food : 0));
            given += town.Chest.Yesterday.Given;
        }
        Assert.True(given > 0);
        Assert.True(least > Needs.Urgent / 2, $"{least}");
        Assert.All(people, person => Assert.True(town.World.Has<Citizen>(person)));
    }

    [Theory]
    [InlineData(4, 8, null)]
    [InlineData(5, 8, MoodCause.DearGoods)]
    [InlineData(3, 8, MoodCause.CheapGoods)]
    [InlineData(0, 8, MoodCause.CheapGoods)]
    [InlineData(4, 20, MoodCause.DearGoods)]
    public void A_family_compares_what_it_paid_with_the_usual_price(int bread, int wood, MoodCause? cause)
    {
        var budget = Budget.Normal.With(Good.Bread, bread).With(Good.Wood, wood);
        var day = PurseDay.None with { Food = 2_000, Fuel = 1_600, AtBase = Amounts.Of((Good.Bread, 2_000), (Good.Wood, 1_600)) };
        var reasons = CoinMood.Of(budget, false, new(CoinMood.GoodsOf(budget, [day]), false, false, false));
        Assert.Equal(cause, reasons.Where(reason => reason.Cause != MoodCause.NoTax).Select(reason => (MoodCause?)reason.Cause).SingleOrDefault());
        Assert.Null(CoinMood.GoodsOf(budget, [PurseDay.None]));

        // What came from a store with its own price has nothing to do with the price of the city.
        Assert.Equal(0, CoinMood.GoodsOf(budget, [PurseDay.None with { Food = 2_000, AtOwn = Amounts.Of((Good.Bread, 2_000)) }]));
    }

    [Fact]
    public void A_better_home_moves_with_the_price_of_a_pot()
    {
        var town = Town(new ChoosePrice(Good.Pot, 20));
        Assert.Equal(100 * CoinRules.Hundred, Comforts.HomePrice(town.World, Us, 20));
    }

    [Fact]
    public void A_loaded_city_goes_on_with_the_same_prices()
    {
        var town = Town(new ChoosePrice(Good.Bread, 7));
        town.Town.Order(new FixPrice(town.Store.Id, Good.Bread, 0));
        town.Town.Run(1);
        var loaded = SavedWorld.Of(SaveFile.Payload(town.World)).Build([]);
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
        Assert.Equal(0, PriceRules.At(loaded, town.Store, Good.Bread, Us).Coins);
        Assert.True(PriceRules.IsOwn(loaded, town.Store, Good.Bread));
    }

    // Cheap food, usual wood and dear comforts of an older game.
    [Fact]
    public void The_steps_of_an_old_save_become_the_same_prices()
    {
        var saved = new SavedWorld(0, 1, 0);
        var goods = new SavedKind("Terra.Sim.Goods.Good", true);
        goods.Fields.AddRange(Enum.GetNames<Good>());
        saved.Kinds.Add(goods);
        saved.Things.Add(goods, []);
        var budget = saved.Make("Terra.Sim.Money.Budget", ("Food", 0L), ("Fuel", 1L), ("Comfort", 2L), ("Tax", 3L));
        ExactPrices.Set(saved);
        Assert.Empty(saved.Unknown);
        Assert.Equal(["Tax", "Prices"], budget.Kind.Fields);
        string Of(string field) => string.Join(' ', ((SavedAmounts)((SavedThing)((SavedThing)budget["Prices"]!)[field]!)["_of"]!).Items.Select(item => $"{item.Name}:{item.Amount}").Order());
        Assert.Equal("Berries:6 Bread:3 Clothes:50 Grain:9 Greens:6 Meat:15 Pot:20", Of("Coins"));
        Assert.Equal("Berries:1 Bread:1 Clothes:1 Grain:1 Greens:1 Meat:1 Pot:1", Of("Own"));
    }
}

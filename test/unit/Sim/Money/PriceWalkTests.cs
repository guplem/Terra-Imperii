using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Money;

/// <summary>What a family plans, what it takes at the shelf and what it pays are the same, whatever the price does on the way.</summary>
public sealed class PriceWalkTests
{
    private readonly CoinTown _town = new(hasWork: true);

    public PriceWalkTests()
    {
        _town.UntilSale();
        _town.Town.Order(new SellHere(_town.Store.Id, true));
        _town.Town.Run(1);
        foreach (var (person, _) in World.All<Errand>())
        {
            World.Remove<Errand>(person);
        }
        Near(_town.Market, _town.Store);
    }

    private World World => _town.World;

    private Entity Home => new(World.Get<Resident>(Wife).Home);

    private Entity Wife => _town.Couples[0].Wife;

    private void Near(Entity first, Entity second = default)
    {
        foreach (var home in _town.Homes)
        {
            World.Set(home, new NearShops(first.Id, second.Id, 0, World.Now + 1_000_000) { FirstWay = 100, SecondWay = 200 });
        }
    }

    private void Purses(int coins)
    {
        foreach (var (head, purse) in World.All<Purse>())
        {
            World.Set(head, purse with { Coins = coins * CoinRules.Hundred });
        }
    }

    private void Hold(Entity place, Good good, int units) => World.Set(place, new Stock(World.Get<Stock>(place).Held.With(good, units - World.Get<Stock>(place).Held[good])));

    private void Own(Good good, int coins, Entity? place = null) => PriceRules.ChooseOwn(World, place ?? _town.Store, good, coins);

    // The market near all homes is sold out. The store is too far to be one of the near ones, and its bread costs 20.
    [Fact]
    public void A_family_plans_with_the_price_of_the_store_where_it_goes()
    {
        Near(_town.Market);
        Hold(_town.Market, Good.Bread, 0);
        Own(Good.Bread, 20);
        Purses(24);
        var terms = new Terms(World);
        Assert.Equal((6, 1), (terms.Affords(Home, Good.Bread), terms.Affords(Home, Good.Bread, 0, _town.Store)));
        Assert.Equal(2_000, terms.Cost(Home, Good.Bread, 1, _town.Store));
        Assert.True(terms.CanPay(Home, _town.Store, Good.Bread, false));
        foreach (var home in _town.Homes)
        {
            Hold(home, Good.Bread, 0);
        }
        var before = _town.Chest.Today;
        UntilEmpty(() => World.All<Errand>().Any(item => IsWalk(item.Component)));
        Assert.All(World.All<Errand>().Where(item => IsWalk(item.Component)), item => Assert.Equal(1, item.Component.List is { } list ? list[Good.Bread] : item.Component.Amount));
        UntilEmpty(() => _town.Chest.Today.Food > before.Food);
        Assert.Equal(before.Given, _town.Chest.Today.Given);

        Purses(19);
        Assert.False(new Terms(World).CanPay(Home, _town.Store, Good.Bread, false));

        // The sellers fill the tables of the market again and again.
        void UntilEmpty(Func<bool> condition) => _town.Town.Until(
            () =>
            {
                Hold(_town.Market, Good.Bread, 0);
                Hold(_town.Store, Good.Bread, 80);
                return condition();
            },
            Calendar.TicksPerDay);

        bool IsWalk(Errand errand) => errand.From == _town.Store.Id && errand.Good == Good.Bread && errand.Kind is ErrandKind.Fetch or ErrandKind.Eat;
    }

    [Theory]
    [InlineData(50, Good.Bread, 20, 6, 2)]
    [InlineData(500, Good.Bread, 20, 6, 6)]
    [InlineData(0, Good.Bread, 20, 20, 8)]
    [InlineData(0, Good.Bread, 0, 20, 20)]
    [InlineData(50, Good.Pot, 80, 1, 0)]
    [InlineData(90, Good.Pot, 80, 1, 1)]
    [InlineData(50, Good.Wood, 20, 6, 2)]
    public void At_the_shelf_a_family_takes_what_its_purse_can_pay_now(int purse, Good good, int price, int planned, int takes)
    {
        Purses(purse);
        Near(_town.Store);
        World.Set(Wife, new Errand(ErrandKind.Fetch, Home.Id, _town.Store.Id, good, planned) { List = Amounts.Of((good, planned)) });
        Own(good, price);
        Assert.Equal(takes, Sales.AtShelf(World, Wife, _town.Store, good, planned));
    }

    [Fact]
    public void A_price_that_rises_during_the_walk_makes_nothing_free()
    {
        Purses(50);
        Near(_town.Store);
        World.Set(Wife, new Errand(ErrandKind.Fetch, Home.Id, _town.Store.Id, Good.Bread, 6) { List = Amounts.Of((Good.Bread, 6)) });
        Own(Good.Bread, 20);
        var given = _town.Chest.Today.Given;
        _town.Town.Until(() => Basket.Of(World, Wife)[Good.Bread] > 0, 2_000);
        Assert.Equal(2, Basket.Of(World, Wife)[Good.Bread]);
        Assert.Equal((given, 1_000), (_town.Chest.Today.Given, Sim.Money.Purses.Of(World, Wife)!.Coins));
        _town.Town.Until(() => Basket.Of(World, Wife)[Good.Bread] == 0, 2_000);
        Assert.NotEqual(_town.Store.Id, World.TryGet<Errand>(Wife, out var errand) ? errand.From : 0);
    }

    // At 80, a pot is more than these families have. They had one at the usual price.
    [Fact]
    public void The_forecast_sells_no_comfort_that_the_purse_cannot_pay()
    {
        var dear = Budget.Normal.With(Good.Pot, 80);
        var day = PurseDay.None with { Food = 2_000, Comfort = 1_600, AtBase = Amounts.Of((Good.Bread, 2_000), (Good.Pot, 1_600)) };
        Assert.Equal(day, day.WithinMeans(Budget.Normal, 0));
        Assert.Equal(day, day.WithinMeans(dear, 10_000));
        var less = day.WithinMeans(dear, 9_999);
        Assert.Equal((2_000, 0, 0), (less.Cost(dear), less.Comfort, less.AtBase[Good.Pot]));
        Assert.Equal((-4, 0), (CoinMood.GoodsOf(dear, [day]), CoinMood.GoodsOf(dear, [less])));
    }

    // Only porridge lies near the home, and grain costs three times as much as bread.
    [Fact]
    public void A_family_is_poor_when_it_cannot_pay_the_food_that_a_store_near_has()
    {
        Near(_town.Store);
        Purses(20);
        Hold(_town.Store, Good.Bread, 0);
        Hold(_town.Store, Good.Grain, 20);
        Assert.False(new Terms(World).IsPoor(Wife));
        var kept = new Terms(World).Kept(Wife, 2);
        PriceRules.Choose(World, Ownership.FirstCity, Good.Wood, 9);
        Assert.True(new Terms(World).IsPoor(Wife));
        Hold(_town.Store, Good.Bread, 20);
        Hold(_town.Store, Good.Grain, 0);
        Assert.Equal((false, 6_400), (new Terms(World).IsPoor(Wife), new Terms(World).Kept(Wife, 2)));

        // With no food in any store, all of them count, and grain feeds longer for its price.
        Hold(_town.Store, Good.Bread, 0);
        Assert.Equal((false, kept), (new Terms(World).IsPoor(Wife), new Terms(World).Kept(Wife, 2)));
    }

    [Fact]
    public void A_cheap_store_behind_a_closed_way_hides_no_other_one()
    {
        Purses(8);
        Own(Good.Bread, 1);
        Assert.Equal(_town.Store, new Terms(World).ShopFor(Home, Good.Bread));
        var terms = new Terms(World, null, (_, shop) => shop != _town.Store);
        Assert.Equal(_town.Market, terms.ShopFor(Home, Good.Bread));
        Assert.True(terms.MayTake(Home, _town.Market, Good.Bread));
    }

    // Somebody stands at the market. The family buys at the store, because it is cheaper.
    [Fact]
    public void Who_is_hungry_on_the_way_eats_where_the_family_buys()
    {
        Purses(8);
        var here = Reach.Goal(World, _town.Market);
        Assert.Equal(_town.Market, Eats());
        Own(Good.Bread, 1);
        Assert.Equal(_town.Store, Eats());

        // It is sold out, so the nearest place is good too, but never one that the purse cannot pay.
        Hold(_town.Store, Good.Bread, 0);
        Assert.Equal(_town.Market, Eats());
        Own(Good.Bread, 9, _town.Market);
        Assert.Null(Eats());

        Entity? Eats() => new Terms(World).OnTheWay(new Ways(), Wife, here, Good.Bread, false, _ => true);
    }

    [Fact]
    public void The_sale_and_its_prices_go_on_with_the_building_that_replaces_the_store()
    {
        var old = _town.Town.Building(BuildingType.Shelter, 60, 60, goods: [(Good.Bread, 5)]);
        _town.Town.Order(new SellHere(old.Id, true));
        _town.Town.Order(new FixPrice(old.Id, Good.Bread, 3));
        _town.Town.Run(1);
        Assert.True(PriceRules.IsOwn(World, old, Good.Bread));
        var sale = Shops.Sale(World, old);
        var (store, hut) = (_town.Town.Site(BuildingType.Store, 70, 70), _town.Town.Site(BuildingType.Hut, 80, 80));
        Shops.Hand(World, sale, store);
        Shops.Hand(World, sale, hut);
        Assert.False(Shops.Sells(World, store));
        World.Remove<Site>(store);
        Assert.True(Shops.Sells(World, store));
        Assert.Equal(300, PriceRules.At(World, store, Good.Bread, Ownership.FirstCity).Coins);
        Assert.False(World.Has<Selling>(hut) || World.Has<Prices>(hut));

        // The same with the order of the player.
        _town.Town.Order(new Replace(old.Id, BuildingType.Store));
        _town.Town.Until(() => !World.Has<Building>(old), 20_000);
        Assert.Equal(2, World.All<Prices>().Count);
    }

    [Fact]
    public void The_city_price_counts_for_a_family_only_when_no_store_near_is_cheaper()
    {
        Purses(40);
        foreach (var (head, purse) in World.All<Purse>())
        {
            World.Set(head, purse with { Today = PurseDay.None, Before = PurseDay.None });
        }
        var all = World.All<Purse>().Count;
        Assert.Equal((0, all), new Payers(World).Of(0, Good.Bread, 10));
        Own(Good.Bread, 5);
        Assert.Equal((all, all), new Payers(World).Of(0, Good.Bread, 10));

        // One store counts only the families that have it near, at the price of the question.
        World.Set(Home, new NearShops(_town.Market.Id, 0, 0, World.Now + 1_000_000));
        Assert.Equal((0, all - 1), new Payers(World).Of(_town.Store.Id, Good.Bread, 10));
        Assert.Equal((all - 1, all), new Payers(World).Of(0, Good.Bread, 10));
    }

    // Two people eat eight loaves in a day, and the family keeps the grain of two days: 57.6 coins.
    [Theory]
    [InlineData(73, 0)]
    [InlineData(74, 1)]
    public void A_comfort_comes_from_the_savings(int purse, int can)
    {
        Purses(purse);
        var payers = new Payers(World);
        var all = World.All<Purse>().Count;
        Assert.Equal((can * all, all), payers.Of(0, Good.Pot, 16));
        Assert.Equal((all, all), payers.Of(0, Good.Pot, 0));
    }

    [Fact]
    public void A_family_walks_farther_because_of_the_price_only_when_it_is_lower_there()
    {
        Assert.False(Shops.IsCheaperThanNear(World, Home, _town.Store, Good.Bread));
        Own(Good.Bread, 3);
        Assert.True(Shops.IsCheaperThanNear(World, Home, _town.Store, Good.Bread));
        Assert.False(Shops.IsCheaperThanNear(World, Home, _town.Market, Good.Bread));
    }

    [Theory]
    [InlineData(Good.Bread, 4, false)]
    [InlineData(Good.Bread, 5, true)]
    [InlineData(Good.Grain, 11, true)]
    [InlineData(Good.Clothes, 49, false)]
    [InlineData(Good.Clothes, 50, true)]
    public void A_small_difference_of_a_price_changes_no_mood(Good good, int coins, bool isFelt) => Assert.Equal(isFelt, CoinMood.IsFelt(good, coins));
}

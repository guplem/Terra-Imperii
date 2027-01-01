using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Money;

public sealed class CoinTests
{
    [Fact]
    public void Before_the_first_market_nobody_pays_and_nobody_earns()
    {
        var town = new CoinTown(hasMarket: false);
        town.Days(1);
        Assert.Equal(0, CoinRules.All(town.World));
        Assert.False(CoinRules.Pays(town.World));
        Assert.Empty(town.World.All<Purse>());
    }

    [Fact]
    public void The_seller_brings_the_food_for_empty_tables()
    {
        var town = new CoinTown();
        town.Town.Until(() => CoinRules.Pays(town.World), 1_000);
        var seller = Shops.SellerOf(town.World, town.Market)!.Value;
        foreach (var (person, _) in town.World.All<Citizen>().Where(item => item.Entity != seller).ToArray())
        {
            // Nobody helps.
            town.World.Set(person, new Controlled());
            town.World.Remove<Errand>(person);
        }
        town.World.Set(town.Market, Stock.Empty);
        town.Town.Until(() => town.World.TryGet<Errand>(seller, out var errand) && errand is { Kind: ErrandKind.Haul, Good: Good.Bread } && errand.To == town.Market.Id, 1_000);
    }

    [Fact]
    public void The_pay_comes_with_the_first_market_and_the_sale_a_day_later()
    {
        var town = new CoinTown();
        town.Town.Until(() => CoinRules.Pays(town.World), 1_000);
        Assert.NotNull(Shops.SellerOf(town.World, town.Market));
        Assert.Equal(6 * CoinRules.ForFamily * CoinRules.Hundred, CoinRules.All(town.World));
        Assert.All(town.Couples, couple => Assert.Equal(CoinRules.FirstPurse * CoinRules.Hundred, Purses.Of(town.World, couple.Man)!.Coins));
        Assert.False(CoinRules.Sells(town.World));

        town.Days(1);
        Assert.True(CoinRules.Sells(town.World));
        Assert.True(town.Chest.Yesterday.Paid + town.Chest.Today.Paid > 0);

        town.Days(2);
        Assert.True(town.Chest.Yesterday.Food > 0);
        Assert.True(Till.Yesterday(town.World, town.Market).Sold > 0);
        Assert.True(Till.Yesterday(town.World, town.Market).Cost > 0);
    }

    // The step of the longer day can move the sale of an old save between two beats.
    [Fact]
    public void The_sale_begins_also_between_two_beats()
    {
        var town = new CoinTown();
        town.Town.Until(() => CoinRules.Pays(town.World), 1_000);
        CoinRules.Change(town.World, 0, chest => chest with { SaleSince = chest.PaySince + MoneySystem.Beat + 50 });
        town.Town.Run(3 * MoneySystem.Beat);
        Assert.True(CoinRules.Sells(town.World));
    }

    [Fact]
    public void All_coins_of_the_world_stay_the_same_in_a_year()
    {
        var town = new CoinTown();
        town.UntilSale();
        var before = CoinRules.All(town.World) - town.Chest.Struck + town.Chest.Gone;
        Assert.Equal(0, before);
        for (var i = 0; i < Calendar.DaysPerYear; i++)
        {
            town.Days(1);
            if (i == 1)
            {
                town.Homes.Add(town.Town.Building(BuildingType.Hut, 24, 52));
                town.Couples.Add(town.Couple(28, 56));
                Deaths.Die(town.World, town.Couples[0].Man, DeathCause.OldAge);
            }
            Assert.Equal(CoinRules.All(town.World), town.Chest.Struck - town.Chest.Gone);
        }
        Assert.True(town.Chest.Struck >= 7 * CoinRules.ForFamily * CoinRules.Hundred);
    }

    // The forecast counts with four looks in a day, so the city must really look in each quarter.
    [Fact]
    public void The_city_sees_an_empty_chest_in_the_same_quarter_of_the_day()
    {
        const int quarter = Calendar.TicksPerDay / MoneySystem.LooksPerDay;
        var town = new CoinTown();
        town.UntilSale();
        town.Town.Until(() => Clock.TimeOfDay(town.World.Now) == MoneySystem.Beat, Calendar.TicksPerDay);
        Assert.Equal(100, town.Chest.Percent);
        town.Town.Until(() => { CoinRules.Change(town.World, 0, chest => chest with { Coins = 0 }); return town.Chest.Percent < 100; }, quarter);
    }

    // A city that stopped to grow has less work. Without this, all coins end in the chest, and nobody buys a comfort.
    [Theory]
    [InlineData(3, 100, 100)] // Less than a year of pay is no reason to give more.
    [InlineData(6, 100, 110)] // More than a year, in small steps.
    [InlineData(6, 150, 150)]
    [InlineData(6, 200, 190)]
    [InlineData(40, 200, 200)] // Never more than twice.
    [InlineData(3, 130, 120)] // Back in small steps too.
    [InlineData(0, 180, 10)] // An empty chest cannot wait.
    [InlineData(6, 30, 100)]
    public void A_chest_with_pay_for_more_than_a_year_pays_more(int days, int now, int part) =>
        Assert.Equal(part, PayPart.Next(now, days * 1000, 1000, 4 * 1000));

    [Fact]
    public void A_full_chest_pays_more_only_after_a_whole_year_of_pay()
    {
        var town = new CoinTown();
        town.UntilSale();
        CoinRules.Change(town.World, 0, chest => chest with { Coins = chest.Coins * 20, Struck = chest.Struck + (chest.Coins * 19) });
        town.Days(1);
        Assert.Equal(100, town.Chest.Percent);
        town.Days(Calendar.DaysPerYear);
        Assert.InRange(town.Chest.Percent, 110, 200);
        Assert.Equal(CoinRules.All(town.World), town.Chest.Struck - town.Chest.Gone);
    }

    [Fact]
    public void The_city_keeps_an_empty_chest_alive()
    {
        var town = new CoinTown();
        town.UntilSale();
        town.Town.Until(() => { town.Bake(); CoinRules.Change(town.World, 0, chest => chest with { Coins = 0 }); return CoinRules.Of(town.World)!.Percent < 100; }, Calendar.TicksPerDay);
        town.Town.Until(() => { town.Bake(); return town.Chest.Coins > 0; }, Calendar.TicksPerDay);

        // The site comes only now. Else the hut can be ready before the chest has a coin for it.
        var site = town.Town.Site(BuildingType.Hut, 60, 52);
        town.Town.Until(() => { town.Bake(); return !town.World.Has<Site>(site); }, 4 * Calendar.TicksPerDay);
        Assert.True(town.World.All<Needs>().Count >= 12);
        Assert.True(town.Chest.Coins >= 0);
        Assert.True(town.World.Get<SitePay>(site).Paid > 0);
    }

    [Fact]
    public void Empty_purses_get_city_bread_and_fill_again()
    {
        var town = new CoinTown();
        town.UntilSale();
        foreach (var (person, purse) in town.World.All<Purse>())
        {
            CoinRules.Change(town.World, 0, chest => chest with { Coins = chest.Coins + purse.Coins });
            town.World.Set(person, purse with { Coins = 0 });
        }
        town.Days(3);
        Assert.True(town.World.All<Needs>().Count >= 12);
        Assert.All(town.World.All<Needs>(), item => Assert.True(item.Component.Health > 900));
        Assert.True(town.World.All<Purse>().Sum(item => item.Component.Coins) > 0);
    }

    [Fact]
    public void A_wedding_and_a_death_divide_the_purse()
    {
        var town = new CoinTown(families: 1);
        var world = town.World;
        var (mother, father) = town.Couples[0];
        var daughter = town.Town.Person(30, 40);
        world.Set(daughter, new Family(0, mother.Id, father.Id));
        var man = town.Town.Person(31, 40);
        Purses.Give(world, father, 900);
        Purses.Give(world, man, 50);

        Purses.Marry(world, daughter, man, () =>
        {
            world.Set(daughter, new Family(man.Id, mother.Id, father.Id));
            world.Set(man, new Family(daughter.Id, 0, 0));
        });
        Assert.Equal(600, Purses.Of(world, mother)!.Coins);
        Assert.Equal(350, Purses.Of(world, daughter)!.Coins);
        Assert.Same(Purses.Of(world, daughter), Purses.Of(world, man));

        Purses.Bury(world, mother, () => world.Destroy(mother));
        Assert.Equal(600, Purses.Of(world, father)!.Coins);
        Purses.Bury(world, father, () => world.Destroy(father));
        Assert.Equal(950, Purses.Of(world, daughter)!.Coins);

        // Without children, the coins go back to the city.
        Purses.Bury(world, man, () => world.Destroy(man));
        Purses.Bury(world, daughter, () => world.Destroy(daughter));
        Assert.Equal(950, CoinRules.Of(world)!.Coins);
    }

    [Fact]
    public void A_home_far_from_each_place_that_sells_eats_for_nothing_until_a_store_near_it_opens()
    {
        var town = new CoinTown();
        town.UntilSale();
        town.World.Remove<Job>(Shops.SellerOf(town.World, town.Market)!.Value);
        var home = town.Homes[0];
        // The market is closed for this home, as if it was far.
        void Forget() => town.World.Set(home, new NearShops(0, 0, 0, town.World.Now + 100_000));
        Forget();
        Assert.False(Shops.HasNear(town.World, home));
        Assert.Null(Shops.For(town.World, home, Good.Bread));

        town.World.Remove<NearShops>(home);
        town.Town.Order(new SellHere(town.Store.Id, true));
        town.Town.Until(() => Shops.For(town.World, home, Good.Wood) == town.Store, 2_000);
        Assert.Equal(Refusal.None, Shops.Choose(town.World, town.Store, false));
        Assert.Null(Shops.For(town.World, home, Good.Wood));
    }

    [Fact]
    public void The_least_of_the_player_is_not_for_sale()
    {
        var town = new CoinTown();
        Assert.Equal(Refusal.WrongPlace, Shops.Choose(town.World, town.Store, true));
        town.UntilSale();
        town.Bake();
        Shops.Choose(town.World, town.Store, true);
        Assert.Equal(80, Shops.ForSale(town.World, town.Store, Good.Bread));
        ShelfRules.Choose(town.World, town.Store, Good.Bread, (60, 80), false);
        Assert.Equal(20, Shops.ForSale(town.World, town.Store, Good.Bread));
        Assert.Equal(0, Shops.ForSale(town.World, town.Store, Good.Stone));
    }

    [Fact]
    public void A_site_costs_the_coins_that_the_city_promised()
    {
        var town = new CoinTown();
        town.UntilSale();
        var site = town.Town.Site(BuildingType.Hut, 60, 52);
        town.Town.Until(() => { town.Bake(); return !town.World.Has<Site>(site); }, 2 * Calendar.TicksPerDay);
        town.Town.Run(WageSystem.Beat * 2);
        var (paid, promised) = (town.World.Get<SitePay>(site).Paid, SitePrices.Of(town.World, BuildingKinds.Of(BuildingType.Hut, default), CostEstimate.Nothing));
        Assert.InRange(paid, promised - 20, promised);
    }

    [Fact, Trait("Time", "Long")]
    public void A_new_building_costs_the_chest_at_least_half_of_the_shown_coins()
    {
        // The days of two towns are never the same, so several pairs count.
        const int pairs = 6;
        var (paid, shown) = (new long[pairs], 0L);
        Parallel.For(0, pairs, pair =>
        {
            var (quiet, builds) = (new CoinTown(), new CoinTown());
            foreach (var town in (CoinTown[])[quiet, builds])
            {
                for (var i = 0; i < pair; i++)
                {
                    town.World.Random.Next(2);
                }
                town.UntilSale();
            }
            var site = builds.Town.Site(BuildingType.Hut, 60, 52);
            Interlocked.Exchange(ref shown, SitePrices.Of(quiet.World, BuildingKinds.Of(BuildingType.Hut, default), CostEstimate.Nothing));
            for (var i = 0; i < 8; i++)
            {
                quiet.Days(1);
                builds.Days(1);
                paid[pair] += builds.Chest.Yesterday.Paid - quiet.Chest.Yesterday.Paid;
            }
            Assert.False(builds.World.Has<Site>(site));
        });
        Assert.True(paid.Average() >= shown / 2, $"The sites cost {string.Join(' ', paid)} more, and the plan said {shown}.");
    }

    [Fact]
    public void An_empty_market_makes_nobody_hungry()
    {
        var town = new CoinTown();
        town.UntilSale();
        for (var i = 0; i < 24; i++)
        {
            town.Bake();
            var held = town.World.Get<Stock>(town.Market).Held;
            town.World.Set(town.Market, new Stock(held.With(Good.Bread, -held[Good.Bread])));
            town.Town.Run(Calendar.TicksPerDay / 8);
        }
        var people = town.World.All<Needs>();

        // In three days of 15 minutes, some children are born. Nobody dies.
        var log = CityLog.Of(town.World);
        Assert.Equal((0, 0, 0), (log.DiedOfHunger, log.DiedOfThirst, log.DiedOfCold));
        Assert.True(people.Count >= 12);
        Assert.All(people, item => Assert.True(item.Component is { Food: > 0, Health: > 900 }));
    }
}

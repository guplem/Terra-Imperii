using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Money;

public sealed class CoinTests
{
    // Six families in a village with a well, a store, a bakery with bread, and a market.
    private sealed class CoinTown
    {
        public CoinTown(bool hasCoins = true, bool hasMarket = true, int families = 6)
        {
            Town = new SmallTown(96);
            if (hasCoins)
            {
                CoinRules.Allow(Town.World);
            }
            Town.Building(BuildingType.Well, 40, 30, goods: [(Good.Water, 8)]);
            Store = Town.Building(BuildingType.Store, 30, 44, goods: [(Good.Bread, 80), (Good.Wood, 80), (Good.Stone, 40), (Good.Straw, 12)]);
            Market = hasMarket ? Town.Building(BuildingType.Market, 44, 44, goods: [(Good.Bread, 60)]) : default;
            for (var i = 0; i < families; i++)
            {
                Homes.Add(Town.Building(BuildingType.Hut, 24 + (i * 6), 36));
                Couples.Add(Couple(26 + (i * 6), 40));
            }
        }

        public SmallTown Town { get; }

        public World World => Town.World;

        public Entity Store { get; }

        public Entity Market { get; }

        public List<Entity> Homes { get; } = [];

        public List<(Entity Wife, Entity Man)> Couples { get; } = [];

        public Chest Chest => CoinRules.Of(World)!;

        public (Entity Wife, Entity Man) Couple(int c, int r)
        {
            var (wife, man) = (Town.Person(c, r), Town.Person(c + 1, r));
            foreach (var one in (Entity[])[wife, man])
            {
                World.Set(one, Needs.Fresh);
            }
            World.Set(man, World.Get<Citizens.Citizen>(man) with { Sex = Citizens.Sex.Male });
            World.Set(wife, new Family(man.Id, 0, 0, World.Now));
            World.Set(man, new Family(wife.Id, 0, 0));
            return (wife, man);
        }

        public void Bake(int bread = 80)
        {
            var held = World.Get<Stock>(Store).Held;
            World.Set(Store, new Stock(held.With(Good.Bread, bread - held[Good.Bread]).With(Good.Wood, 80 - held[Good.Wood])));
        }

        // The bread comes from nowhere, so the test looks only at the coins.
        public void Days(int days)
        {
            for (var i = 0; i < days * 4; i++)
            {
                Bake();
                Town.Run(Calendar.TicksPerDay / 4);
            }
        }

        public void UntilSale() => Town.Until(() => CoinRules.Sells(World), 3 * Calendar.TicksPerDay);
    }

    [Fact]
    public void A_city_without_a_chest_never_sees_a_coin()
    {
        var town = new CoinTown(hasCoins: false);
        town.Days(1);
        Assert.Empty(town.World.All<Chest>());
        Assert.Empty(town.World.All<Purse>());
        Assert.Empty(town.World.All<Stint>());
        Assert.Empty(HireSystem.Workers(town.World, town.Market));
        Assert.Equal(60, town.Town.Stored(town.Market, Good.Bread));
    }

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

    [Fact]
    public void The_city_keeps_an_empty_chest_alive()
    {
        var town = new CoinTown();
        town.UntilSale();
        town.Town.Until(() => { town.Bake(); CoinRules.Change(town.World, 0, chest => chest with { Coins = 0 }); return CoinRules.Of(town.World)!.Percent < 100; }, Calendar.TicksPerDay);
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
    public void A_site_costs_the_coins_of_its_work()
    {
        var town = new CoinTown();
        town.UntilSale();
        var site = town.Town.Site(BuildingType.Hut, 60, 52);
        town.Town.Until(() => { town.Bake(); return !town.World.Has<Site>(site); }, 2 * Calendar.TicksPerDay);
        town.Town.Run(WageSystem.Beat * 2);
        var (paid, worked) = (town.World.Get<SitePay>(site).Paid, CoinRules.PayFor(town.World.Get<SiteWork>(site).Done));
        Assert.InRange(paid, worked * 8 / 10, worked * 12 / 10);
    }

    [Fact]
    public void A_new_building_costs_the_chest_at_least_half_of_the_shown_coins()
    {
        var (quiet, builds) = (new CoinTown(), new CoinTown());
        quiet.UntilSale();
        builds.UntilSale();
        var site = builds.Town.Site(BuildingType.Hut, 60, 52);
        var shown = CoinRules.PayFor(CostEstimates.Least(BuildingKinds.Of(BuildingType.Hut, default)));
        long paid = 0;
        for (var i = 0; i < 8; i++)
        {
            quiet.Days(1);
            builds.Days(1);
            paid += builds.Chest.Yesterday.Paid - quiet.Chest.Yesterday.Paid;
        }
        Assert.False(builds.World.Has<Site>(site));
        Assert.True(paid >= shown / 2, $"The site cost {paid} more, and the plan said {shown}.");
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
        Assert.Equal(12, town.World.All<Needs>().Count(item => item.Component.Food > 0 && item.Component.Health > 900));
    }
}

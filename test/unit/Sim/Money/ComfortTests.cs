using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Xunit;

namespace Terra.Sim.Tests.Money;

public sealed class ComfortTests
{
    private const int Rich = 400;

    [Fact]
    public void Each_people_has_a_short_list_and_each_good_on_it_has_a_price()
    {
        Assert.Equal([Good.Pot, Good.Clothes, Good.Meat], PeopleKinds.Of(Civilization.Rome).Comforts);
        Assert.All(PeopleKinds.Known.SelectMany(people => people.Comforts), good =>
        {
            Assert.True(GoodKinds.Of(good) is { IsComfort: true, HomePrice: > 0 }, $"{good}");
            Assert.Equal(PriceGroup.Comfort, PriceRules.GroupOf(good));
        });
    }

    [Fact]
    public void A_family_with_savings_buys_a_pot_and_clothes_and_the_coins_go_to_the_chest()
    {
        var town = Town();
        Run(town, Calendar.TicksPerDay, Rich);
        Assert.All(town.Homes, home => Assert.Equal(1, town.Town.Stored(home, Good.Pot)));
        Assert.Contains(town.Couples, pair => Garment.IsWarm(town.World, pair.Wife) && Garment.IsWarm(town.World, pair.Man));
        Assert.True(town.Chest.Today.Comfort + town.Chest.Yesterday.Comfort > 0);
        Assert.Contains(Mood.Of(town.World, town.Couples[0].Man).Reasons.Items, reason => reason is { Cause: MoodCause.Pots, Value: > 0 });
    }

    [Fact]
    public void The_first_purchase_of_the_city_is_news_one_time()
    {
        var town = new CoinTown();
        Entity? First() => town.World.All<Notice>().Where(item => item.Component.Kind == NoticeKind.FirstSale).Select(item => (Entity?)item.Entity).SingleOrDefault();
        town.UntilSale();
        Assert.Null(First());
        town.Days(1);
        var news = town.World.Get<Notice>(First()!.Value);
        Assert.InRange(news.Count, 1, 100);
        town.Days(1);
        Assert.True(First() is null || town.World.Get<Notice>(First()!.Value).Since == news.Since);
    }

    [Fact]
    public void A_family_with_coins_for_food_only_buys_no_comfort()
    {
        var town = Town();
        Run(town, Calendar.TicksPerDay, 60);
        Assert.All(town.Homes, home => Assert.Equal(0, town.Town.Stored(home, Good.Pot)));
        Assert.DoesNotContain(town.Couples, pair => Garment.IsWarm(town.World, pair.Wife) || Garment.IsWarm(town.World, pair.Man));
    }

    [Fact]
    public void A_home_far_from_each_store_that_sells_gets_no_comfort_until_a_store_near_it_sells()
    {
        var town = Town(hasMarketNear: false);
        Run(town, Calendar.TicksPerDay, Rich);
        Assert.All(town.Homes, home => Assert.Equal(0, town.Town.Stored(home, Good.Pot)));
        Assert.DoesNotContain(town.Couples, pair => Garment.IsWarm(town.World, pair.Man));

        Shops.Choose(town.World, town.Store, true);
        Run(town, Calendar.TicksPerDay, Rich, isFar: false);
        Assert.Contains(town.Homes, home => town.Town.Stored(home, Good.Pot) == 1);
    }

    [Fact]
    public void A_pot_at_home_breaks_after_a_year_and_a_pot_in_a_store_does_not()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 28, 0, (Good.Bread, 60), (Good.Pot, 1));
        var home = town.Building(BuildingType.Hut, 30, 28);
        town.World.Set(town.Person(26, 36), Needs.Fresh);
        town.Until(() => town.World.Has<Stock>(home) && town.Stored(home, Good.Pot) == 1, 6_000);
        Assert.Equal(0, town.Stored(store, Good.Pot));
        town.Run(150);
        Assert.InRange(town.World.Get<Crockery>(home).Until - town.World.Now, Crockery.Lasts - 200, Crockery.Lasts);
        town.World.Set(home, new Crockery(town.World.Now + 50));
        town.World.Set(store, new Stock(town.World.Get<Stock>(store).Held.With(Good.Pot, 1)));
        town.Until(() => town.World.TryGet<Crockery>(home, out var next) && next.Until > town.World.Now + 100, 6_000);
        Assert.Equal((0, 1), (town.Stored(store, Good.Pot), town.Stored(home, Good.Pot)));
    }

    [Fact]
    public void Who_dreams_of_warm_clothes_saves_buys_and_wears_them_and_the_life_says_it()
    {
        var town = Town();
        Run(town, Calendar.TicksPerDay / 4, 80);
        var dreamer = town.World.All<Dream>().Select(item => item.Entity).First();
        Assert.False(Garment.IsWarm(town.World, dreamer));
        var (saved, price) = Comforts.SavedFor(town.World, dreamer)!.Value;
        Assert.InRange(saved, 0, price - 1);

        Run(town, Calendar.TicksPerDay, Rich);
        Assert.True(Garment.IsWarm(town.World, dreamer));
        Assert.False(town.World.Has<Dream>(dreamer));
        Assert.Contains(Life.Of(town.World, dreamer).Lines, line => line.Event == LifeEvent.SavedForClothes);
    }

    [Fact]
    public void A_family_has_one_dream_at_a_time()
    {
        var town = Town();
        Run(town, Calendar.TicksPerDay / 4, 80);
        Assert.All(town.World.All<Dream>().GroupBy(item => FamilyUnits.HeadOf(town.World, item.Entity)), dreams => Assert.Single(dreams));
    }

    [Fact]
    public void A_better_home_costs_savings_and_the_coins_go_to_the_chest()
    {
        var town = Town();

        // New families can take one of them, because they have no home at all.
        Entity[] houses = [.. Enumerable.Range(0, 3).Select(i => town.Town.Building(BuildingType.BrickHouse, 50 + (i * 8), 60))];
        bool HasMoved() => town.Couples.Any(pair => houses.Contains(new Entity(town.World.Get<Resident>(pair.Man).Home)));
        Run(town, Calendar.TicksPerDay / 4, 60);
        Assert.False(HasMoved());
        var before = town.Chest.Today.Comfort + town.Chest.Yesterday.Comfort;
        Run(town, Calendar.TicksPerDay / 2, Rich);
        Assert.True(HasMoved());
        Assert.True(town.Chest.Today.Comfort + town.Chest.Yesterday.Comfort >= before + Comforts.HomePrice(town.World, 0, 20));
    }

    [Fact]
    public void A_wedding_keeps_the_better_home_and_a_new_family_gets_the_simplest_one()
    {
        var town = Town();
        var house = town.Town.Building(BuildingType.BrickHouse, 60, 60);
        town.Town.Building(BuildingType.Hut, 70, 60);
        var (wife, man) = town.Couple(60, 66);
        town.Town.Run(200);
        Assert.NotEqual(house.Id, town.World.Get<Resident>(wife).Home);

        // The wife has the house, and the man still lives in a hut, as after a wedding.
        town.World.Set(wife, new Resident(house.Id));
        town.Town.Run(200);
        Assert.Equal((house.Id, house.Id), (town.World.Get<Resident>(wife).Home, town.World.Get<Resident>(man).Home));
    }

    [Fact]
    public void Who_can_pay_the_clothes_now_has_no_dream()
    {
        var town = Town();
        Run(town, 50, Rich);
        foreach (var (person, _) in town.World.All<Dream>().ToArray())
        {
            town.World.Remove<Dream>(person);
        }
        Run(town, 200, Rich);
        Assert.Empty(town.World.All<Dream>());
    }

    [Fact]
    public void Before_coins_a_family_moves_to_a_better_home_for_nothing()
    {
        var town = new CoinTown(hasMarket: false);
        var house = town.Town.Building(BuildingType.BrickHouse, 60, 60);
        town.Town.Run(400);
        Assert.True(town.World.Has<Household>(house));
    }

    private static CoinTown Town(bool hasMarketNear = true)
    {
        var town = new CoinTown();
        town.UntilSale();
        Fill(town);
        if (!hasMarketNear)
        {
            Away(town);
        }
        return town;
    }

    private static void Away(CoinTown town)
    {
        foreach (var home in town.Homes)
        {
            town.World.Set(home, new NearShops(0, 0, 0, town.World.Now + 1_000_000));
        }
    }

    private static void Fill(CoinTown town)
    {
        foreach (var place in (Entity[])[town.Store, town.Market])
        {
            var held = town.World.Get<Stock>(place).Held;
            foreach (var (good, units) in ((Good, int)[])[(Good.Bread, 80), (Good.Pot, 8), (Good.Clothes, 8)])
            {
                held = held.With(good, units - held[good]);
            }
            town.World.Set(place, new Stock(place == town.Store ? held.With(Good.Wood, 80 - held[Good.Wood]) : held));
        }
    }

    // Each purse holds the same coins all the time, so only the rule of the buying decides.
    private static void Run(CoinTown town, int ticks, int coins, bool isFar = true)
    {
        var far = isFar && town.World.TryGet<NearShops>(town.Homes[0], out var near) && near.First == 0;
        for (var i = 0; i < ticks; i += 50)
        {
            Fill(town);
            if (!isFar && i == 0)
            {
                foreach (var home in town.Homes)
                {
                    town.World.Set(home, new NearShops(town.Store.Id, 0, 0, town.World.Now + 1_000_000));
                }
            }
            foreach (var (head, purse) in town.World.All<Purse>())
            {
                town.World.Set(head, purse with { Coins = coins * CoinRules.Hundred });
            }
            if (far)
            {
                Away(town);
            }
            town.Town.Run(50);
        }
    }
}

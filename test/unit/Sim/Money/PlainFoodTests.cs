using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Money;

public sealed class PlainFoodTests
{
    private static readonly Good[] Dear = [.. GoodKinds.Foods.Where(food => food != Good.Grain)];

    // The first family has these coins, and all others are rich. The goods never end, and no home has a shelf from before.
    private static CoinTown Town(params (Good Good, int Units)[] goods)
    {
        var town = new CoinTown();
        town.UntilSale();
        town.World.Set(town.Store, new Selling());
        foreach (var home in town.Homes)
        {
            town.World.Set(home, Stock.Empty);
            town.World.Remove<Table>(home);
        }
        foreach (var person in town.World.All<Citizen>().Select(item => item.Entity).ToArray())
        {
            town.World.Remove<Errand>(person);
            town.World.Set(person, Needs.Fresh);
        }
        Fill(town, goods);
        return town;
    }

    private static void Fill(CoinTown town, (Good Good, int Units)[] goods)
    {
        town.World.Set(town.Store, new Stock(Amounts.Of(goods)));
        town.World.Set(town.Market, new Stock(Amounts.Of([.. goods.Where(item => Storage.IsOnTable(town.World.Get<Building>(town.Market).Kind, item.Good))])));
    }

    private static void Give(CoinTown town, int couple, long coins)
    {
        var man = town.Couples[couple].Man;
        Purses.Give(town.World, man, coins - Purses.Of(town.World, man)!.Coins);
    }

    private static void Run(CoinTown town, long ticks, long poor, (Good, int)[] goods, Action? look = null)
    {
        for (var i = 0L; i < ticks; i += 20)
        {
            Fill(town, goods);
            Give(town, 0, poor);
            for (var couple = 1; couple < town.Couples.Count; couple++)
            {
                Give(town, couple, 900 * CoinRules.Hundred);
            }
            town.Town.Run(20);
            look?.Invoke();
        }
    }

    private static Good[] Eaten(CoinTown town, int couple) =>
        town.World.TryGet<Table>(town.Homes[couple], out var table) ? [.. GoodKinds.Foods.Where(food => table.Last[food] > 0)] : [];

    [Fact]
    public void An_empty_purse_gets_the_plainest_food_and_a_full_one_what_it_likes()
    {
        (Good, int)[] goods = [(Good.Grain, 80), (Good.Bread, 80), (Good.Meat, 80), (Good.Wood, 80)];
        var town = Town(goods);
        Run(town, Calendar.TicksPerDay * 3 / 2, 0, goods, () => Assert.All(Dear, food => Assert.Equal(0, town.Town.Stored(town.Homes[0], food))));
        Assert.Equal([Good.Grain], Eaten(town, 0));
        Assert.Contains(Good.Meat, Eaten(town, 1));
        Assert.DoesNotContain(Good.Grain, Eaten(town, 1));
        Assert.True(Purses.LivesFromCity(town.World, town.Couples[0].Man));
        Assert.False(Purses.LivesFromCity(town.World, town.Couples[1].Man));
    }

    [Fact]
    public void With_only_meat_left_an_empty_purse_gets_meat()
    {
        (Good, int)[] goods = [(Good.Meat, 80), (Good.Wood, 80)];
        var town = Town(goods);
        Run(town, Calendar.TicksPerDay, 0, goods);
        Assert.Equal([Good.Meat], Eaten(town, 0));
        Assert.True(town.World.Get<Needs>(town.Couples[0].Man).Food > 0);
    }

    [Fact]
    public void A_purse_that_cannot_pay_a_meal_for_each_keeps_its_coins()
    {
        (Good, int)[] goods = [(Good.Grain, 80), (Good.Bread, 80), (Good.Wood, 80)];
        const long few = 7 * CoinRules.Hundred;
        var town = Town(goods);
        var spent = Purses.Of(town.World, town.Couples[0].Man)!.Now(town.World.Now).Spent;
        Run(town, Calendar.TicksPerDay / 2, few, goods);
        var day = Purses.Of(town.World, town.Couples[0].Man)!.Now(town.World.Now);
        Assert.True(day.Spent <= spent, $"{day.Spent}");
        Assert.DoesNotContain(Good.Bread, Eaten(town, 0));
    }

    [Fact]
    public void A_family_with_coins_pays_also_for_the_reserve_of_the_player()
    {
        (Good, int)[] goods = [(Good.Bread, 60), (Good.Wood, 60)];
        var town = Town(goods);
        ShelfRules.Choose(town.World, town.Store, Good.Bread, (60, 80), false);
        ShelfRules.Choose(town.World, town.Market, Good.Bread, (60, 60), false);
        Assert.Null(Shops.For(town.World, town.Homes[1], Good.Bread));
        Run(town, Calendar.TicksPerDay / 2, 0, goods);
        Assert.Contains(Good.Bread, Eaten(town, 1));
        Assert.True(Purses.Of(town.World, town.Couples[1].Man)!.Now(town.World.Now).Spent + Purses.Of(town.World, town.Couples[1].Man)!.Yesterday(town.World.Now).Spent > 0);
        Assert.False(Purses.LivesFromCity(town.World, town.Couples[1].Man));

        // The reserve feeds the family with no coins too.
        Assert.Equal([Good.Bread], Eaten(town, 0));
    }

    [Fact]
    public void A_home_with_no_seller_near_gets_plain_food_too()
    {
        (Good, int)[] goods = [(Good.Grain, 80), (Good.Bread, 80), (Good.Wood, 80), (Good.Pot, 20)];
        var town = Town(goods);
        town.World.Set(town.Homes[1], new NearShops(0, 0, 0, town.World.Now + 100_000));
        Run(town, Calendar.TicksPerDay / 2, 0, goods);
        Assert.Equal(0, town.Town.Stored(town.Homes[1], Good.Bread));
        Assert.True(town.Town.Stored(town.Homes[1], Good.Grain) > 0);
        Assert.Equal(0, town.Town.Stored(town.Homes[1], Good.Pot));
    }

    [Fact]
    public void An_empty_purse_brings_its_home_through_the_winter_with_nothing_too_much()
    {
        (Good, int)[] goods = [(Good.Grain, 80), (Good.Bread, 80), (Good.Berries, 80), (Good.Meat, 80), (Good.Wood, 80), (Good.Pot, 20)];
        var town = Town(goods);
        town.Town.Until(() => Clock.SeasonOf(town.World.Now) == Season.Autumn, Calendar.TicksPerYear);
        town.World.Set(town.Homes[0], Stock.Empty);
        var (food, warmth) = (Needs.Full, Needs.Full);
        while (Clock.SeasonOf(town.World.Now) >= Season.Autumn)
        {
            Run(town, 100, 0, goods);
            foreach (var person in (Entity[])[town.Couples[0].Wife, town.Couples[0].Man])
            {
                var needs = town.World.Get<Needs>(person);
                (food, warmth) = (Math.Min(food, needs.Food), Math.Min(warmth, needs.Warmth));
            }
            var held = town.World.Get<Stock>(town.Homes[0]).Held;
            var people = town.World.Get<Household>(town.Homes[0]).People;
            Assert.True(Needs.FoodIn(held) < (people * Needs.FoodPerDay) + Needs.FoodIn(Good.Grain), $"{held}");
            Assert.True(held[Good.Wood] <= Pantry.LogsPerWinterDay, $"{held}");
            Assert.All(Dear.Append(Good.Pot), good => Assert.Equal(0, held[good]));
        }
        Assert.True(food > 0 && warmth > 0, $"{food} {warmth}");
    }
}

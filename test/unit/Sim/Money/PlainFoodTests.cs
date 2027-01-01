using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Money;

public sealed class PlainFoodTests
{
    private static readonly Good[] Dear = [.. GoodKinds.Foods.Where(food => food is not (Good.Grain or Good.Stew))];

    // The first family has these coins, and all others are rich. The goods never end, and no home has a shelf from before.
    private static CoinTown Town(params (Good Good, int Units)[] goods)
    {
        var town = new CoinTown();
        town.UntilSale();
        town.World.Set(town.Store, new Selling());

        // The city finds the near stores of each home in its next looks.
        town.Town.Run(300);
        SendStrangersAway(town);
        foreach (var home in town.Homes)
        {
            town.World.Set(home, Stock.Empty);
            town.World.Remove<Table>(home);
        }
        foreach (var person in town.World.All<Citizen>().Select(item => item.Entity).ToArray())
        {
            // Also the deed of this moment, or somebody still takes the bread of before.
            town.World.Remove<Doing>(person);
            town.World.Remove<Errand>(person);
            town.World.Remove<Basket>(person);
            town.World.Set(person, Hands.Empty);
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

    private void Run(CoinTown town, long ticks, long poor, (Good, int)[] goods)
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
            SendStrangersAway(town);
            Watch(town);
        }
    }

    // A new family would share a home and its shelf with a couple, and then nobody knows who bought what.
    private static void SendStrangersAway(CoinTown town)
    {
        var heads = town.Couples.Select(couple => FamilyUnits.HeadOf(town.World, couple.Man)).ToHashSet();
        foreach (var (person, _) in town.World.All<Citizen>().Where(item => !heads.Contains(FamilyUnits.HeadOf(town.World, item.Entity))).ToArray())
        {
            town.World.Destroy(person);
        }
    }

    private static Entity Home(CoinTown town, int couple) => new(town.World.Get<Resident>(town.Couples[couple].Man).Home);

    // The food that the two people of a couple ate or brought home. What they cook from it is no other food. A new family can live in the same home.
    private readonly Dictionary<int, HashSet<Good>> _taken = [];

    private Good[] Taken(int couple) => [.. _taken.GetValueOrDefault(couple, []).Order()];

    private void Watch(CoinTown town)
    {
        for (var couple = 0; couple < town.Couples.Count; couple++)
        {
            foreach (var person in (Entity[])[town.Couples[couple].Wife, town.Couples[couple].Man])
            {
                if (town.World.TryGet<Errand>(person, out var errand) && errand.Kind is ErrandKind.Eat or ErrandKind.Fetch)
                {
                    var goods = _taken.TryGetValue(couple, out var known) ? known : _taken[couple] = [];
                    goods.UnionWith(GoodKinds.Foods.Where(food => food != Good.Stew && (errand.Good == food || errand.List?[food] > 0)));
                }
            }
        }
    }

    [Fact]
    public void An_empty_purse_gets_the_plainest_food_and_a_full_one_what_it_likes()
    {
        (Good, int)[] goods = [(Good.Grain, 80), (Good.Bread, 80), (Good.Meat, 80), (Good.Wood, 80)];
        var town = Town(goods);
        Run(town, Calendar.TicksPerDay * 3 / 2, 0, goods);
        Assert.Equal([Good.Grain], Taken(0));
        Assert.Contains(Good.Meat, Taken(1));
        Assert.DoesNotContain(Good.Grain, Taken(1));
        Assert.True(Purses.LivesFromCity(town.World, town.Couples[0].Man));
        Assert.False(Purses.LivesFromCity(town.World, town.Couples[1].Man));
    }

    [Fact]
    public void The_plainest_food_gives_the_least_joy_and_meat_comes_last() =>
        Assert.Equal([Good.Grain, Good.Stew, Good.Greens, Good.Bread, Good.Berries, Good.Meat], GoodKinds.PlainFoods);

    [Fact]
    public void Without_grain_and_greens_an_empty_purse_gets_bread_and_no_meat()
    {
        (Good, int)[] goods = [(Good.Bread, 80), (Good.Meat, 80), (Good.Wood, 80)];
        var town = Town(goods);
        Run(town, Calendar.TicksPerDay, 0, goods);
        Assert.Equal([Good.Bread], Taken(0));
    }

    // A home has room for one piece of meat for each person, so nobody carries more there and back again.
    [Fact]
    public void Nobody_fetches_free_meat_for_a_full_shelf()
    {
        (Good, int)[] goods = [(Good.Meat, 80), (Good.Wood, 80)];
        var town = Town(goods);
        town.World.Set(Home(town, 0), new Stock(Amounts.Of((Good.Meat, 2))));
        Run(town, Calendar.TicksPerDay / 4, 0, goods);
        Assert.DoesNotContain(Good.Meat, Taken(0));
        Assert.Equal(0, Purses.Of(town.World, town.Couples[0].Man)!.Now(town.World.Now).Given);
    }

    // Grain is a large meal. Who is only a little hungry in the evening goes to bed, and not to a bush.
    [Fact]
    public void A_poor_person_who_needs_no_porridge_looks_for_no_bush_at_bedtime()
    {
        (Good, int)[] goods = [(Good.Grain, 80), (Good.Bread, 80), (Good.Wood, 80)];
        var town = Town(goods);
        town.Town.Wild(Terra.Sim.Wilds.WildType.BerryBush, 30, 40);
        town.Town.Wild(Terra.Sim.Wilds.WildType.BerryBush, 34, 40);
        while (!Clock.IsNight(town.World.Now))
        {
            Run(town, 100, 0, goods);
        }
        var man = town.Couples[0].Man;
        for (var i = 0; i < 100; i++)
        {
            town.World.Set(man, town.World.Get<Needs>(man) with { Food = 650, Water = 900, Sleep = 300 });
            Run(town, 20, 0, goods);
            Assert.False(town.World.TryGet<Errand>(man, out var errand) && errand.Kind == ErrandKind.Gather);
        }
    }

    [Fact]
    public void A_poor_home_with_some_food_still_cuts_its_winter_wood_when_no_store_has_any()
    {
        (Good, int)[] goods = [(Good.Grain, 80), (Good.Bread, 80)];
        var town = Town(goods);
        while (Clock.SeasonOf(town.World.Now) != Season.Autumn)
        {
            Run(town, 100, 0, goods);
        }
        for (var i = 0; i < 12; i++)
        {
            town.Town.Tree(24 + (i * 2), 26);
        }
        var cuts = false;
        for (var i = 0; i < 60 && !cuts; i++)
        {
            // More than half of the food of a day, and not all of it.
            town.World.Set(Home(town, 0), new Stock(Amounts.Of((Good.Grain, 2))));
            Run(town, 20, 0, goods);
            cuts = town.World.All<Errand>().Any(item => item.Component.Kind == ErrandKind.Chop && item.Component.ForHome == Home(town, 0).Id);
        }
        Assert.True(cuts);
    }

    [Fact]
    public void With_only_meat_left_an_empty_purse_gets_meat()
    {
        (Good, int)[] goods = [(Good.Meat, 80), (Good.Wood, 80)];
        var town = Town(goods);
        Run(town, Calendar.TicksPerDay, 0, goods);
        Assert.Equal([Good.Meat], Taken(0));
        Assert.True(town.World.Get<Needs>(town.Couples[0].Man).Food > 0);
    }

    [Fact]
    public void A_purse_that_cannot_pay_a_meal_for_each_keeps_its_coins()
    {
        (Good, int)[] goods = [(Good.Grain, 80), (Good.Bread, 80), (Good.Wood, 80)];
        const long few = 3 * CoinRules.Hundred;
        var town = Town(goods);
        var spent = Purses.Of(town.World, town.Couples[0].Man)!.Now(town.World.Now).Spent;
        Run(town, Calendar.TicksPerDay / 2, few, goods);
        var day = Purses.Of(town.World, town.Couples[0].Man)!.Now(town.World.Now);
        Assert.True(day.Spent <= spent, $"{day.Spent}");
        Assert.DoesNotContain(Good.Bread, Taken(0));
    }

    [Fact]
    public void A_family_with_coins_pays_also_for_the_reserve_of_the_player()
    {
        (Good, int)[] goods = [(Good.Bread, 60), (Good.Wood, 60)];
        var town = Town(goods);
        ShelfRules.Choose(town.World, town.Store, Good.Bread, (60, 80), false);
        ShelfRules.Choose(town.World, town.Market, Good.Bread, (60, 60), false);
        Assert.Null(Shops.For(town.World, Home(town, 1), Good.Bread));
        Run(town, Calendar.TicksPerDay, 0, goods);
        Assert.Contains(Good.Bread, Taken(1));
        Assert.True(Purses.Of(town.World, town.Couples[1].Man)!.Now(town.World.Now).Spent + Purses.Of(town.World, town.Couples[1].Man)!.Yesterday(town.World.Now).Spent > 0);
        Assert.False(Purses.LivesFromCity(town.World, town.Couples[1].Man));

        // The reserve feeds the family with no coins too.
        Assert.Equal([Good.Bread], Taken(0));
    }

    [Fact]
    public void A_home_with_no_seller_near_gets_plain_food_too()
    {
        (Good, int)[] goods = [(Good.Grain, 80), (Good.Bread, 80), (Good.Wood, 80), (Good.Pot, 20)];
        var town = Town(goods);
        town.World.Set(Home(town, 1), new NearShops(0, 0, 0, town.World.Now + 100_000));
        Run(town, Calendar.TicksPerDay / 2, 0, goods);
        Assert.Equal(0, town.Town.Stored(Home(town, 1), Good.Bread));
        Assert.True(town.Town.Stored(Home(town, 1), Good.Grain) > 0);
        Assert.Equal(0, town.Town.Stored(Home(town, 1), Good.Pot));
    }

    [Fact]
    public void An_empty_purse_brings_its_home_through_the_winter_with_nothing_too_much()
    {
        (Good, int)[] goods = [(Good.Grain, 80), (Good.Bread, 80), (Good.Berries, 80), (Good.Meat, 80), (Good.Wood, 80), (Good.Pot, 20)];
        var town = Town(goods);

        // From the evening before the winter to the next one. Nobody moves to another home in this time.
        while (town.World.Now < (3 * Calendar.TicksPerSeason) - (Calendar.TicksPerDay / 3))
        {
            Run(town, 100, 0, goods);
        }
        town.World.Set(Home(town, 0), Stock.Empty);

        // What the family hunts itself is no gift of the city.
        foreach (var herd in town.World.All<Terra.Sim.Herding.WildHerd>().Select(item => item.Entity).ToArray())
        {
            town.World.Destroy(herd);
        }
        var (food, warmth) = (Needs.Full, Needs.Full);
        while (town.World.Now < (3 * Calendar.TicksPerSeason) + Calendar.TicksPerDay)
        {
            Run(town, 100, 0, goods);
            foreach (var person in (Entity[])[town.Couples[0].Wife, town.Couples[0].Man])
            {
                var needs = town.World.Get<Needs>(person);
                (food, warmth) = (Math.Min(food, needs.Food), Math.Min(warmth, needs.Warmth));
            }
            var held = town.World.Get<Stock>(Home(town, 0)).Held;
            var people = town.World.Get<Household>(Home(town, 0)).People;
            Assert.True(Needs.FoodIn(held) < (people * Needs.FoodPerDay) + Needs.FoodIn(Good.Grain), $"{held}");
            Assert.True(held[Good.Wood] <= Pantry.WinterLogs, $"{held}");
            Assert.All(Dear.Append(Good.Pot), good => Assert.Equal(0, held[good]));
        }
        Assert.True(food > Needs.Urgent / 2 && warmth > Needs.Urgent / 2, $"{food} {warmth}");
    }
}

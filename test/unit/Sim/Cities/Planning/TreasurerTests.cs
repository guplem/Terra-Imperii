using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Money;
using Xunit;

namespace Terra.Sim.Tests.Cities.Planning;

// Six families with work, a store and a market. The city sells for at least one whole day.
public sealed class TreasurerTests
{
    private static readonly Character Greedy = Character.Usual.With(Trait.Greedy);
    private static readonly Character Proud = Character.Usual.With(Trait.Proud);

    private static CoinTown Town(int days = 2)
    {
        var town = new CoinTown(hasWork: true);
        town.UntilSale();
        town.Town.Until(() => town.World.Now % Calendar.TicksPerDay == 0, Calendar.TicksPerDay);
        town.Days(days);

        // In spring nobody buys firewood, so the chest needs more for the days that the forecast sees.
        CoinRules.Change(town.World, Ownership.FirstCity, chest => chest with { Coins = chest.Coins * 3 });
        return town;
    }

    /// <summary>One look at the money, and the orders that come from it.</summary>
    private static Order[] Look(SmallTown town, Character character, int every = 1)
    {
        var before = town.World.All<PendingOrder>().Count;
        new Treasurer(town.World, Ownership.FirstCity, new Mayor("test"), every, character, Ownership.All<Building>(town.World, Ownership.FirstCity)).Look();
        return [.. town.World.All<PendingOrder>().Skip(before).Select(item => item.Component.Order)];
    }

    [Fact]
    public void A_greedy_city_takes_a_tax_and_keeps_the_usual_prices_and_a_usual_one_changes_nothing()
    {
        var town = Town();
        Assert.Empty(Look(town.Town, Character.Usual));
        Assert.Equal([new ChooseTax(2)], Look(town.Town, Greedy));
        town.Town.Run(1);
        Assert.Empty(Look(town.Town, Greedy));

        // An old save can have dear goods.
        town.Town.Order(new ChoosePrice(Good.Bread, 5));
        town.Town.Run(1);
        Assert.Equal([new ChoosePrice(Good.Bread, 4)], Look(town.Town, Greedy));
    }

    [Fact]
    public void A_proud_city_pays_a_fifth_more_for_each_work()
    {
        var town = Town();
        var orders = Look(town.Town, Proud).Cast<ChoosePay>().ToArray();
        Assert.Contains(orders, order => order is { Work: PaidWork.Site, Rate.Coins: 30 });
        Assert.Contains(orders, order => order is { Work: PaidWork.Place, Type: BuildingType.WoodCamp });
        town.Town.Run(1);
        Assert.Empty(Look(town.Town, Proud));
    }

    // It reads the forecast that the player sees too.
    [Fact]
    public void A_city_with_an_empty_chest_ends_its_high_pay_and_takes_a_tax()
    {
        var town = Town();
        Look(town.Town, Proud);
        town.Town.Run(1);
        CoinRules.Change(town.World, Ownership.FirstCity, chest => chest with { Coins = 0 });
        var orders = Look(town.Town, Proud);
        Assert.Contains(orders, order => order is ChooseTax { Step: > 0 });
        Assert.Contains(orders, order => order is ChoosePay { Work: PaidWork.Site, Rate.Coins: 25 });
    }

    [Fact]
    public void A_weak_leader_looks_at_the_money_only_after_some_days()
    {
        var town = Town(1);
        var looks = new bool[4];
        for (var day = 0; day < looks.Length; day++)
        {
            looks[day] = Look(town.Town, Greedy, every: 4).Length > 0;
            town.World.All<PendingOrder>().ToList().ForEach(item => town.World.Destroy(item.Entity));
            town.Days(1);
        }
        Assert.Single(looks, true);
        Assert.Empty(Look(town.Town, Greedy, every: 0));
    }

    [Fact]
    public void Homes_with_no_market_near_get_a_store_that_sells()
    {
        var town = Town();
        Assert.Empty(Look(town.Town, Character.Usual));
        foreach (var home in town.Homes)
        {
            // The market is too far on foot.
            town.World.Set(home, new NearShops(0, 0, 0, town.World.Now));
        }
        Assert.Equal(new SellHere(town.Store.Id, true), Assert.Single(Look(town.Town, Character.Usual)));
        town.Town.Run(1);
        Assert.Empty(Look(town.Town, Character.Usual));
    }

    [Fact]
    public void The_yard_of_a_greedy_city_is_full()
    {
        var town = new SmallTown();
        var yard = town.Building(BuildingType.Yard, 30, 30);
        Assert.Empty(Look(town, Proud));
        var orders = Look(town, Greedy).Cast<FixShelf>().ToArray();
        Assert.Equal([Good.Wood, Good.Stone], orders.Select(order => order.Good));
        Assert.All(orders, order => Assert.Equal((yard.Id, 105), (order.Place, order.Least)));
        town.Run(1);
        Assert.Empty(Look(town, Greedy));
    }
}

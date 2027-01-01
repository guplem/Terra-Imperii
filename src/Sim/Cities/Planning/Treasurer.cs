using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Orders;

namespace Terra.Sim.Cities.Planning;

/// <summary>
/// Leads the money of a city with the orders of a player: tax, pay, and the stores that sell to families. Its character says what it
/// likes. Before each choice it asks the same forecast as the player, so its chest does not run dry.
/// </summary>
/// <param name="world">The world.</param>
/// <param name="city">The city.</param>
/// <param name="mayor">Who leads it.</param>
/// <param name="every">So many days lie between two looks at the money. A weak leader sees a problem late.</param>
/// <param name="character">What the city likes.</param>
/// <param name="buildings">The buildings of the city.</param>
internal sealed class Treasurer(World world, int city, Mayor mayor, int every, Character character, IReadOnlyList<(Entity Entity, Building Building)> buildings)
{
    /// <summary>The pay of a proud city, in percent of the usual one.</summary>
    private const int ProudPay = 120;

    /// <summary>A mood below this one is more important than coins.</summary>
    private const int LowMood = 15;

    /// <summary>A store sells to families when so many homes near it have no other place.</summary>
    private const int HomesForAShop = 5;

    /// <summary>A greedy city wants so much of the stone and of the wood in its yard, in percent of the room.</summary>
    private const int FullYard = 70;

    // Logs and stones lie in the open, so everybody who comes by sees the heaps. Bricks and tiles cost work, and houses need them more.
    private static readonly Good[] Heaps = [Good.Wood, Good.Stone];

    private static readonly Budget Taxed = new(Tax: 2);

    /// <summary>One look, in the first decision of a day.</summary>
    public void Look()
    {
        if (every == 0 || world.Now % Calendar.TicksPerDay >= mayor.Interval || ((world.Now / Calendar.TicksPerDay) + city) % every != 0)
        {
            return;
        }
        if (character.IsClear(Trait.Greedy))
        {
            FillTheYard();
        }
        if (!CoinRules.Sells(world, city))
        {
            return;
        }
        OpenStores();
        var (budget, pay) = Choice();
        var now = CoinRules.BudgetOf(world, city);
        if (now.Tax != budget.Tax)
        {
            Give(new ChooseTax(budget.Tax));
        }

        // A computer city keeps the usual prices. An old save can have others.
        foreach (var good in PriceRules.Sold.Where(good => now.Coins(good) != PriceRules.Usual(good)))
        {
            Give(new ChoosePrice(good, PriceRules.Usual(good)));
        }
        Pay(pay);
    }

    // What the city likes comes first, and then each step brings more coins to the chest.
    private (Budget Budget, int Pay) Choice()
    {
        var likes = character.IsClear(Trait.Greedy) && Mood.Average(world, city) >= LowMood ? Taxed : Budget.Normal;
        var pay = character.IsClear(Trait.Proud) ? ProudPay : PayPart.Usual;
        (Budget Budget, int Pay)[] steps =
        [
            (likes, pay),
            (likes, PayPart.Usual),
            .. Enumerable.Range(likes.Tax + 1, Budget.Taxes.Length - likes.Tax - 1).Select(tax => (likes with { Tax = tax }, PayPart.Usual)),
        ];
        var year = CoinYear.Of(world, city);
        var now = PayNow;
        foreach (var step in steps)
        {
            // With no whole day of sales, nobody can know more, and the city does what it likes.
            if (year.With(step.Budget, step.Pay * PayPart.Usual / now) is not { RunsDry: true })
            {
                return step;
            }
        }
        return steps[^1];
    }

    // All works follow one choice, so the pay of the sites tells it.
    private int PayNow => PayRules.Base(world, city, PaidWork.Site).Coins * PayPart.Usual / PayRules.KindOf(PaidWork.Site, default).Usual.Coins;

    private void Pay(int percent)
    {
        IEnumerable<(PaidWork Work, BuildingType Type)> works = buildings.Where(item => item.Building.Kind.Jobs > 0).Select(item => (PaidWork.Place, item.Building.Type)).Distinct()
            .Append((PaidWork.Site, default));
        foreach (var (work, type) in works)
        {
            var usual = PayRules.KindOf(work, type).Usual;
            var rate = usual with { Coins = Part(usual.Coins), Bring = Part(usual.Bring) };
            if (PayRules.Base(world, city, work, type) != rate)
            {
                Give(new ChoosePay(work, type, rate));
            }
        }

        int Part(int coins) => ((coins * percent) + 50) / 100;
    }

    private void OpenStores()
    {
        var far = buildings.Where(item => item.Building.Kind.Home is not null && world.Has<NearShops>(item.Entity) && !Shops.HasNear(world, item.Entity)).Select(item => item.Building.Entrance).ToArray();
        if (far.Length < HomesForAShop)
        {
            return;
        }
        var best = buildings.Where(item => !world.Has<Selling>(item.Entity) && Shops.CanChoose(world, item.Entity))
            .Select(item => (item.Entity, Homes: far.Count(home => Shops.Straight(home, item.Building.Entrance) <= Shops.NearCost)))
            .OrderByDescending(item => item.Homes).FirstOrDefault();
        if (best.Homes >= HomesForAShop)
        {
            Give(new SellHere(best.Entity.Id, true));
        }
    }

    // Everybody who comes by sees it: a greedy city has full yards.
    private void FillTheYard()
    {
        foreach (var (yard, _) in buildings.Where(item => item.Building.Kind.Keeps.Contains(GoodGroup.Building) && Storage.IsReady(world, item.Entity)))
        {
            foreach (var good in Heaps.Where(good => ShelfRules.CanChoose(world, yard, good) && !ShelfRules.IsOwn(world, yard, good)))
            {
                Give(new FixShelf(yard.Id, good, Storage.Capacity(world, yard, good) * FullYard / 100, ShelfRules.AsMuchAsFits));
            }
        }
    }

    private void Give(Order order) => OrderSystem.Give(world, order, 0, city);
}

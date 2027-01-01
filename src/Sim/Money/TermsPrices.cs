using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Money;

/// <summary>The prices of the stores near a home, and the choice between two of them.</summary>
internal sealed partial class Terms
{
    private readonly Dictionary<int, CoinWorth> _worth = [];
    private readonly Dictionary<int, List<(Good Food, int Price)>> _foods = [];

    // A test of each price would cost time in a city where all stores have the same ones.
    private readonly bool _hasOwn = PriceRules.HasOwn(world);

    /// <summary>
    /// The store where this home buys the good now. With the same price in all stores, it is the nearest one. Else the family
    /// counts the walk from home and back, and the time that earns the coins. A farther store wins only when it saves more than the walk costs.
    /// </summary>
    public Entity? ShopFor(Entity home, Good good) => _shops.TryGetValue((home.Id, good), out var known)
        ? known
        : _shops[(home.Id, good)] = _hasOwn ? Best(home, good) : Shops.For(world, home, good);

    private Entity? Best(Entity home, Good good)
    {
        var nearest = Shops.For(world, home, good);
        if (nearest is null || People(home) is not [var person, ..])
        {
            return nearest;
        }
        var near = world.Get<NearShops>(home);
        List<(Entity Shop, int Way, long Price)> all = [];
        foreach (var (id, way) in (ReadOnlySpan<(int, int)>)[(near.First, near.FirstWay), (near.Second, near.SecondWay), (near.Third, near.ThirdWay)])
        {
            // What other people take away now is no reason to wait, and a closed way is none either.
            var shop = new Entity(id);
            if (id != 0 && Near(home).Contains(shop) && Shops.ForSale(world, shop, good) > 0 && (available is null || available(shop, good) > 0) && (canReach is null || canReach(home, shop)))
            {
                all.Add((shop, way, At(shop, good).Coins));
            }
        }
        if (all.Count == 0)
        {
            return nearest;
        }
        if (all.TrueForAll(item => item.Price == all[0].Price))
        {
            return all[0].Shop;
        }
        if (!_worth.TryGetValue(home.Id, out var worth))
        {
            _worth[home.Id] = worth = Thrift.Worth(world, person);
        }
        var coins = GoodKinds.Of(good).IsComfort ? Savings(FamilyUnits.HeadOf(world, person)) : Coins(home);
        var (load, few) = (Load(home, person, good), good == Good.Wood ? FewLogs : 1);
        return all.OrderBy(item => coins >= item.Price * few ? 0 : 1)
            .ThenBy(item => (2L * item.Way * Land.CellSize / CostMap.Flat / Body.UsualPace) + worth.Of(item.Price * load)).First().Shop;
    }

    // What a family brings home in one walk: a shelf is half empty then.
    private int Load(Entity home, Entity person, Good good) => !world.TryGet<Household>(home, out var household) ? 1
        : Math.Max(1, Math.Min(Pantry.Limit(household, good, world.Now) / 2, Hands.Empty.Room(good, Body.MostWeight(world.Get<Citizen>(person), world.Now))));

    /// <summary>What the family of this home pays for one unit: the price of the store where it goes, or that of the city.</summary>
    public Price PriceFor(Entity home, Good good) => _hasOwn && ShopFor(home, good) is { } shop ? At(shop, good) : PriceRules.Base(world, Ownership.Of(world, home), good);

    private Price At(Entity place, Good good) => PriceRules.At(world, place, good, CityOf(place));

    // The price of a place that is gone is the one of the first city, and nobody buys there.
    private int CityOf(Entity place) => Ownership.Of(world, place);

    // What one unit costs this home there.
    private int PriceIn(Entity home, Good good, Entity? from) => from is { } place ? At(place, good).Coins : PriceFor(home, good).Coins;

    /// <summary>
    /// The family can pay something there, or it gets it for nothing. A farther place can be dearer than each one near the home. A walk to it
    /// with too few coins would bring nothing.
    /// </summary>
    /// <param name="home">The home.</param>
    /// <param name="from">The place.</param>
    /// <param name="good">What the family wants there.</param>
    /// <param name="isNice">It comes from the savings.</param>
    public bool CanPay(Entity home, Entity from, Good good, bool isNice) => !_hasOwn || good == Good.Wood || IsGiven(home, good)
        || (isNice ? Enjoys(home, good, 0, from) : Affords(home, good, 0, from)) > 0;

    // The foods that this family can buy near its home now, each one at its lowest price there. When no store near has food, all foods
    // count, so nobody is poor for a moment. With the usual prices, the cheapest food of the city decides, as before the player chose any.
    private List<(Good Food, int Price)> Foods(Entity person)
    {
        var (home, city) = (HomeOf(person)?.Id ?? 0, Ownership.Of(world, person));
        var key = home == 0 ? -1 - city : home;
        if (_foods.TryGetValue(key, out var known))
        {
            return known;
        }
        List<(Good Food, int Price)> near = [], all = [];
        var isChosen = home != 0 && (_hasOwn || CoinRules.BudgetOf(world, city).Prices != Prices.None);
        foreach (var food in GoodKinds.Foods)
        {
            if (PriceRules.Usual(food) == 0)
            {
                continue;
            }
            var (least, held) = (int.MaxValue, int.MaxValue);
            foreach (var shop in isChosen ? Near(new(home)) : [])
            {
                var price = At(shop, food).Coins;
                least = Math.Min(least, price);
                held = Shops.ForSale(world, shop, food) > 0 ? Math.Min(held, price) : held;
            }
            all.Add((food, least < int.MaxValue ? least : PriceRules.Base(world, city, food).Coins));
            if (held < int.MaxValue)
            {
                near.Add((food, held));
            }
        }
        return _foods[key] = near.Count > 0 ? near : all;
    }

    private int Cheapest(int city, Good good)
    {
        var least = PriceRules.Base(world, city, good).Coins;
        foreach (var shop in _hasOwn ? Open(city) : [])
        {
            least = Math.Min(least, At(shop, good).Coins);
        }
        return least;
    }

    // What is free has no end, also for an empty purse.
    private static int Units(long coins, int price) => price <= 0 ? int.MaxValue : (int)Math.Min(int.MaxValue, Math.Max(0, coins) / price);

    /// <summary>The coins, in hundredths, that the family of this person keeps for its food: the cheapest one that it can buy.</summary>
    /// <param name="person">Somebody of the family.</param>
    /// <param name="people">The number of people in it.</param>
    public long Kept(Entity person, int people)
    {
        var foods = Foods(person);

        // Meat is a comfort, so the family keeps coins for it only when there is nothing else.
        var isNice = foods.TrueForAll(item => GoodKinds.Of(item.Food).IsComfort);
        return foods.Where(item => isNice || !GoodKinds.Of(item.Food).IsComfort)
            .Min(item => (long)item.Price * Needs.FoodPerDay * Comforts.DaysLeft * people / Needs.FoodIn(item.Food));
    }
}

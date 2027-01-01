using Terra.Sim.Citizens;
using Terra.Sim.Cities;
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
    private readonly Dictionary<(int Home, Good Good), int> _least = [];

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
            // What other people take away now is no reason to wait.
            var shop = new Entity(id);
            if (id != 0 && Near(home).Contains(shop) && Shops.ForSale(world, shop, good) > 0 && (available is null || available(shop, good) > 0))
            {
                all.Add((shop, way, At(shop, good).Coins));
            }
        }
        if (all.Count == 0 || all.TrueForAll(item => item.Price == all[0].Price))
        {
            return nearest;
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

    // The lowest price of a good near the home of this person, also when that store is empty now: so nobody is poor for a moment.
    private int Least(Entity person, Good good)
    {
        var usual = PriceRules.Base(world, Ownership.Of(world, person), good).Coins;
        if (!_hasOwn || HomeOf(person) is not { } home)
        {
            return usual;
        }
        if (!_least.TryGetValue((home.Id, good), out var least))
        {
            least = int.MaxValue;
            foreach (var shop in Near(home))
            {
                least = Math.Min(least, At(shop, good).Coins);
            }
            _least[(home.Id, good)] = least = least == int.MaxValue ? usual : least;
        }
        return least;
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

    private int Units(long coins, Entity home, Good good) => Units(coins, PriceFor(home, good).Coins);

    /// <summary>The coins, in hundredths, that the family of this person keeps for its food: the cheapest one that it can buy.</summary>
    /// <param name="person">Somebody of the family.</param>
    /// <param name="people">The number of people in it.</param>
    public long Kept(Entity person, int people)
    {
        var least = long.MaxValue;
        foreach (var food in GoodKinds.Foods)
        {
            if (GoodKinds.Of(food) is { HomePrice: > 0, IsComfort: false })
            {
                least = Math.Min(least, (long)Least(person, food) * Needs.FoodPerDay * Comforts.DaysLeft * people / Needs.FoodIn(food));
            }
        }
        return least;
    }
}

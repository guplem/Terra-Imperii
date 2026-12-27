using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Money;

/// <summary>
/// The one question of the plan: where may this family take a good. It lives for one tick. The needs, the keeper and the
/// board ask here, so no other rule knows a price.
/// </summary>
internal sealed class Terms(World world)
{
    private readonly Dictionary<int, List<Entity>> _open = [];
    private readonly Dictionary<(int Home, Good Good), Entity?> _shops = [];

    /// <summary>
    /// A family with an open place near that has the good takes it there. All others take it from every store, as before
    /// coins, and for nothing.
    /// </summary>
    public bool MayTake(Entity home, Entity from, Good good)
    {
        if (!IsSold(home, good) || ShopFor(home, good) is null)
        {
            return true;
        }
        return world.TryGet<NearShops>(home, out var near) && (from.Id == near.First || from.Id == near.Second || from.Id == near.Third)
            && Open(Ownership.Of(world, home)).Contains(from) && Shops.ForSale(world, from, good) > 0;
    }

    /// <summary>The most units that this family may take there. What the player keeps with a least stays.</summary>
    public int Most(Entity home, Entity from, Good good) => IsSold(home, good) && ShopFor(home, good) is not null ? Shops.ForSale(world, from, good) : int.MaxValue;

    /// <summary>The good in the hands of a worker is of the city, and the family would pay for it. So it goes to a store.</summary>
    public bool Buys(Entity home, Good good) => IsSold(home, good) && ShopFor(home, good) is not null;

    /// <summary>The nearest open place where a person on the way can buy the good, or null when it is far.</summary>
    public Entity? OnTheWay(Ways ways, Entity person, Cell here, Good good, Func<Entity, bool> has)
    {
        if (!IsSold(person, good))
        {
            return null;
        }
        var closest = new Living.Closest(world, ways, here);
        var hasSome = false;
        foreach (var shop in Open(Ownership.Of(world, person)))
        {
            var at = Reach.Goal(world, shop);
            if (Shops.Straight(here, at) <= Shops.NearCost && Shops.ForSale(world, shop, good) > 0 && has(shop))
            {
                closest.See(shop, at);
                hasSome = true;
            }
        }
        return hasSome && closest.Best() is { } best && best.Cost <= Shops.NearCost ? best.Place : null;
    }

    private bool IsSold(Entity thing, Good good) => GoodKinds.Of(good).HomePrice > 0 && CoinRules.Sells(world, Ownership.Of(world, thing));

    private Entity? ShopFor(Entity home, Good good) => _shops.TryGetValue((home.Id, good), out var known)
        ? known
        : _shops[(home.Id, good)] = Shops.For(world, home, good);

    private List<Entity> Open(int city) => _open.TryGetValue(city, out var known)
        ? known
        : _open[city] = [.. Shops.All(world, city).Where(place => Shops.SellerOf(world, place) is not null)];
}

/// <summary>Moves the coins of a sale, at the moment when the goods change hands.</summary>
internal static class Sales
{
    /// <summary>
    /// Somebody takes goods from a place. A person who eats there or fetches for the own home pays now. Call it before the
    /// goods leave the shelf.
    /// </summary>
    public static void Take(World world, Entity person, Entity from, Good good, int units)
    {
        if (GoodKinds.Of(good).HomePrice == 0 || !CoinRules.Sells(world, Ownership.Of(world, person))
            || !world.TryGet<Errand>(person, out var errand) || !world.Has<Building>(from))
        {
            return;
        }
        var home = world.TryGet<Resident>(person, out var resident) ? resident.Home : 0;
        var eats = errand.Kind == ErrandKind.Eat && from.Id != home && Shops.IsOpen(world, from);
        if (eats || (errand.Kind is ErrandKind.Fetch or ErrandKind.Haul && home != 0 && errand.To == home && Shops.For(world, new(home), good) is not null))
        {
            var paid = Charge(world, eats ? [person] : People(world, home), from, good, units);
            world.Set(person, new Pay(world.Now, -paid));
        }
    }

    /// <summary>The goods in the hands of this person belong to the family: the last coins of the person went to a store.</summary>
    public static bool HasBought(World world, Entity person) => world.TryGet<Pay>(person, out var last) && last.Coins <= 0;

    /// <summary>
    /// Somebody brings goods to a building. A camp or a farm counts them as made. When a carrier of the city brings them to a
    /// home, the family pays at the door, if it could buy near its home.
    /// </summary>
    public static void Deliver(World world, Entity person, Entity home, Good good, int units)
    {
        if (world.Get<Building>(home).Kind.Gathers == good)
        {
            Till.Make(world, home, units);
        }
        if (GoodKinds.Of(good).HomePrice == 0 || !world.Has<Household>(home) || !CoinRules.Sells(world, Ownership.Of(world, home))
            || (world.TryGet<Resident>(person, out var own) && own.Home == home.Id) || !Shops.HasNear(world, home))
        {
            return;
        }
        Charge(world, People(world, home.Id), new(world.TryGet<Errand>(person, out var errand) ? errand.From : 0), good, units);
    }

    private static List<Entity> People(World world, int home)
    {
        List<Entity> people = [];
        foreach (var (person, resident) in world.All<Resident>())
        {
            if (resident.Home == home)
            {
                people.Add(person);
            }
        }
        return people;
    }

    // Two families can share one home and its shelf. Then each person pays the same part, from the purse of the own family.
    private static long Charge(World world, List<Entity> people, Entity place, Good good, int units)
    {
        var city = people.Count == 0 ? Ownership.FirstCity : Ownership.Of(world, people[0]);
        var price = (long)CoinRules.Price(good, CoinRules.BudgetOf(world, city)) * units;
        if (price <= 0 || people.Count == 0)
        {
            return 0;
        }
        var lever = Levers.Of(good);
        var (paid, left, usual) = (0L, price, (long)CoinRules.Price(good, Budget.Normal) * units);
        for (var i = 0; i < people.Count; i++)
        {
            var (part, normal) = (left / (people.Count - i), usual / (people.Count - i));
            paid += Purses.Spend(world, people[i], part, normal, lever);
            (left, usual) = (left - part, usual - normal);
        }
        CoinRules.Change(world, city, chest => chest with
        {
            Coins = chest.Coins + paid,
            Today = chest.Today with
            {
                Food = chest.Today.Food + (lever == CoinLever.Food ? paid : 0),
                Fuel = chest.Today.Fuel + (lever == CoinLever.Fuel ? paid : 0),
                Comfort = chest.Today.Comfort + (lever == CoinLever.Comfort ? paid : 0),
                Given = chest.Today.Given + price - paid,
            },
        });
        if (paid > 0 && Shops.Sells(world, place))
        {
            Till.Count(world, place, sold: paid);
        }
        return paid;
    }
}

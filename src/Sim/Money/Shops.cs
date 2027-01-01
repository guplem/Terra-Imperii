using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Money;

/// <summary>
/// The places that sell to families: each market, and each store that the player opened for them. To sell is a property of
/// a store and not a kind of building. Such a place has no money of its own.
/// </summary>
public static class Shops
{
    /// <summary>A family buys at a place with a walk of at most so many metres.</summary>
    public const int Near = 150;

    /// <summary>The same in the cost of a way over flat grass.</summary>
    internal const int NearCost = Near * 1_000 / Terrain.Land.CellSize * CostMap.Flat;

    /// <summary>The player can open and close this store for families. The first market comes before. An armory has nothing for a family.</summary>
    public static bool CanChoose(World world, Entity place) =>
        CoinRules.Pays(world, Ownership.Of(world, place)) && Storage.IsStore(world, place) && HasGoodsForHomes(world.Get<Building>(place).Kind);

    private static bool HasGoodsForHomes(BuildingKind store)
    {
        foreach (var good in GoodKinds.All)
        {
            if (GoodKinds.Of(good).HomePrice > 0 && store.Stores(good))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>It is a ready place for families. Without a seller, it is closed.</summary>
    public static bool Sells(World world, Entity place) => (IsCounter(world, place) && Storage.IsReady(world, place)) || (world.Has<Selling>(place) && CanChoose(world, place));

    /// <summary>It sells, and it has a seller.</summary>
    public static bool IsOpen(World world, Entity place) => Sells(world, place) && SellerOf(world, place) is not null;

    /// <summary>The jobs of a place. At a site, they are the places of its builders. A market needs its seller only in a city that knows coins.</summary>
    public static int Jobs(World world, Entity place) =>
        Crews.IsSite(world, place) ? Crews.Places(world, place) : world.TryGet<Building>(place, out var building) ? Jobs(world, building.Kind, Ownership.Of(world, place)) : 0;

    /// <summary>The jobs that such a building has in this city, before a place exists.</summary>
    public static int Jobs(World world, BuildingKind kind, int city) => kind.Jobs == 0 && IsCounter(world, kind, city) ? 1 : kind.Jobs;

    /// <summary>A market with goods on its tables. Before coins, its tables show only a picture.</summary>
    internal static bool IsCounter(World world, Entity place) =>
        world.TryGet<Building>(place, out var building) && IsCounter(world, building.Kind, Ownership.Of(world, place));

    private static bool IsCounter(World world, BuildingKind kind, int city) => kind.Counter > 0 && CoinRules.Of(world, city) is not null;

    /// <summary>The first worker of the place. The others of a store carry.</summary>
    public static Entity? SellerOf(World world, Entity place)
    {
        foreach (var (person, job) in world.All<Job>())
        {
            if (job.Workplace == place.Id)
            {
                return person;
            }
        }
        return null;
    }

    /// <summary>The units that families can buy here now. What the player keeps with a least is not for sale.</summary>
    public static int ForSale(World world, Entity place, Good good) =>
        GoodKinds.Of(good).HomePrice == 0 ? 0 : Math.Max(0, Storage.Held(world, place, good) - Kept(world, place, good));

    internal static int Kept(World world, Entity place, Good good) => ShelfRules.IsOwn(world, place, good) ? ShelfRules.OwnLeast(world, place, good) : 0;

    internal static Refusal Choose(World world, Entity place, bool sells)
    {
        if (!world.Has<Building>(place))
        {
            return Refusal.Gone;
        }
        if (!CanChoose(world, place))
        {
            return Refusal.WrongPlace;
        }
        if (sells)
        {
            world.Set(place, new Selling());
        }
        else
        {
            world.Remove<Selling>(place);
        }
        return Refusal.None;
    }

    /// <summary>What the player chose for the sale in this place: that it sells, and its own prices.</summary>
    internal static (bool Sells, Prices? Prices) Sale(World world, Entity place) => (world.Has<Selling>(place), world.TryGet<Prices>(place, out var own) ? own : null);

    /// <summary>The choices go on with the building that replaces the place, when it can sell too.</summary>
    internal static void Hand(World world, (bool Sells, Prices? Prices) sale, Entity site)
    {
        var kind = world.Get<Building>(site).Kind;
        var isStore = kind.ShelfLimit > 0 && HasGoodsForHomes(kind);
        if (sale.Sells && isStore)
        {
            world.Set(site, new Selling());
        }
        if (sale.Prices is { } own && (isStore || kind.Counter > 0))
        {
            world.Set(site, own);
        }
    }

    /// <summary>The good costs less there than in the nearest place of this home that has it. So the price is why the family walks farther.</summary>
    public static bool IsCheaperThanNear(World world, Entity home, Entity from, Good good) =>
        For(world, home, good) is { } nearest && nearest != from && Ownership.Of(world, home) is var city
        && PriceRules.At(world, from, good, city).Coins < PriceRules.At(world, nearest, good, city).Coins;

    /// <summary>All places of the city that sell, with or without a seller.</summary>
    public static IReadOnlyList<Entity> All(World world, int city)
    {
        List<Entity> shops = [];
        foreach (var (place, _) in Ownership.All<Building>(world, city))
        {
            if (Sells(world, place))
            {
                shops.Add(place);
            }
        }
        return shops;
    }

    /// <summary>The nearest places for this home, by the real walk.</summary>
    internal static NearShops Look(World world, Ways ways, Entity home, IReadOnlyList<Entity> shops)
    {
        var door = Reach.Goal(world, home);
        List<(int Way, int Shop)> near = [];
        foreach (var shop in shops)
        {
            var at = Reach.Goal(world, shop);
            if (Straight(door, at) <= NearCost && ways.Distance(world, door, at) is var way && way <= NearCost)
            {
                near.Add((way, shop.Id));
            }
        }
        near.Sort();
        return new(At(0).Shop, At(1).Shop, At(2).Shop, world.Now) { FirstWay = At(0).Way, SecondWay = At(1).Way, ThirdWay = At(2).Way };

        (int Way, int Shop) At(int number) => number < near.Count ? near[number] : default;
    }

    /// <summary>No walk costs less than this: a straight road.</summary>
    internal static int Straight(Terrain.Cell a, Terrain.Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R)) * CostMap.Road;

    /// <summary>The homes with no open place near. The city feeds them.</summary>
    public static int FarHomes(World world, int city) =>
        Ownership.All<Household>(world, city).Count(item => !HasNear(world, item.Entity));

    /// <summary>The family of this home can buy near it.</summary>
    public static bool HasNear(World world, Entity home)
    {
        return world.TryGet<NearShops>(home, out var near) && (Is(near.First) || Is(near.Second) || Is(near.Third));

        bool Is(int shop) => shop != 0 && IsOpen(world, new(shop));
    }

    /// <summary>The nearest open place of this home that has the good now, or null. <see cref="Terms.ShopFor"/> looks at the price too.</summary>
    public static Entity? For(World world, Entity home, Good good)
    {
        if (!world.TryGet<NearShops>(home, out var near))
        {
            return null;
        }
        foreach (var shop in (ReadOnlySpan<int>)[near.First, near.Second, near.Third])
        {
            if (shop != 0 && ForSale(world, new(shop), good) > 0 && IsOpen(world, new(shop)))
            {
                return new Entity(shop);
            }
        }
        return null;
    }

}

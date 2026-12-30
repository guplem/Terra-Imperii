using Terra.Sim.Actions;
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

/// <summary>
/// The one question of the plan: where may this family take a good, and does it pay. It lives for one tick. The needs, the
/// keeper and the board ask here, so no other rule knows a price.
/// </summary>
internal sealed class Terms(World world)
{
    /// <summary>A family that cannot pay so many logs gets its wood for nothing. Nobody walks for a single one.</summary>
    internal const int FewLogs = 2;

    private readonly Dictionary<int, List<Entity>> _open = [];
    private readonly Dictionary<(int Home, Good Good), Entity?> _shops = [];
    private readonly Dictionary<(int Home, Good Good), bool> _given = [];
    private readonly Dictionary<int, long> _coins = [];
    private readonly Dictionary<(int Home, int Head), Good> _next = [];
    private Dictionary<Entity, long>? _promised;
    private Dictionary<Entity, int>? _families;
    private Dictionary<int, List<Entity>>? _people;

    /// <summary>
    /// A family with an open place near that has the good takes it there. All others take it from every store, as before
    /// coins. What the player keeps with a least goes to a family that cannot pay, and to others only when no place near sells more.
    /// </summary>
    public bool MayTake(Entity home, Entity from, Good good)
    {
        if (!IsSold(home, good) || !HasNear(home))
        {
            return true;
        }
        var isGiven = IsGiven(home, good);
        var hasSome = false;
        foreach (var shop in Near(home))
        {
            var isHere = Left(shop, good, isGiven) > 0;
            if (isHere && shop == from)
            {
                return true;
            }
            hasSome |= isHere;
        }
        return !hasSome;
    }

    /// <summary>The most units that this family may take there. What the player keeps with a least stays, when it can pay.</summary>
    public int Most(Entity home, Entity from, Good good) =>
        IsSold(home, good) && !IsGiven(home, good) && ShopFor(home, good) is not null ? Shops.ForSale(world, from, good) : int.MaxValue;

    /// <summary>The good in the hands of a worker is of the city, and the family would pay for it. So it goes to a store.</summary>
    public bool Buys(Entity home, Good good) => IsSold(home, good) && ShopFor(home, good) is not null;

    /// <summary>The good has a price for this home, because somebody sells near it.</summary>
    public bool HasPrice(Entity home, Good good) => IsSold(home, good) && HasNear(home);

    /// <summary>
    /// The city gives this good to the home for nothing: nobody sells near it, or a family of it cannot pay. Then it gets only
    /// what it needs, and the plainest food.
    /// </summary>
    public bool IsGiven(Entity home, Good good) => _given.TryGetValue((home.Id, good), out var known) ? known : _given[(home.Id, good)] = IsSold(home, good)
        && (!HasNear(home) || (GoodKinds.Of(good).Meal != null ? People(home).Any(IsPoor) : Affords(home, good) < (good == Good.Wood ? FewLogs : 1)));

    /// <summary>The same for a person who is hungry on the way.</summary>
    public bool IsFed(Entity person, Cell here) => CoinRules.Sells(world, Ownership.Of(world, person))
        && (IsPoor(person) || !(HomeOf(person) is { } home && HasNear(home)) && !Open(Ownership.Of(world, person)).Exists(shop => IsNear(here, shop)));

    /// <summary>The units that the purses of a home can pay completely.</summary>
    public int Affords(Entity home, Good good) => HasPrice(home, good) ? Units(Coins(home), home, good) : int.MaxValue;

    /// <summary>The same with what a full basket leaves in the purses.</summary>
    public int Affords(Entity home, Good good, long spent) => HasPrice(home, good) ? Units(Coins(home) - spent, home, good) : int.MaxValue;

    /// <summary>The units of a comfort that a home buys from its savings now. All families of the home pay a part of it.</summary>
    /// <param name="home">The home.</param>
    /// <param name="good">A good that stays in the home or that people eat.</param>
    /// <param name="spent">What a full basket leaves in the purses.</param>
    public int Enjoys(Entity home, Good good, long spent)
    {
        if (!HasPrice(home, good))
        {
            return int.MaxValue;
        }
        var people = People(home);
        var least = long.MaxValue;
        foreach (var family in people.GroupBy(person => FamilyUnits.HeadOf(world, person)))
        {
            if (Next(home, family.Key) != good)
            {
                return 0;
            }
            least = Math.Min(least, (Savings(family.Key) * people.Count / family.Count()) - spent);
        }
        return least == long.MaxValue ? 0 : Units(least, home, good);
    }

    /// <summary>The store where this person buys clothes now, or null. Without a sale, everybody takes them from each store.</summary>
    public Entity? WornFor(Entity person, Good good)
    {
        var head = FamilyUnits.HeadOf(world, person);
        if (HomeOf(person) is not { } home || !HasNear(home) || Savings(head) < Price(person, good) || Next(home, head) != good)
        {
            return null;
        }
        foreach (var (other, _) in world.All<Dream>())
        {
            if (other != person && FamilyUnits.HeadOf(world, other) == head)
            {
                return null;
            }
        }
        return ShopFor(home, good);
    }

    /// <summary>The good has a price in this city.</summary>
    public bool HasSale(Entity person, Good good) => IsSold(person, good);

    /// <summary>The coins that this family can spend on nice things.</summary>
    public long Savings(Entity head) => Free(head) - Comforts.Kept(world, Ownership.Of(world, head), PeopleOf(head));

    /// <summary>The number of people in the family of this person.</summary>
    public int PeopleOf(Entity person) => (_families ??= Families()).GetValueOrDefault(FamilyUnits.HeadOf(world, person), 1);

    /// <summary>The home or somebody of the family has no such thing. Good food is always welcome.</summary>
    public bool Lacks(Entity home, Entity head, Good good) => GoodKinds.Of(good) switch
    {
        { IsWorn: true } => People(home).Any(person => Garment.Wears(world, person) && !Garment.IsWarm(world, person) && FamilyUnits.HeadOf(world, person) == head),
        { Home: HomeUse.Kept } => world.TryGet<Stock>(home, out var stock) && stock.Held[good] == 0,
        _ => true,
    };

    // The first thing of the list that the family lacks and that a store near it has.
    private Good Next(Entity home, Entity head)
    {
        if (_next.TryGetValue((home.Id, head.Id), out var known))
        {
            return known;
        }
        var next = Good.None;
        foreach (var good in Comforts.Of(world, Ownership.Of(world, home)))
        {
            if (Lacks(home, head, good) && ShopFor(home, good) is not null)
            {
                next = good;
                break;
            }
        }
        return _next[(home.Id, head.Id)] = next;
    }

    /// <summary>The units that this person can pay alone, for a meal.</summary>
    public int AffordsMeal(Entity person, Good good) =>
        IsSold(person, good) ? Units(Free(FamilyUnits.HeadOf(world, person)), person, good) : int.MaxValue;

    /// <summary>What these units cost this home, or 0 when it gets them for nothing.</summary>
    public long Cost(Entity home, Good good, int units) => HasPrice(home, good) && !IsGiven(home, good) ? Price(home, good) * units : 0;

    /// <summary>The nearest open place where a person on the way can buy the good, or null when it is far.</summary>
    public Entity? OnTheWay(Ways ways, Entity person, Cell here, Good good, bool isGiven, Func<Entity, bool> has)
    {
        if (!IsSold(person, good))
        {
            return null;
        }
        var closest = new Closest(world, ways, here);
        var hasSome = false;
        foreach (var shop in Open(Ownership.Of(world, person)))
        {
            if (IsNear(here, shop) && Left(shop, good, isGiven) > 0 && has(shop))
            {
                closest.See(shop, Reach.Goal(world, shop));
                hasSome = true;
            }
        }
        return hasSome && closest.Best() is { } best && best.Cost <= Shops.NearCost ? best.Place : null;
    }

    // It cannot pay the cheapest food for one meal of each person. A new family gets its first coins a moment after it comes, so
    // it is not poor before.
    internal bool IsPoor(Entity person)
    {
        _families ??= Families();
        var budget = CoinRules.BudgetOf(world, Ownership.Of(world, person));
        var meal = GoodKinds.Foods.Where(food => GoodKinds.Of(food).HomePrice > 0).Min(food => CoinRules.Price(food, budget));
        return Purses.Of(world, person) is { } purse && purse.Coins < (long)meal * _families.GetValueOrDefault(FamilyUnits.HeadOf(world, person), 1);
    }

    // The coins that no walk of today needs. Else two people of a family spend the same coins, and one load is for nothing.
    private long Free(Entity head)
    {
        _promised ??= Promised();
        return Math.Max(0, (world.TryGet<Purse>(head, out var purse) ? purse.Coins : 0) - _promised.GetValueOrDefault(head));
    }

    private Dictionary<Entity, long> Promised()
    {
        Dictionary<Entity, long> all = [];
        foreach (var (person, errand) in world.All<Errand>())
        {
            var home = new Entity(errand.To);
            var isOwn = HomeOf(person) == home;
            // Who eats or dresses somewhere else pays for the own family.
            var eats = errand.Kind is ErrandKind.Eat or ErrandKind.Dress && errand.From != 0 && HomeOf(person)?.Id != errand.From;

            // Who shops pays at the shelf, and a carrier gets the coins at the door.
            if (!eats && !(errand.Kind is ErrandKind.Fetch or ErrandKind.Haul && world.Has<Household>(home) && (!isOwn || (errand.From != 0 && !Belongings.AreIn(world, person, errand.From)))))
            {
                continue;
            }
            var (people, basket) = (eats ? [person] : People(home), Basket.Of(world, person));
            foreach (var good in GoodKinds.All)
            {
                var units = errand.List is { } list ? list[good] - (isOwn ? basket[good] : 0) : errand.Good == good ? errand.Amount : 0;
                if (units <= 0 || !IsSold(person, good) || (!eats && !HasNear(home)))
                {
                    continue;
                }
                foreach (var family in people.GroupBy(one => FamilyUnits.HeadOf(world, one)))
                {
                    var (cost, before) = (Price(person, good) * units * family.Count() / people.Count, all.GetValueOrDefault(family.Key));

                    // What the family cannot pay comes for nothing and needs no coins.
                    if (world.TryGet<Purse>(family.Key, out var purse) && before + cost <= purse.Coins && !(GoodKinds.Of(good).Meal != null && IsPoor(family.Key)))
                    {
                        all[family.Key] = before + cost;
                    }
                }
            }
        }
        return all;
    }

    private Dictionary<Entity, int> Families()
    {
        Dictionary<Entity, int> families = [];
        foreach (var (person, _) in world.All<Citizen>())
        {
            var head = FamilyUnits.HeadOf(world, person);
            families[head] = families.GetValueOrDefault(head) + 1;
        }
        return families;
    }

    // Two families of one home pay by their people, so the emptier purse says how much both can buy.
    private long Coins(Entity home)
    {
        if (_coins.TryGetValue(home.Id, out var known))
        {
            return known;
        }
        var people = People(home);
        var least = long.MaxValue;
        foreach (var family in people.GroupBy(person => FamilyUnits.HeadOf(world, person)))
        {
            least = world.Has<Purse>(family.Key) ? Math.Min(least, Free(family.Key) * people.Count / family.Count()) : least;
        }
        return _coins[home.Id] = least == long.MaxValue ? 0 : least;
    }

    private List<Entity> People(Entity home)
    {
        if (_people is null)
        {
            _people = [];
            foreach (var (person, resident) in world.All<Resident>())
            {
                if (!_people.TryGetValue(resident.Home, out var people))
                {
                    _people[resident.Home] = people = [];
                }
                people.Add(person);
            }
        }
        return _people.GetValueOrDefault(home.Id) ?? [];
    }

    private long Price(Entity thing, Good good) => CoinRules.Price(good, CoinRules.BudgetOf(world, Ownership.Of(world, thing)));

    private int Units(long coins, Entity thing, Good good) => (int)Math.Min(int.MaxValue, Math.Max(0, coins) / Math.Max(1, Price(thing, good)));

    private int Left(Entity shop, Good good, bool isGiven) => isGiven ? Buildings.Storage.Held(world, shop, good) : Shops.ForSale(world, shop, good);

    private Entity? HomeOf(Entity person) => world.TryGet<Resident>(person, out var resident) ? new Entity(resident.Home) : null;

    private bool IsSold(Entity thing, Good good) => GoodKinds.Of(good).HomePrice > 0 && CoinRules.Sells(world, Ownership.Of(world, thing));

    private bool IsNear(Cell here, Entity shop) => Shops.Straight(here, Reach.Goal(world, shop)) <= Shops.NearCost;

    private bool HasNear(Entity home) => Near(home).Any();

    private IEnumerable<Entity> Near(Entity home) => !world.TryGet<NearShops>(home, out var near) ? []
        : Open(Ownership.Of(world, home)).Where(shop => shop.Id == near.First || shop.Id == near.Second || shop.Id == near.Third);

    private Entity? ShopFor(Entity home, Good good) => _shops.TryGetValue((home.Id, good), out var known)
        ? known
        : _shops[(home.Id, good)] = Shops.For(world, home, good);

    private List<Entity> Open(int city) => _open.TryGetValue(city, out var known)
        ? known
        : _open[city] = [.. Shops.All(world, city).Where(place => Shops.SellerOf(world, place) is not null)];
}

using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Work;

/// <summary>What waits for one store.</summary>
internal sealed class StoreWait
{
    /// <summary>The time of one person to bring all of it.</summary>
    public long Ticks { get; set; }

    /// <summary>A full load waits. Or the store lacks what the player asked for, or a home or a stable has nobody who brings what it needs.</summary>
    public bool HasLoad { get; set; }

    /// <summary>A place is full, or goods lie on the ground for long.</summary>
    public bool IsLate { get; set; }

    public StoreState State { get; set; }
}

/// <summary>
/// One look at all goods of a city that wait for the way to a store: what places made, what lies on the ground, what a store has
/// too much of, and what the player asked for in one store and another store has. Goods that nobody can bring do not count.
/// </summary>
internal sealed class StoreLook
{
    /// <summary>The weight that a normal adult carries, and the way of that person in a tick with a load on one half of it.</summary>
    private const int Weight = 45;
    private const int Pace = 185;

    /// <summary>To take a load and to put it down.</summary>
    private const int Handling = 20;

    /// <summary>To fetch a cart, to fill it, to empty it and to bring it home.</summary>
    private const int CartPause = 300;

    /// <summary>Who dropped a load often comes back for it, and the cutters bring their logs to the camp. So a new pile calls nobody.</summary>
    private const int Fresh = 30 * World.TicksPerSecond;

    private readonly World _world;
    private readonly Ways _ways;
    private readonly int _city;
    private readonly List<(Entity Entity, Cell Door)> _stores;
    private readonly Dictionary<int, StoreWait> _waits = [];

    public StoreLook(World world, Ways ways, int city, IReadOnlyList<Entity> stores)
    {
        (_world, _ways, _city) = (world, ways, city);
        _stores = [.. stores.Select(store => (store, Actions.Reach.Goal(world, store)))];
        foreach (var store in stores)
        {
            _waits[store.Id] = new();
        }
        foreach (var (place, building) in Ownership.All<Building>(world, city))
        {
            if (world.TryGet<Stock>(place, out var stock) && stock.Held.Total > 0 && !world.Has<Site>(place))
            {
                See(place, building, stock.Held);
            }
        }
        foreach (var (pile, content) in Ownership.All<Pile>(world, city))
        {
            if ((GoodKinds.Of(content.Good).Stored || GoodKinds.IsArm(content.Good)) && !Pastimes.StageFeast.IsKept(world, pile) && !Homes.OwnLogs.IsKept(world, pile))
            {
                Add(pile, content.Good, content.Amount, isLate: TaskBoard.Late(world, pile) > 0, isFresh: world.Now - content.Since < Fresh);
            }
        }
        foreach (var (cart, carrier) in Ownership.All<Carrier>(world, city))
        {
            // Somebody took a break and left it, and will often come back.
            if (carrier is { Leader: 0, Load: not Good.None })
            {
                Add(cart, carrier.Load, carrier.Holds(carrier.Load), isLate: false, isFresh: true);
            }
        }
        AddAsked();
        AddNeeds();
    }

    public StoreWait Of(Entity store) => _waits[store.Id];

    private void See(Entity place, Building building, Amounts held)
    {
        var isStore = Storage.IsStore(_world, place);
        foreach (var good in GoodKinds.All)
        {
            if (held[good] == 0 || !(GoodKinds.Of(good).Stored || GoodKinds.IsArm(good)))
            {
                continue;
            }
            if (isStore)
            {
                if (held[good] - Storage.Limit(_world, place, good) is > 0 and var over)
                {
                    Add(place, good, over, isLate: false);
                }
            }
            else if (!Storage.IsOnTable(building.Kind, good) && Storage.Offers(_world, place, good) && !Storage.Wants(_world, place, good))
            {
                Add(place, good, held[good] - (GoodKinds.IsArm(good) ? Combat.Racks.Stay(_world, place, good) : 0), PickUps.IsFull(_world, _city, place, good));
            }
        }
    }

    // Most goods lie in no store at all, and then nobody can bring them from one.
    private bool IsInAStore(Good good)
    {
        foreach (var (store, _) in _stores)
        {
            if (Storage.Held(_world, store, good) > 0)
            {
                return true;
            }
        }
        return false;
    }

    // Goods go from store to store when the player asked for it, or when the homes near a store need them.
    private void AddAsked()
    {
        foreach (var (store, door) in _stores)
        {
            var trips = 0;
            var isFoodCut = false;
            foreach (var good in GoodKinds.All)
            {
                if (!IsInAStore(good))
                {
                    continue;
                }
                var missing = Math.Min(Storage.Room(_world, store, good), Math.Max(AskRules.LeftToBring(_world, store, good), StoreNeeds.Least(_world, store, good) - Storage.Held(_world, store, good)));
                var isCut = false;
                for (var i = 0; i < _stores.Count && missing > 0; i++)
                {
                    var (other, start) = _stores[i];
                    var units = Math.Min(missing, Storage.Held(_world, other, good) - StoreNeeds.Keeps(_world, other, store, good));
                    if (other == store || units <= 0 || !_ways.CanReach(_world, start, door))
                    {
                        isCut |= other != store && units > 0;
                        continue;
                    }
                    var wait = _waits[store.Id];
                    var isLong = StoreNeeds.IsLong(start, door);
                    trips += isLong ? Up(units, Load(good)) : 0;
                    (wait.Ticks, wait.HasLoad, wait.State) = (wait.Ticks + (isLong ? 0 : Time(good, units, start, door)), true, StoreState.Waits);
                    wait.IsLate |= StoreNeeds.IsHungry(_world, store);
                    missing -= units;
                }
                isFoodCut |= isCut && missing > 0 && Living.Needs.FoodIn(good) > 0;
            }
            if (isFoodCut)
            {
                // The words of this state speak of the food, so another good that comes changes nothing.
                _waits[store.Id].State = StoreState.NoWay;
            }
            // Such a trip takes a day. A few people go, and the others keep their work.
            _waits[store.Id].Ticks += Math.Min(trips, StoreNeeds.Walkers(_world, store)) * (long)StoreWork.Shift;
        }
    }

    // A home that is hungry or cold soon and whose keeper does not go, the animals of a stable, and a cart or an animal that stands somewhere.
    private void AddNeeds()
    {
        if (_stores.Count == 0)
        {
            return;
        }
        var goods = new FreeGoods(_world, _city);
        foreach (var (place, building) in Ownership.All<Building>(_world, _city))
        {
            if (_world.Has<Site>(place) || Storage.IsStore(_world, place) || Money.Shops.Jobs(_world, place) > 0 || !_world.Has<Stock>(place))
            {
                continue;
            }
            var goal = Actions.Reach.Goal(_world, place);
            foreach (var good in GoodKinds.All)
            {
                if (!Storage.Wants(_world, place, good) || Homes.Keepers.Brings(_world, place, good) || !goods.Has(good, place))
                {
                    continue;
                }
                Serve(goal, door => Time(good, Math.Min(Load(good), Storage.Room(_world, place, good)), door, goal));
            }
        }
        foreach (var (cart, carrier) in Ownership.All<Carrier>(_world, _city))
        {
            // Nobody else brings a cart or an animal home.
            if (carrier.Leader == 0 && Rests.IsAstray(_world, _ways, cart, carrier) && Rests.CanPark(_world, _ways, cart))
            {
                Serve(Actions.Reach.Goal(_world, cart), _ => CartPause);
            }
        }
    }

    // The nearest store with a way sends somebody.
    private void Serve(Cell goal, Func<Cell, long> time)
    {
        foreach (var (store, door) in _stores.OrderBy(item => CostMap.Straight(item.Door, goal)))
        {
            if (_ways.CanReach(_world, door, goal))
            {
                var wait = _waits[store.Id];
                (wait.Ticks, wait.HasLoad) = (wait.Ticks + time(door), true);
                wait.State = wait.State == StoreState.Idle ? StoreState.Serves : wait.State;
                return;
            }
        }
    }

    // The nearest store with room takes them, and one that is far from its goal seems nearer. The next one takes the rest.
    private void Add(Entity from, Good good, int amount, bool isLate, bool isFresh = false)
    {
        var start = Actions.Reach.Goal(_world, from);
        // Too much for one store still lies well there, so nobody brings it over a long way.
        var isStored = Storage.IsStore(_world, from);
        SortedSet<int> seen = [];
        while (amount > 0)
        {
            var (best, least) = (default((Entity Entity, Cell Door)), int.MaxValue);
            foreach (var store in _stores)
            {
                var apart = CostMap.Straight(start, store.Door) - (TaskBoard.LowShelf * Math.Max(0, Storage.Room(_world, store.Entity, good)) / Math.Max(1, Storage.Limit(_world, store.Entity, good)));
                if (apart < least && store.Entity != from && (!isStored || !StoreNeeds.IsLong(start, store.Door)) && !seen.Contains(store.Entity.Id) && Storage.Room(_world, store.Entity, good) > 0 && _ways.CanReach(_world, start, store.Door))
                {
                    (best, least) = (store, apart);
                }
            }
            if (least == int.MaxValue)
            {
                NoRoom(from, good);
                return;
            }
            seen.Add(best.Entity.Id);
            var units = Math.Min(amount, Storage.Room(_world, best.Entity, good));
            amount -= units;
            var wait = _waits[best.Entity.Id];
            wait.State = wait.State == StoreState.NoRoom ? StoreState.NoRoom : StoreState.Waits;
            if (isFresh)
            {
                // Often somebody comes for it already, so it calls nobody.
                continue;
            }
            wait.Ticks += Time(good, units, start, best.Door);
            wait.HasLoad |= units >= Load(good);
            wait.IsLate |= isLate;
        }
    }

    // A shelf is full to the top, and more of the good lies outside. A goal that the player set lower is no problem.
    private void NoRoom(Entity from, Good good)
    {
        foreach (var (store, _) in _stores)
        {
            if (store != from && Storage.Capacity(_world, store, good) is > 0 and var room && Storage.Held(_world, store, good) >= room)
            {
                _waits[store.Id].State = StoreState.NoRoom;
            }
        }
    }

    private static int Load(Good good) => Math.Max(1, Math.Min(Weight / GoodKinds.Of(good).Weight, GoodKinds.Of(good).MostInLoad));

    // By hand, or with a cart when that is faster.
    private long Time(Good good, int amount, Cell start, Cell end)
    {
        var way = 2L * CostMap.Straight(start, end) / CostMap.Flat * Land.CellSize;
        var time = Up(amount, Load(good)) * ((way / Pace) + Handling);
        foreach (var (_, carrier) in Ownership.All<Carrier>(_world, _city))
        {
            time = Math.Min(time, Up(amount, Math.Max(1, carrier.Kind.Capacity(good))) * ((way * 100 / (Pace * carrier.Kind.Pace)) + CartPause));
        }
        return time;
    }

    private static int Up(int number, int share) => (number + share - 1) / share;
}

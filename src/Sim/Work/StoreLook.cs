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

    /// <summary>A goal is far, and a full load for it waits. Or the store lacks what the player asked for.</summary>
    public bool IsFar { get; set; }

    /// <summary>A full load waits, whatever the shelf has.</summary>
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
            if (GoodKinds.Of(content.Good).Stored && !Pastimes.StageFeast.IsKept(world, pile) && !Homes.OwnLogs.IsKept(world, pile))
            {
                Add(pile, content.Good, content.Amount, isLate: TaskBoard.Late(world, pile) > 0, isFresh: TaskBoard.Late(world, pile) == 0);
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
    }

    public StoreWait Of(Entity store) => _waits[store.Id];

    private void See(Entity place, Building building, Amounts held)
    {
        var isStore = Storage.IsStore(_world, place);
        foreach (var good in GoodKinds.All)
        {
            if (held[good] == 0 || !GoodKinds.Of(good).Stored)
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
                Add(place, good, held[good], PickUps.IsFull(_world, _city, place, good));
            }
        }
    }

    // Goods go from store to store only when the player asked for it.
    private void AddAsked()
    {
        foreach (var (store, door) in _stores)
        {
            foreach (var good in GoodKinds.All)
            {
                var missing = Math.Min(Storage.Room(_world, store, good), Math.Max(AskRules.LeftToBring(_world, store, good), ShelfRules.OwnLeast(_world, store, good) - Storage.Held(_world, store, good)));
                for (var i = 0; i < _stores.Count && missing > 0; i++)
                {
                    var (other, start) = _stores[i];
                    var units = Math.Min(missing, Storage.Held(_world, other, good) - ShelfRules.OwnLeast(_world, other, good));
                    if (other == store || units <= 0 || !_ways.CanReach(_world, start, door))
                    {
                        continue;
                    }
                    var wait = _waits[store.Id];
                    (wait.Ticks, wait.IsFar, wait.HasLoad, wait.State) = (wait.Ticks + Time(good, units, start, door), true, true, StoreState.Waits);
                    missing -= units;
                }
            }
        }
    }

    // The nearest store with room takes them, and one that is far from its goal seems nearer. The next one takes the rest.
    private void Add(Entity from, Good good, int amount, bool isLate, bool isFresh = false)
    {
        var start = Actions.Reach.Goal(_world, from);
        SortedSet<int> seen = [];
        while (amount > 0)
        {
            var (best, least) = (default((Entity Entity, Cell Door)), int.MaxValue);
            foreach (var store in _stores)
            {
                var apart = CostMap.Straight(start, store.Door) - (TaskBoard.LowShelf * Math.Max(0, Storage.Room(_world, store.Entity, good)) / Math.Max(1, Storage.Limit(_world, store.Entity, good)));
                if (apart < least && store.Entity != from && !seen.Contains(store.Entity.Id) && Storage.Room(_world, store.Entity, good) > 0 && _ways.CanReach(_world, start, store.Door))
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
            var hasLoad = units >= Load(good);
            wait.Ticks += Time(good, units, start, best.Door);
            wait.HasLoad |= hasLoad;
            wait.IsFar |= hasLoad && Storage.Held(_world, best.Entity, good) < Storage.Limit(_world, best.Entity, good) / 2;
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

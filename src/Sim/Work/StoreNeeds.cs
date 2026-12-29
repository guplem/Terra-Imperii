using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>
/// The least of each good in each store of one city at one moment. A store below its least calls the good from a store above its
/// own. The player fixes the number, or it follows the homes that are nearest to the store. So bread goes to homes beside a far
/// quarry, and stone comes back. With one store, or with no home near any store, only the numbers of the player count.
/// </summary>
internal sealed class StoreNeeds
{
    /// <summary>In days. A store wants so much food for the people who live near it.</summary>
    private const int FoodDays = 4;

    /// <summary>On top of that, the bread of one full basket: else somebody walks a long way for two loaves.</summary>
    private const int Basket = 20;

    private const int Weight = 45;

    private readonly World _world;
    private readonly List<Entity> _stores;
    private readonly Dictionary<int, (int Homes, int People)> _near = [];
    private readonly Dictionary<(int, Good), int> _least = [];
    private readonly Dictionary<int, long> _food = [];
    private readonly bool _hasBread;
    private readonly bool _hasHomes;

    public StoreNeeds(World world, int city)
    {
        _world = world;
        _stores = StoreWork.Ready(world, city);
        if (_stores.Count < 2)
        {
            return;
        }
        foreach (var store in _stores)
        {
            _near[store.Id] = (0, 0);
        }
        foreach (var (home, household) in Ownership.All<Household>(world, city))
        {
            if (world.TryGet<NearStore>(home, out var near) && _near.TryGetValue(near.Store, out var known))
            {
                _near[near.Store] = (known.Homes + 1, known.People + household.People);
            }
        }
        _hasHomes = _near.Values.Any(near => near.Homes > 0);
        _hasBread = _stores.Exists(store => GoodKinds.Foods.Any(food => GoodKinds.Of(food).Home == HomeUse.EachDay && Held(store, food) > 0));

        // With little food, each store gets its fair part, and none keeps all of it.
        var wanted = _stores.ToDictionary(store => store.Id, store => _near[store.Id].People is > 0 and var people ? ((long)people * Needs.FoodPerDay * FoodDays) + (Basket * Needs.FoodIn(Good.Bread)) : 0);
        var (all, sum) = (_stores.Sum(store => Needs.FoodIn(world.Get<Stock>(store).Held)), wanted.Values.Sum());
        foreach (var store in _stores)
        {
            _food[store.Id] = sum > all ? wanted[store.Id] * all / Math.Max(1, sum) : wanted[store.Id];
        }
    }

    /// <summary>Below it, the store calls the good. What is above it can go to another store.</summary>
    public int Least(Entity store, Good good)
    {
        if (!_hasHomes || ShelfRules.IsOwn(_world, store, good) || !_near.ContainsKey(store.Id))
        {
            return ShelfRules.OwnLeast(_world, store, good);
        }
        return _least.TryGetValue((store.Id, good), out var known) ? known : _least[(store.Id, good)] = Find(store, good);
    }

    /// <summary>What stays at the source when this store calls. For a number of the player, or an order, it is only what the player fixed there.</summary>
    public int Keeps(Entity source, Entity store, Good good) =>
        ShelfRules.IsOwn(_world, store, good) || Asks.AskRules.LeftToBring(_world, store, good) > 0 ? ShelfRules.OwnLeast(_world, source, good) : Least(source, good);

    public bool Calls(Entity store, Good good) => Held(store, good) < Least(store, good);

    /// <summary>The store has food for less than a day for the people near it.</summary>
    public bool IsHungry(Entity store) => HasLess(store, Needs.FoodPerDay);

    /// <summary>It has nearly nothing left. Only then somebody walks through a winter night, because the cold hurts more than a late meal.</summary>
    public bool IsEmpty(Entity store) => HasLess(store, Needs.FoodPerDay / 4);

    private bool HasLess(Entity store, int each) => _near.TryGetValue(store.Id, out var near) && near.People > 0
        && Needs.FoodIn(_world.Get<Stock>(store).Held) < (long)near.People * each;

    /// <summary>The most people who go over a long way for this store at the same time: one for each few who live near it.</summary>
    public int Walkers(Entity store) => 1 + (_near.TryGetValue(store.Id, out var near) ? near.People / 4 : 0);

    /// <summary>A trip between these places takes most of a day.</summary>
    internal static bool IsLong(Cell from, Cell to) => (long)CostMap.Straight(from, to) * Land.CellSize / CostMap.Flat > NearStore.LongWalk * 1000L;

    /// <summary>What one person carries.</summary>
    internal static int Load(Good good) => Math.Max(1, Math.Min(Weight / GoodKinds.Of(good).Weight, GoodKinds.Of(good).MostInLoad));

    private int Find(Entity store, Good good)
    {
        var held = Held(store, good);
        if (Needs.FoodIn(good) is > 0 and var feeds)
        {
            // Each food can fill the place of another one. The grain is for the time without bread.
            var lacks = (_food[store.Id] - Needs.FoodIn(_world.Get<Stock>(store).Held)) / feeds;
            var isGrain = GoodKinds.Of(good).Home is not (HomeUse.EachDay or HomeUse.Fresh);
            return Math.Max(0, lacks <= 0 ? (int)(held + lacks) : isGrain && _hasBread ? held : Called(held, (int)Math.Min(held + lacks, ShelfRules.AsMuchAsFits), good));
        }
        return Supply.HasGoal(good) ? Called(held, Math.Min(Supply.Part(_world, store, good), Storage.Limit(_world, store, good)), good) : 0;
    }

    // Nobody goes for one stone. A store with only a little less than its least calls nobody, and gives nothing.
    private static int Called(int held, int least, Good good) =>
        held >= least || least - held >= Math.Max(Load(good), least / 3) || held < least / 2 ? least : held;

    private int Held(Entity store, Good good) => _world.Get<Stock>(store).Held[good];
}

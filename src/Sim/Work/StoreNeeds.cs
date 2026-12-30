using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>What the homes that are nearest to a store need from it. It is there only when another store of the city could give it.</summary>
/// <param name="Least">Below it, the store calls the good. What is above it can go to another store.</param>
/// <param name="People">The people of these homes.</param>
/// <param name="Homes">These homes with people. Without one, the store gives nothing alone, except to a hungry one.</param>
/// <param name="IsHungry">The store has food for less than a day for them.</param>
/// <param name="IsEmpty">It has nearly nothing left. Only then somebody walks through a winter night, because the cold hurts more than a late meal.</param>
public sealed record StoreNeed(Amounts Least, int People, int Homes, bool IsHungry, bool IsEmpty);

/// <summary>
/// The least of each good in each store. A store below its least calls the good from a store above its own. The player fixes the
/// number, or it follows the homes that are nearest to the store. So bread goes to homes beside a far quarry, and stone comes back.
/// A home beside a granary counts for the food there, and for the wood in the nearest store that has any. A yard has no homes of its own,
/// because nobody eats there. It works for the homes of the store of food beside it.
/// With one store of food, or with no home near any store, only the numbers of the player count.
/// </summary>
internal static class StoreNeeds
{
    /// <summary>In days. A store wants so much food for the people who live near it.</summary>
    private const int FoodDays = 4;

    /// <summary>On top of that, the bread of one full basket: else somebody walks a long way for two loaves.</summary>
    private const int Basket = 20;

    private const int Weight = 45;

    /// <summary>Below it, the store calls the good. Where nobody lives, it is only what the player wants there.</summary>
    public static int Least(World world, Entity store, Good good) => ShelfRules.IsOwn(world, store, good) || !world.TryGet<StoreNeed>(store, out var need) || need.Homes == 0
        ? ShelfRules.OwnLeast(world, store, good) : need.Least[good];

    public static bool Calls(World world, Entity store, Good good) => Held(world, store, good) < Least(world, store, good);

    /// <summary>
    /// What stays at the source when this store calls. For a number of the player, or an order, it is only what the player fixed there.
    /// While people still bring a good to the source because the player asked, nobody takes it away again. After that, it is like all
    /// other goods, and a least keeps it there.
    /// </summary>
    public static int Keeps(World world, Entity source, Entity store, Good good)
    {
        var own = ShelfRules.OwnLeast(world, source, good);
        if (AskRules.LeftToBring(world, source, good) > 0)
        {
            return Math.Max(Held(world, source, good), own);
        }
        if (ShelfRules.IsOwn(world, store, good) || AskRules.LeftToBring(world, store, good) > 0)
        {
            return own;
        }

        // The store of a camp where nobody lives works as if there were no other store. It gives only food to a hungry one.
        return !world.TryGet<StoreNeed>(source, out var need) || need.Homes > 0 ? Least(world, source, good)
            : Needs.FoodIn(good) > 0 && IsHungry(world, store) ? Math.Max(need.Least[good], own) : Math.Max(Held(world, source, good), own);
    }

    public static bool IsHungry(World world, Entity store) => world.TryGet<StoreNeed>(store, out var need) && need.IsHungry;

    public static bool IsEmpty(World world, Entity store) => world.TryGet<StoreNeed>(store, out var need) && need.IsEmpty;

    /// <summary>The most people who go over a long way for this store at the same time: one for each few who live near it.</summary>
    public static int Walkers(World world, Entity store) => 1 + (world.TryGet<StoreNeed>(store, out var need) ? need.People / 4 : 0);

    /// <summary>A trip between these places takes most of a day.</summary>
    internal static bool IsLong(Cell from, Cell to) => (long)CostMap.Straight(from, to) * Land.CellSize / CostMap.Flat > NearStore.LongWalk * 1000L;

    /// <summary>What one person carries.</summary>
    internal static int Load(Good good) => Math.Max(1, Math.Min(Weight / GoodKinds.Of(good).Weight, GoodKinds.Of(good).MostInLoad));

    /// <summary>Keeps <see cref="StoreNeed"/> true.</summary>
    internal static void Look(World world, int city, IReadOnlyList<Entity> stores)
    {
        var shelves = stores.Select(store => new Shelf(store, world.Get<Building>(store).Kind, world.Get<Stock>(store).Held)).ToArray();
        if (Array.FindAll(shelves, shelf => shelf.Kind.StoresFood).Length > 1)
        {
            foreach (var (home, household) in Ownership.All<Household>(world, city))
            {
                if (world.TryGet<NearStore>(home, out var near) && Array.Find(shelves, shelf => shelf.Store.Id == near.Store) is { } its)
                {
                    (its.People, its.Homes) = (its.People + household.People, its.Homes + 1);
                    if (!its.Kind.Stores(Good.Wood) && NearestWithWood(world, home, shelves) is { } other)
                    {
                        other.Homes++;
                    }
                }
            }
        }
        foreach (var yard in shelves.Where(shelf => !shelf.Kind.StoresFood))
        {
            yard.Homes = Math.Max(yard.Homes, HomesBeside(world, yard, shelves));
        }
        if (!Array.Exists(shelves, shelf => shelf.Homes > 0))
        {
            foreach (var store in stores)
            {
                world.Remove<StoreNeed>(store);
            }
            return;
        }
        AddComing(world, shelves);
        ShareFood(world, shelves);
        foreach (var shelf in shelves)
        {
            var day = (long)shelf.People * Needs.FoodPerDay;
            var least = shelf.Least;
            foreach (var good in GoodKinds.All.Where(Supply.HasGoal))
            {
                least = least.With(good, shelf.Homes == 0 ? shelf.Held[good]
                    : Called(shelf.Held[good], Math.Min(Supply.Part(world, shelf.Store, good), Storage.Limit(world, shelf.Store, good)), good));
            }
            var next = new StoreNeed(least, shelf.People, shelf.Homes, shelf.Food < day, shelf.Food < day / 4);
            if (!world.TryGet<StoreNeed>(shelf.Store, out var before) || before != next)
            {
                world.Set(shelf.Store, next);
            }
        }
    }

    // The straight line is enough: the granary beside the home is there, so this side of the river has a store too.
    private static Shelf? NearestWithWood(World world, Entity home, Shelf[] shelves)
    {
        var (best, least) = ((Shelf?)null, int.MaxValue);
        foreach (var shelf in shelves)
        {
            if (shelf.Kind.Stores(Good.Wood) && HomeSystem.Metres(world.Get<Building>(home), world.Get<Building>(shelf.Store)) is var way && way < least)
            {
                (best, least) = (shelf, way);
            }
        }
        return best;
    }

    private static int HomesBeside(World world, Shelf yard, Shelf[] shelves)
    {
        var (homes, least) = (0, NearStore.LongWalk);
        foreach (var shelf in shelves)
        {
            if (shelf.Kind.StoresFood && HomeSystem.Metres(world.Get<Building>(yard.Store), world.Get<Building>(shelf.Store)) is var way && way < least)
            {
                (homes, least) = (shelf.Homes, way);
            }
        }
        return homes;
    }

    // What people carry to a store lies there soon, so nobody calls it a second time.
    private static void AddComing(World world, Shelf[] shelves)
    {
        foreach (var (person, errand) in world.All<Errand>())
        {
            if (errand.Kind == ErrandKind.Haul && Needs.FoodIn(errand.Good) > 0 && Array.Find(shelves, shelf => shelf.Store.Id == errand.To) is { } its)
            {
                var carried = errand.By == 0 && errand.From == 0 && world.TryGet<Hands>(person, out var hands) ? hands.Holds(errand.Good) : errand.Amount;
                its.Coming = its.Coming.With(errand.Good, carried);
            }
        }
    }

    // Each food can fill the place of another one, so all of them share one gap, and all share what a store can give. The grain is for
    // the time without bread. When the food is short, each store gets its fair part, and none keeps all of it.
    private static void ShareFood(World world, Shelf[] shelves)
    {
        var hasBread = Array.Exists(shelves, shelf => GoodKinds.Foods.Any(food => GoodKinds.Of(food).Home == HomeUse.EachDay && shelf.Held[food] > 0));
        Good[] foods = [.. GoodKinds.Foods.Where(food => !hasBread || GoodKinds.Of(food).Home is HomeUse.EachDay or HomeUse.Fresh).OrderBy(food => GoodKinds.Of(food).Home == HomeUse.EachDay ? 0 : 1)];
        var (all, sum) = (shelves.Sum(shelf => shelf.Food), shelves.Sum(shelf => shelf.Wanted));
        var (spare, last) = (Amounts.Empty, Amounts.Empty);
        foreach (var shelf in shelves)
        {
            shelf.Target = sum > all ? shelf.Wanted * all / Math.Max(1, sum) : shelf.Wanted;
            shelf.Least = GoodKinds.Foods.Aggregate(Amounts.Empty, (least, food) => least.With(food, shelf.Held[food]));
            var over = Math.Max(0, shelf.Food - shelf.Target);
            foreach (var food in foods.Where(food => AskRules.LeftToBring(world, shelf.Store, food) == 0))
            {
                // Some of each food, so the homes here keep the same variety.
                var units = (int)(shelf.Held[food] * over / Math.Max(1, shelf.Food));
                shelf.Least = shelf.Least.With(food, -units);
                (spare, last) = shelf.Homes > 0 ? (spare.With(food, units), last) : (spare, last.With(food, units));
            }
        }
        foreach (var shelf in shelves)
        {
            var lacks = shelf.Target - shelf.Food - Needs.FoodIn(shelf.Coming);

            // Nobody goes for two loaves, when the store has nearly enough.
            if (lacks <= 0 || (lacks < Math.Max(Basket * Needs.FoodIn(Good.Bread), shelf.Target / 3) && shelf.Food + Needs.FoodIn(shelf.Coming) >= shelf.Target / 2))
            {
                continue;
            }
            var isHungry = shelf.Food < (long)shelf.People * Needs.FoodPerDay;
            foreach (var food in foods)
            {
                var there = spare[food] + (isHungry ? last[food] : 0);
                var units = (int)Math.Min((lacks + Needs.FoodIn(food) - 1) / Needs.FoodIn(food), there);
                if (units <= 0 || (units < Load(food) && units == there && !isHungry))
                {
                    continue;
                }
                lacks = Math.Max(0, lacks - ((long)units * Needs.FoodIn(food)));
                var first = Math.Min(units, spare[food]);
                (spare, last) = (spare.With(food, -first), last.With(food, first - units));
                shelf.Least = shelf.Least.With(food, shelf.Coming[food] + units);
            }
        }
    }

    // Nobody goes for one stone. A store with only a little less than its least calls nobody, and gives nothing.
    private static int Called(int held, int least, Good good) =>
        held >= least || least - held >= Math.Max(Load(good), least / 3) || held < least / 2 ? least : held;

    private static int Held(World world, Entity store, Good good) => world.Get<Stock>(store).Held[good];

    // One store during a look.
    private sealed class Shelf(Entity store, BuildingKind kind, Amounts held)
    {
        public Entity Store => store;

        public BuildingKind Kind => kind;

        public Amounts Held => held;

        public long Food { get; } = Needs.FoodIn(held);

        public Amounts Coming { get; set; } = Amounts.Empty;

        public int People { get; set; }

        public int Homes { get; set; }

        public Amounts Least { get; set; } = Amounts.Empty;

        /// <summary>The food for some days, and what this store gets of it when the food is short.</summary>
        public long Wanted => People == 0 ? 0 : ((long)People * Needs.FoodPerDay * FoodDays) + (Basket * Needs.FoodIn(Good.Bread));

        public long Target { get; set; }
    }
}

using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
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
/// <param name="IsHungry">The store has food for less than a day for them.</param>
/// <param name="IsEmpty">It has nearly nothing left. Only then somebody walks through a winter night, because the cold hurts more than a late meal.</param>
public sealed record StoreNeed(Amounts Least, int People, bool IsHungry, bool IsEmpty);

/// <summary>
/// The least of each good in each store. A store below its least calls the good from a store above its own. The player fixes the
/// number, or it follows the homes that are nearest to the store. So bread goes to homes beside a far quarry, and stone comes back.
/// With one store, or with no home near any store, only the numbers of the player count.
/// </summary>
internal static class StoreNeeds
{
    /// <summary>In days. A store wants so much food for the people who live near it.</summary>
    private const int FoodDays = 4;

    /// <summary>On top of that, the bread of one full basket: else somebody walks a long way for two loaves.</summary>
    private const int Basket = 20;

    private const int Weight = 45;

    public static int Least(World world, Entity store, Good good) => ShelfRules.IsOwn(world, store, good) || !world.TryGet<StoreNeed>(store, out var need)
        ? ShelfRules.OwnLeast(world, store, good) : need.Least[good];

    public static bool Calls(World world, Entity store, Good good) => Held(world, store, good) < Least(world, store, good);

    /// <summary>What stays at the source when this store calls. For a number of the player, or an order, it is only what the player fixed there.</summary>
    public static int Keeps(World world, Entity source, Entity store, Good good) =>
        ShelfRules.IsOwn(world, store, good) || AskRules.LeftToBring(world, store, good) > 0 ? ShelfRules.OwnLeast(world, source, good) : Least(world, source, good);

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
        var people = stores.ToDictionary(store => store.Id, _ => 0);
        if (stores.Count > 1)
        {
            foreach (var (home, household) in Ownership.All<Household>(world, city))
            {
                if (world.TryGet<NearStore>(home, out var near) && people.TryGetValue(near.Store, out var known))
                {
                    people[near.Store] = known + household.People;
                }
            }
        }
        if (people.Values.All(count => count == 0))
        {
            foreach (var store in stores)
            {
                world.Remove<StoreNeed>(store);
            }
            return;
        }
        var hasBread = stores.Any(store => GoodKinds.Foods.Any(food => GoodKinds.Of(food).Home == HomeUse.EachDay && Held(world, store, food) > 0));

        // With little food, each store gets its fair part, and none keeps all of it.
        long Wanted(Entity store) => people[store.Id] is > 0 and var count ? ((long)count * Needs.FoodPerDay * FoodDays) + (Basket * Needs.FoodIn(Good.Bread)) : 0;
        var (all, sum) = (stores.Sum(store => Food(world, store)), stores.Sum(Wanted));
        foreach (var store in stores)
        {
            var (held, near) = (Food(world, store), people[store.Id]);
            var food = sum > all ? Wanted(store) * all / Math.Max(1, sum) : Wanted(store);
            var least = Amounts.Empty;
            foreach (var good in GoodKinds.All)
            {
                least = least.With(good, Needs.FoodIn(good) > 0 ? OfFood(world, store, good, food - held, hasBread)
                    : Supply.HasGoal(good) ? Called(Held(world, store, good), Math.Min(Supply.Part(world, store, good), Storage.Limit(world, store, good)), good) : 0);
            }
            var next = new StoreNeed(least, near, held < (long)near * Needs.FoodPerDay, held < (long)near * Needs.FoodPerDay / 4);
            if (!world.TryGet<StoreNeed>(store, out var before) || before != next)
            {
                world.Set(store, next);
            }
        }
    }

    // Each food can fill the place of another one. The grain is for the time without bread.
    private static int OfFood(World world, Entity store, Good good, long missing, bool hasBread)
    {
        var (held, lacks) = (Held(world, store, good), missing / Needs.FoodIn(good));
        var isGrain = GoodKinds.Of(good).Home is not (HomeUse.EachDay or HomeUse.Fresh);
        return Math.Max(0, lacks <= 0 ? (int)Math.Max(0, held + lacks) : isGrain && hasBread ? held : Called(held, (int)Math.Min(held + lacks, ShelfRules.AsMuchAsFits), good));
    }

    // Nobody goes for one stone. A store with only a little less than its least calls nobody, and gives nothing.
    private static int Called(int held, int least, Good good) =>
        held >= least || least - held >= Math.Max(Load(good), least / 3) || held < least / 2 ? least : held;

    private static long Food(World world, Entity store) => Needs.FoodIn(world.Get<Stock>(store).Held);

    private static int Held(World world, Entity store, Good good) => world.Get<Stock>(store).Held[good];
}

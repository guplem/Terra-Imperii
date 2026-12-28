using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Work;

/// <summary>How many people the goods of this store call now.</summary>
/// <param name="People">The people who bring all that waits in a part of a day.</param>
/// <param name="IsLate">A place is full, or goods lie on the ground for long. Then also somebody with another job comes.</param>
/// <param name="Since">The last tick when so many people had work. A while later, the store calls fewer.</param>
public sealed record StoreCall(int People, bool IsLate, long Since);

/// <summary>What waits for one store.</summary>
/// <param name="Ticks">The time of one person to bring all of it.</param>
/// <param name="IsFar">A goal is far, and a full load for it waits.</param>
/// <param name="IsLate">A place is full, or goods lie on the ground for long.</param>
public readonly record struct StoreWait(long Ticks, bool IsFar, bool IsLate);

/// <summary>
/// The people of the stores. A store has a goal for each good, <see cref="ShelfRules"/> says which, and its people bring goods until
/// all goals are met (<see cref="TaskBoard"/>). What waits for the store calls them, and never the size of the city. They still help
/// the others after the own store, so the city counts them as helpers.
/// </summary>
public static class StoreWork
{
    /// <summary>In a smaller village, a store takes nobody from the helpers of the city.</summary>
    private const int CityAt = 30;

    /// <summary>One adult in so many helps: a free person, or one who works in a store.</summary>
    internal const int HelperShare = 4;

    /// <summary>One adult in so many always stays without a job, also in a large city.</summary>
    internal const int FreeShare = 8;

    /// <summary>So many people come that all the goods are home in this time.</summary>
    private const int Shift = Calendar.TicksPerDay / 4;

    /// <summary>With nothing left to bring, a person stays for so long. Else people change their work with each load.</summary>
    private const int Patience = Calendar.TicksPerDay / 4;

    /// <summary>To look at all goods takes time, and they do not change in ten seconds.</summary>
    private const int Pause = 100;

    /// <summary>The weight that a normal adult carries, and the way of that person in a tick with a load on one half of it.</summary>
    private const int Load = 45;
    private const int Pace = 185;

    /// <summary>To take a load and to put it down.</summary>
    private const int Handling = 20;

    /// <summary>To fetch a cart, to fill it, to empty it and to bring it home.</summary>
    private const int CartPause = 300;

    /// <summary>A fresh pile often has somebody who comes for it.</summary>
    private const int LongOnTheGround = Calendar.TicksPerDay / 2;

    /// <summary>The people that the city wants in this store now, with the seller of a store that sells. The player can give more people to it.</summary>
    public static int Wanted(World world, Entity store) =>
        !Storage.IsStore(world, store) ? 0 : (CallOf(world, store)?.People ?? 0) + (world.Has<Money.Selling>(store) ? 1 : 0);

    /// <summary>Goods wait for this store for too long.</summary>
    public static bool IsLate(World world, Entity store) => CallOf(world, store) is { IsLate: true, People: > 0 };

    /// <summary>Something waits outside that the store still takes. Without it, everything is in its place.</summary>
    public static bool HasWork(World world, Entity store) => Look(world, Ownership.Of(world, store), true).GetValueOrDefault(store.Id).Ticks > 0;

    private static StoreCall? CallOf(World world, Entity store) => world.TryGet<StoreCall>(store, out var call) ? call : null;

    internal static List<Entity> Ready(World world, int city) =>
        [.. Ownership.All<Building>(world, city).Where(item => item.Component.Role == Role.Store && Storage.IsReady(world, item.Entity)).Select(item => item.Entity)];

    /// <summary>Keeps <see cref="StoreCall"/> true.</summary>
    internal static void Watch(World world, int city)
    {
        var stores = Ready(world, city);
        if (world.Now % Pause != 0 && stores.TrueForAll(world.Has<StoreCall>))
        {
            return;
        }
        var all = Look(world, city);
        var first = Money.CoinRules.BudgetOf(world, city).First;
        foreach (var store in stores)
        {
            var now = all.GetValueOrDefault(store.Id);
            var (before, people) = (CallOf(world, store), People(now, Money.Shops.Jobs(world, store), first));
            if (before is null || people >= before.People || world.Now - before.Since >= Patience)
            {
                world.Set(store, new StoreCall(people, now.IsLate, world.Now));
            }
            else if (before.IsLate != now.IsLate)
            {
                world.Set(store, before with { IsLate = now.IsLate });
            }
        }
    }

    /// <param name="waiting">What waits for the store.</param>
    /// <param name="jobs">The most people who work there.</param>
    /// <param name="first">The work that pays more. When it is to carry, half as many again do it.</param>
    internal static int People(StoreWait waiting, int jobs, Money.WorkPart first = Money.WorkPart.None)
    {
        if (jobs == 0 || (!waiting.IsFar && !waiting.IsLate))
        {
            return 0;
        }
        var usual = (int)Math.Clamp((waiting.Ticks + Shift - 1) / Shift, 1, jobs);
        return Math.Min(jobs, first == Money.WorkPart.Carry ? Up(usual * 3, 2) : usual);
    }

    /// <summary>What waits for each store: the goods that places made and that lie on the ground, up to the goals.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city.</param>
    /// <param name="withFresh">Count also what lies on the ground since a short time. It calls nobody yet.</param>
    internal static Dictionary<int, StoreWait> Look(World world, int city, bool withFresh = false)
    {
        Dictionary<int, StoreWait> all = [];
        List<(Entity Entity, Cell Door)> stores = [.. Ready(world, city).Select(store => (store, Actions.Reach.Goal(world, store)))];
        if (stores.Count == 0)
        {
            return all;
        }
        foreach (var (place, building) in Ownership.All<Building>(world, city))
        {
            if (building.Kind.ShelfLimit > 0 || !world.TryGet<Stock>(place, out var stock) || stock.Held.Total == 0 || world.Has<Site>(place))
            {
                continue;
            }
            foreach (var good in GoodKinds.All)
            {
                if (stock.Held[good] > 0 && GoodKinds.Of(good).Stored && !Storage.IsOnTable(building.Kind, good) && Storage.Offers(world, place, good) && !Storage.Wants(world, place, good))
                {
                    Add(place, good, stock.Held[good], PickUps.IsFull(world, city, place, good));
                }
            }
        }
        foreach (var (pile, content) in Ownership.All<Pile>(world, city))
        {
            if ((withFresh || world.Now - content.Since >= LongOnTheGround) && GoodKinds.Of(content.Good).Stored && !Pastimes.StageFeast.IsKept(world, pile) && !Homes.OwnLogs.IsKept(world, pile))
            {
                Add(pile, content.Good, content.Amount, true);
            }
        }
        foreach (var (cart, carrier) in Ownership.All<Carrier>(world, city))
        {
            // Somebody took a break and left it, and will often come back.
            if (withFresh && carrier is { Leader: 0, Load: not Good.None })
            {
                Add(cart, carrier.Load, carrier.Holds(carrier.Load), false);
            }
        }
        return all;

        // By hand, or with a cart when that is faster.
        long Time(Good good, int amount, int load, int way)
        {
            var time = Up(amount, load) * ((2L * way / Pace) + Handling);
            foreach (var (_, carrier) in Ownership.All<Carrier>(world, city))
            {
                time = Math.Min(time, Up(amount, Math.Max(1, carrier.Kind.Capacity(good))) * ((2L * way * 100 / (Pace * carrier.Kind.Pace)) + CartPause));
            }
            return time;
        }

        void Add(Entity from, Good good, int amount, bool isLate)
        {
            var start = Actions.Reach.Goal(world, from);
            var (best, least, most) = (default((Entity Entity, Cell Door)), int.MaxValue, 0);
            foreach (var store in stores)
            {
                var goal = Storage.Limit(world, store.Entity, good);
                var room = Storage.Room(world, store.Entity, good);
                var apart = Paths.CostMap.Straight(start, store.Door) - (TaskBoard.LowShelf * room / Math.Max(1, goal));
                if (room > 0 && apart < least)
                {
                    (best, least, most) = (store, apart, goal);
                }
            }
            if (least == int.MaxValue)
            {
                return;
            }
            var load = Math.Max(1, Load / GoodKinds.Of(good).Weight);
            amount = Math.Min(amount, Storage.Room(world, best.Entity, good));
            var way = Paths.CostMap.Straight(start, best.Door) / Paths.CostMap.Flat * Land.CellSize;
            var now = all.GetValueOrDefault(best.Entity.Id);
            all[best.Entity.Id] = new(now.Ticks + Time(good, amount, load, way),
                now.IsFar || (amount >= load && Storage.Held(world, best.Entity, good) < most / 2), now.IsLate || isLate);
        }
    }

    /// <summary>The fewest people without a job, with this many people in the stores.</summary>
    /// <param name="people">All people of the city.</param>
    /// <param name="adults">The adults.</param>
    /// <param name="carriers">The people of the stores.</param>
    /// <param name="first">The work that pays more: the workplaces call a part of the helpers, or the sites keep more of them.</param>
    internal static int LeastFree(int people, int adults, int carriers, Money.WorkPart first = Money.WorkPart.None)
    {
        var usual = people < CityAt ? Up(adults, HelperShare) : Math.Max(Up(adults, FreeShare), Up(adults, HelperShare) - carriers);
        return first switch
        {
            Money.WorkPart.Gather => Up(usual * 2, 3),
            Money.WorkPart.Build => Up(usual * 4, 3),
            _ => usual,
        };
    }

    private static int Up(int number, int share) => (number + share - 1) / share;
}

using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Work;

/// <summary>What a store says about its goods.</summary>
public enum StoreState : byte
{
    /// <summary>Nothing outside waits for the way to this store.</summary>
    Idle,

    /// <summary>Goods wait outside, and the store takes them.</summary>
    Waits,

    /// <summary>A shelf is full to the top, and more of the good waits outside.</summary>
    NoRoom,
}

/// <summary>How many people the goods of this store call now.</summary>
/// <param name="People">The people who bring all that waits in a part of a day.</param>
/// <param name="IsLate">A place is full, or goods lie on the ground for long. Then also somebody with another job comes.</param>
/// <param name="State">What the store says about its goods.</param>
/// <param name="Since">The last tick when so many people had work. A while later, the store calls fewer.</param>
public sealed record StoreCall(int People, bool IsLate, StoreState State, long Since);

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

    /// <summary>The people that the city wants in this store now, with the seller of a store that sells. The player can give more people to it.</summary>
    public static int Wanted(World world, Entity store) =>
        !Storage.IsStore(world, store) ? 0
            : Math.Min(Money.Shops.Jobs(world, store), (CallOf(world, store)?.People ?? 0) + (world.Has<Money.Selling>(store) ? 1 : 0));

    /// <summary>Goods wait for this store for too long.</summary>
    public static bool IsLate(World world, Entity store) => CallOf(world, store) is { IsLate: true, People: > 0 };

    /// <summary>What the store says about its goods. A new store says nothing before the first look.</summary>
    public static StoreState? StateOf(World world, Entity store) => CallOf(world, store)?.State;

    /// <summary>Each good that the store takes is up to its goal.</summary>
    public static bool IsMet(World world, Entity store) =>
        Array.TrueForAll([.. GoodKinds.All], good => Storage.Held(world, store, good) >= Storage.Limit(world, store, good));

    private static StoreCall? CallOf(World world, Entity store) => world.TryGet<StoreCall>(store, out var call) ? call : null;

    internal static List<Entity> Ready(World world, int city) =>
        [.. Ownership.All<Building>(world, city).Where(item => item.Component.Role == Role.Store && Storage.IsReady(world, item.Entity)).Select(item => item.Entity)];

    /// <summary>Keeps <see cref="StoreCall"/> true.</summary>
    internal static void Watch(World world, Paths.Ways ways, int city)
    {
        var stores = Ready(world, city);
        if (world.Now % Pause != 0 && stores.TrueForAll(world.Has<StoreCall>))
        {
            return;
        }
        var look = new StoreLook(world, ways, city, stores);
        var first = Money.CoinRules.BudgetOf(world, city).First;
        foreach (var store in stores)
        {
            var (now, before) = (look.Of(store), CallOf(world, store));
            var people = People(now, Money.Shops.Jobs(world, store), first, before is { People: > 0 });
            if (before is null || people >= before.People || world.Now - before.Since >= Patience)
            {
                world.Set(store, new StoreCall(people, now.IsLate, now.State, world.Now));
            }
            else if (before.IsLate != now.IsLate || before.State != now.State)
            {
                world.Set(store, before with { IsLate = now.IsLate, State = now.State });
            }
        }
    }

    /// <param name="waiting">What waits for the store.</param>
    /// <param name="jobs">The most people who work there.</param>
    /// <param name="first">The work that pays more. When it is to carry, half as many again do it.</param>
    /// <param name="isAtWork">Somebody works for the store now, and goes on until the goals are met.</param>
    internal static int People(StoreWait waiting, int jobs, Money.WorkPart first = Money.WorkPart.None, bool isAtWork = false)
    {
        if (jobs == 0 || (!waiting.IsFar && !waiting.IsLate && !(isAtWork && waiting.HasLoad)))
        {
            return 0;
        }
        var usual = (int)Math.Clamp((waiting.Ticks + Shift - 1) / Shift, 1, jobs);
        return Math.Min(jobs, first == Money.WorkPart.Carry ? Up(usual * 3, 2) : usual);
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

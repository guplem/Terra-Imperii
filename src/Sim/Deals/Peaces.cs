using Terra.Sim.Core;
using Terra.Sim.Diplomacy;

namespace Terra.Sim.Deals;

/// <summary>
/// The lengths of a peace, and what each one does. A short one costs little and lets the old wrongs sleep: they come back at its end.
/// The longer ones settle them for ever, when somebody pays the price.
/// </summary>
public static class Peaces
{
    /// <summary>The lengths, in seasons.</summary>
    public const int Season = 1;
    public const int Year = 4;
    public const int ThreeYears = 12;

    private const int TicksPerSeason = Calendar.TicksPerYear / 4;

    /// <summary>In tenths of a point. Who gives its word for three years wants more than a load for it, or is afraid.</summary>
    private const int LongBond = 120;

    public static IReadOnlyList<int> Lengths { get; } = [Season, Year, ThreeYears];

    /// <summary>The two cities promised each other that nobody attacks.</summary>
    public static bool Are(World world, int a, int b) => Find(world, a, b).Length > 0;

    internal static long Ends(World world, DealPart peace) => world.Now + ((long)peace.Seasons * TicksPerSeason);

    /// <summary>A longer peace can take the place of the one that goes on. The same one again cannot, and a shorter one neither.</summary>
    internal static bool IsLonger(World world, int a, int b, int seasons) =>
        Find(world, a, b).All(item => (long)seasons * TicksPerSeason > item.Promise.Due - world.Now + TicksPerSeason - 1);

    /// <summary>What the old wrongs cost in a peace of this length, and what the length itself costs. In tenths of a point.</summary>
    internal static int Price(DealPart peace, int wrongs) => peace.Seasons switch
    {
        // Four short ones in a row cost as much as a year, and settle nothing.
        Season => wrongs / 4,
        ThreeYears => (wrongs * 3 / 2) + LongBond,
        _ => wrongs,
    };

    /// <summary>What a calm neighbor is worth in this time, from its worth in a year. Else a frightened city pays the same for each season.</summary>
    internal static int Worth(DealPart peace, int year) => peace.Seasons switch { Season => year / 4, ThreeYears => year * 3 / 2, _ => year };

    /// <summary>The trust for a peace that both kept. So four short ones earn no more than a year.</summary>
    internal static int Praise(DealPart peace) => peace.Seasons switch { Season => 2, ThreeYears => 12, _ => 6 };

    /// <summary>The old wrongs only sleep in this deal.</summary>
    internal static bool IsShort(Deal deal) => (deal.Gives.Find(DealKind.Peace) ?? deal.Gets.Find(DealKind.Peace)) is { Seasons: Season };

    /// <summary>The soldiers go home, the war ends and the doors open. The price of the deal pays for the old wrongs. See <see cref="OldWrong"/>.</summary>
    internal static void Make(World world, Entity entity, Deal deal)
    {
        var (a, b) = (deal.From, deal.To);
        foreach (var (promise, known) in Find(world, a, b))
        {
            Replace(world, promise, new(known.Deal));
        }
        foreach (var (victim, offender) in ((int, int)[])[(a, b), (b, a)])
        {
            OldWrongs.Settle(world, entity, victim, offender);
            if (Relations.Of(world, victim, offender).Stance == Stance.Closed)
            {
                Relations.Change(world, victim, offender, relation => relation with { Stance = Stance.Open, Since = world.Now, NextOffer = 0 });
            }
            // A short one can open the doors long before, and the longer one settles what is behind them.
            if (!IsShort(deal))
            {
                Relations.Reconcile(world, victim, offender);
            }
            if (Raids.Find(world, victim, offender) is { } raid)
            {
                Raids.End(world, raid.Entity, raid.Raid, false);
            }
        }
        Raids.StopFights(world, a, b);
        Wars.End(world, a, b);
    }

    // What slept wakes up here, so the new peace can settle it. Nobody gets praise for a peace that did not come to its end.
    private static void Replace(World world, Entity promise, Entity old)
    {
        if (world.TryGet<Deal>(old, out var deal) && IsShort(deal))
        {
            OldWrongs.Close(world, old, deal.From, deal.To);
        }
        Promises.End(world, promise, world.Get<Promise>(promise));
        if (DealRules.PromisesOf(world, old).Count == 0)
        {
            OldWrongs.Close(world, old);
            world.Destroy(old);

            // The rest of the deal is done, and the longer peace goes on with this part. A peace alone gave nothing yet.
            if (!deal!.Gives.Items.Concat(deal.Gets.Items).All(part => part.Kind == DealKind.Peace))
            {
                DealRules.CountKept(world, deal);
            }
        }
    }

    private static (Entity Entity, Promise Promise)[] Find(World world, int a, int b) =>
    [
        .. world.All<Promise>().Where(item => item.Component.Part.Kind == DealKind.Peace
            && ((item.Component.Giver == a && item.Component.Taker == b) || (item.Component.Giver == b && item.Component.Taker == a))),
    ];
}

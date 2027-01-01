using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Notices;

/// <summary>Which notices are one, and which ones stand alone.</summary>
public static class NoticeRules
{
    /// <summary>What happens in the same minute has one reason: a family that comes, or a deal that ends.</summary>
    private const int Together = 60 * World.TicksPerSecond;

    /// <summary>Each place or person with this problem has a notice of its own.</summary>
    internal static bool IsForEach(NoticeKind kind) => kind is NoticeKind.FewTrees or NoticeKind.LittleLeftToDig;

    /// <summary>What a problem shares with the one of the last look. The soldiers who gather are the ones who come.</summary>
    internal static (NoticeKind, int) KeyOf(Notice notice) =>
        (notice.Kind == NoticeKind.SoldiersCome ? NoticeKind.SoldiersGather : notice.Kind, IsForEach(notice.Kind) ? notice.Place : 0);

    /// <summary>The person is one of those whom a problem of this kind counts.</summary>
    public static bool Suffers(World world, NoticeKind kind, Entity person) => PeopleProblems.Suffers(world, kind, person);

    /// <summary>
    /// For so many ticks, the same news again makes a higher number and no second notice. A loss needs one row for each cause, and
    /// several carriers bring one present or one load of a trade.
    /// </summary>
    public static int Joins(NoticeKind kind) => kind switch
    {
        >= NoticeKind.DiedOfAge and <= NoticeKind.DiedInCombat or NoticeKind.FamilyLeft or NoticeKind.TradeMissed or NoticeKind.TradeWaits or NoticeKind.GiftCame or NoticeKind.NoWayThere or NoticeKind.NoWayHome or NoticeKind.NobodyThere => Calendar.TicksPerDay,
        // Closed doors end all trades with a neighbor at once, and several parts of a deal can end together.
        NoticeKind.FamilyCame or NoticeKind.TradeStopped or NoticeKind.PartLapsed => Together,
        _ => 0,
    };
}

/// <summary>Things that happen once.</summary>
public static class News
{
    /// <summary>The rules keep the news for so long.</summary>
    public const int Lasts = Calendar.TicksPerDay;

    /// <summary>What the news tells of is at another place now, so the camera must go there.</summary>
    internal static void Move(World world, NoticeKind kind, Position at, int city = Ownership.FirstCity)
    {
        foreach (var (entity, notice) in world.All<Notice>())
        {
            if (city == Ownership.FirstCity && notice.Kind == kind)
            {
                world.Set(entity, notice with { At = at });
                return;
            }
        }
    }

    /// <summary>What the news says is not true any more, so it goes away before its time.</summary>
    internal static void TakeBack(World world, NoticeKind kind, int city, int neighbor)
    {
        foreach (var (entity, notice) in world.All<Notice>())
        {
            if (city == Ownership.FirstCity && notice.Kind == kind && notice.City == neighbor)
            {
                world.Destroy(entity);
            }
        }
    }

    /// <summary>Tells it. Only the first city has news.</summary>
    /// <param name="world">The world.</param>
    /// <param name="kind">What happened.</param>
    /// <param name="severity">How bad it is.</param>
    /// <param name="at">Where.</param>
    /// <param name="place">The person or the building, or 0.</param>
    /// <param name="count">How many. The kind says what it counts.</param>
    /// <param name="city">Who hears it.</param>
    /// <param name="neighbor">The other city, or 0.</param>
    /// <param name="pieces">The pieces of knowledge.</param>
    /// <param name="then">What a click finds when the place is gone.</param>
    internal static void Report(
        World world, NoticeKind kind, Severity severity, Position at, int place = 0, int count = 1, int city = Ownership.FirstCity,
        int neighbor = 0, PieceList? pieces = null, int then = 0)
    {
        if (city != Ownership.FirstCity)
        {
            return;
        }
        var until = world.Now + Lasts;
        foreach (var (entity, old) in world.All<Notice>().ToArray())
        {
            // The number counts from the first one. Else a city with a loss each day would count for ever.
            if (old.Kind == kind && old.City == neighbor && world.Now - old.Since < NoticeRules.Joins(kind))
            {
                world.Set(entity, old with
                {
                    At = at,

                    // A family is still the same one when the next child comes. A grave is always the newest.
                    Place = kind == NoticeKind.FamilyCame ? old.Place : place,
                    Severity = (Severity)Math.Max((byte)old.Severity, (byte)severity),
                    Count = old.Count + count,
                    Until = until,
                });
                return;
            }

            // The count begins again. Two rows about the same hunger would be one too many.
            if (old.Kind == kind && old.City == neighbor && NoticeRules.Joins(kind) == Calendar.TicksPerDay)
            {
                world.Destroy(entity);
            }
        }
        world.Set(world.Create(), new Notice(kind, severity, at, place, count, world.Now, until, neighbor, then, pieces));
    }
}

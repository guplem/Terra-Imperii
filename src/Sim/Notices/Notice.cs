using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Sim.Notices;

/// <summary>What the player should know. There is at most one notice of each kind, and news of a neighbor has one for each neighbor.</summary>
public enum NoticeKind : byte
{
    // These last as long as the problem.

    /// <summary>The food of the city does not last long. The count is the number of hungry people.</summary>
    LittleFood,

    /// <summary>Homes far from water. The count is the number of these homes.</summary>
    WaterFar,

    /// <summary>People have had no water for so long that their health falls. The count is their number.</summary>
    Thirsty,

    /// <summary>People have been cold for so long that their health falls. The count is their number.</summary>
    Freezing,

    /// <summary>The wood is not enough for the winter. The count is the number of logs that are missing.</summary>
    LittleFuel,

    /// <summary>
    /// Wood camps with no tree near. It is a warning when no camp has one, else information. The count is their number.
    /// </summary>
    NoTrees,

    /// <summary>People without a home. The count is their number.</summary>
    NoHome,

    /// <summary>Very unhappy people. They work slowly and go away later. The count is their number.</summary>
    Unhappy,

    /// <summary>A family would come, but no home is free.</summary>
    HomesFull,

    /// <summary>A messenger of another city waits for an answer. The place is the number of that person.</summary>
    MessengerWaits,

    /// <summary>Our buildings on the land of another city. The count is their number.</summary>
    OnForeignLand,

    /// <summary>Only one person knows something, or nobody any more, and no school keeps it. The count is the number of pieces.</summary>
    KnowledgeFades,

    /// <summary>Fields that get too little water in every year. The count is their number.</summary>
    DryFields,

    /// <summary>It rains little this year, and fields that live from the rain grow slowly. The count is their number.</summary>
    DryYear,

    // These are news. They stay for one day, and the count is the number of people.
    Birth,

    /// <summary>Two people married. The place is the number of the woman.</summary>
    Wedding,
    FamilyCame,
    FamilyLeft,

    // The place of a death is the number of the grave.
    DiedOfAge,
    DiedOfHunger,
    DiedOfThirst,
    DiedOfCold,
    DiedInCombat,

    /// <summary>A neighbor brought a present. The place is the number of that city, as in the next ones. The count is the number of units.</summary>
    GiftCame,

    /// <summary>A carrier came, but our store had no goods or no room for the exchange.</summary>
    TradeMissed,

    /// <summary>A neighbor ended the trade.</summary>
    TradeStopped,

    /// <summary>No carriers go today. The agreement says why.</summary>
    TradeWaits,

    /// <summary>A neighbor closed its doors to us.</summary>
    DoorsClosed,

    /// <summary>A gift opened the doors of a neighbor again.</summary>
    DoorsOpened,

    /// <summary>A messenger came about our building or our trees, and the matter is over. The place is the number of that person.</summary>
    MatterSolved,

    /// <summary>It lasts as long as half of the neighbors keep their doors closed: no family wants to live here. The place is one of them.</summary>
    NoFamilies,

    /// <summary>The city learned something. The place is the number of the person who brought it, or 0.</summary>
    Learned,

    /// <summary>A person had an idea. The place is the number of the piece that is closer now.</summary>
    NewIdea,

    /// <summary>The city forgot something. The place is the number of the piece.</summary>
    Forgotten,

    /// <summary>It lasts like a problem: people will have no warm clothes in the next winter. The count is their number.</summary>
    FewClothes,

    /// <summary>It lasts like a problem: the ground under a quarry is nearly empty. The count is the units that are left.</summary>
    LittleLeftToDig,

    /// <summary>It lasts like a problem: quarries with nothing in the ground any more. The count is their number.</summary>
    NothingLeftToDig,

    /// <summary>We and a neighbor agreed on a deal.</summary>
    DealAgreed,

    /// <summary>Both sides did all that a deal says.</summary>
    DealDone,

    /// <summary>Our messenger is home with a no. The page says what the neighbor wants.</summary>
    DealRefused,

    /// <summary>What an accepted deal needs is not there any more, so it did not begin.</summary>
    DealLapsed,

    /// <summary>One part of a deal cannot happen any more, and it is nobody's fault.</summary>
    PartLapsed,
    WeBrokeADeal,
    TheyBrokeADeal,

    /// <summary>A neighbor and our city see now what the other one sees.</summary>
    ViewShared,

    /// <summary>That is over.</summary>
    ViewEnded,

    /// <summary>It lasts as long as the soldiers of a neighbor fetch weapons to come here. The place is the number of the city.</summary>
    SoldiersGather,

    /// <summary>It lasts as long as they are on the way or here. The place is the number of the first one.</summary>
    SoldiersCome,

    /// <summary>The soldiers of a neighbor went home.</summary>
    SoldiersLeft,

    /// <summary>A wood camp still has trees, but not for long.</summary>
    FewTrees,

    /// <summary>It lasts like a problem: places that are full for half a day, although a store has room. The count is their number.</summary>
    GoodsWait,

    /// <summary>The first market has its seller and its bread, so the city begins to pay for work. The place is the market.</summary>
    PayBegins,

    /// <summary>A day later, families begin to buy at the market. The place is the market.</summary>
    SaleBegins,

    /// <summary>The chest of the city is nearly empty, so everybody earns less.</summary>
    LessPay,

    /// <summary>It lasts like a problem: when the next year is like the last one, the chest is nearly empty in it. The count is the days until then.</summary>
    ChestFalls,

    /// <summary>It lasts like a problem: the chest can pay a feast for the city.</summary>
    ChestFull,

    /// <summary>The hamlet became a town, or the town a city. The place is the number of the stage.</summary>
    NewStage,
}

public enum Severity : byte
{
    /// <summary>Good news, or advice.</summary>
    Info,

    /// <summary>There is still much time.</summary>
    Warning,

    /// <summary>People suffer now, or soon.</summary>
    Danger,
}

/// <summary>One message for the player. It is a component of its own entity, and the entity goes away with the cause.</summary>
/// <param name="Kind">The kind.</param>
/// <param name="Severity">It can rise and fall while the cause goes on.</param>
/// <param name="At">A place on the map for the camera.</param>
/// <param name="Place">The number of the building, or 0.</param>
/// <param name="Count">How many people, homes or units. The kind says which.</param>
/// <param name="Since">The tick of the start.</param>
/// <param name="Until">For news: the tick of the end. Else 0.</param>
public sealed record Notice(NoticeKind Kind, Severity Severity, Position At, int Place, int Count, long Since, long Until)
{
    /// <summary>The key of the text, such as <c>notice.LittleFood</c>.</summary>
    public string Key => $"notice.{Kind}";
}

/// <summary>Things that happen once.</summary>
public static class News
{
    private const int Lasts = Calendar.TicksPerDay;

    /// <summary>The place of such news is the number of the neighbor, so the player reads who it was.</summary>
    public static bool IsOfNeighbor(NoticeKind kind) => kind is NoticeKind.GiftCame or NoticeKind.TradeMissed or NoticeKind.TradeStopped
        or NoticeKind.TradeWaits or NoticeKind.DoorsClosed or NoticeKind.DoorsOpened
        or NoticeKind.ViewShared or NoticeKind.ViewEnded or NoticeKind.SoldiersGather or NoticeKind.SoldiersLeft
        or NoticeKind.MatterSolved
        or NoticeKind.DealAgreed or NoticeKind.DealDone or NoticeKind.DealRefused or NoticeKind.DealLapsed or NoticeKind.PartLapsed
        or NoticeKind.WeBrokeADeal or NoticeKind.TheyBrokeADeal;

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

    /// <summary>Tells it. The same news again makes the count of the day higher. Only the first city has news.</summary>
    internal static void Report(World world, NoticeKind kind, Severity severity, Position at, int place = 0, int count = 1, int city = Ownership.FirstCity)
    {
        if (city != Ownership.FirstCity)
        {
            return;
        }
        var until = world.Now + Lasts;
        foreach (var (entity, notice) in world.All<Notice>())
        {
            if (notice.Kind == kind && (notice.Place == place || !IsOfNeighbor(kind)))
            {
                // The number is of one day. Else a city with a birth each day would count for ever.
                var isSameDay = world.Now - notice.Since < Lasts;
                world.Set(entity, notice with
                {
                    At = at,
                    Place = place,
                    Severity = isSameDay ? (Severity)Math.Max((byte)notice.Severity, (byte)severity) : severity,
                    Count = isSameDay ? notice.Count + count : count,
                    Since = isSameDay ? notice.Since : world.Now,
                    Until = until,
                });
                return;
            }
        }
        world.Set(world.Create(), new Notice(kind, severity, at, place, count, world.Now, until));
    }
}

using Terra.Sim.Core;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Notices;

/// <summary>What the player should know. A problem has one notice, and news has one for each event. <see cref="NoticeRules"/> has the exceptions.</summary>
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

    /// <summary>A family would come, but no home is free. The place is a full home.</summary>
    HomesFull,

    /// <summary>
    /// A messenger of another city waits for an answer. The place is that person, and each one has a notice. No world keeps these:
    /// see <see cref="NeighborProblems.Messengers"/>.
    /// </summary>
    MessengerWaits,

    /// <summary>Our buildings on the land of another city. The count is their number.</summary>
    OnForeignLand,

    /// <summary>Fields that get too little water in every year. The count is their number.</summary>
    DryFields,

    /// <summary>It rains little this year, and fields that live from the rain grow slowly. The count is their number.</summary>
    DryYear,

    // These are news. They stay for one day, and the count is the number of people.

    /// <summary>The first child of the city. The place is the child. The next ones are only in the lives.</summary>
    Birth,

    /// <summary>The first wedding of the city. The place is the woman, and then the man.</summary>
    Wedding,

    /// <summary>A new family. The place is one of the adults.</summary>
    FamilyCame,

    /// <summary>A family that goes away. The place is one of them, and then their old home.</summary>
    FamilyLeft,

    // The place of a death is the newest grave.

    /// <summary>The first person of the city who became old and died.</summary>
    DiedOfAge,
    DiedOfHunger,
    DiedOfThirst,
    DiedOfCold,
    DiedInCombat,

    /// <summary>A neighbor brought a present. The city is that neighbor, as in the next ones. The place is the messenger, when there is one. The count is the number of units.</summary>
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

    /// <summary>It lasts as long as half of the neighbors keep their doors closed: no family wants to live here. The city is one of them.</summary>
    NoFamilies,

    /// <summary>The city learned one piece or several at once. The place is the person who brought them, or 0.</summary>
    Learned,

    /// <summary>It lasts like a problem: people will have no warm clothes in the next winter. The count is their number.</summary>
    FewClothes,

    /// <summary>It lasts like a problem: homes a long walk from each store. The count is their number.</summary>
    StoreFar,

    /// <summary>It lasts like a problem: the food near one store ends soon, and the others have enough. The place is that store. The count is the people who live near it.</summary>
    StoreRunsOut,

    /// <summary>It lasts like a problem: the ground under a quarry is nearly empty. Each place has its own. The count is the units that are left.</summary>
    LittleLeftToDig,

    /// <summary>It lasts like a problem: quarries with nothing in the ground any more. The count is their number.</summary>
    NothingLeftToDig,

    /// <summary>We and a neighbor agreed on a deal.</summary>
    DealAgreed,

    /// <summary>Our messenger is home with a no. The page says what the neighbor wants.</summary>
    DealRefused,

    /// <summary>What an accepted deal needs is not there any more, so it did not begin.</summary>
    DealLapsed,

    /// <summary>One part of a deal cannot happen any more, and it is nobody's fault.</summary>
    PartLapsed,
    WeBrokeADeal,
    TheyBrokeADeal,

    /// <summary>The time of a peace with a neighbor is over. After a short one, the old wrongs are awake again.</summary>
    PeaceEnded,

    /// <summary>A neighbor and our city see now what the other one sees.</summary>
    ViewShared,

    /// <summary>That is over.</summary>
    ViewEnded,

    /// <summary>It lasts as long as the soldiers of a neighbor fetch weapons to come here. The place is the first one that we see, or 0.</summary>
    SoldiersGather,

    /// <summary>It lasts as long as they are on the way or here. It is the same notice as the one before, and goes on.</summary>
    SoldiersCome,

    /// <summary>The soldiers of a neighbor went home.</summary>
    SoldiersLeft,

    /// <summary>A wood camp still has trees, but not for long. Each camp has its own.</summary>
    FewTrees,

    /// <summary>It lasts like a problem: places that are full for half a day, although a store has room. The count is their number.</summary>
    GoodsWait,

    /// <summary>The first market has its seller, so the city begins to pay for work, and a day later families buy there. The place is the market.</summary>
    PayBegins,

    /// <summary>The chest of the city is nearly empty, so everybody earns less.</summary>
    LessPay,

    /// <summary>It lasts like a problem: when the next year is like the last one, the chest is nearly empty in it. The count is the days until then.</summary>
    ChestFalls,

    /// <summary>It lasts like a problem: the chest can pay a feast for the city.</summary>
    ChestFull,

    /// <summary>The hamlet became a town, or the town a city. The count is the number of the stage.</summary>
    NewStage,

    /// <summary>The first family paid for what it took. The count is the coins, and the place is the market or the store.</summary>
    FirstSale,

    /// <summary>Our people turned round on the way to a neighbor. The place is one of them.</summary>
    NoWayThere,

    /// <summary>Somebody of ours stands far from home, and the way back is closed.</summary>
    NoWayHome,

    /// <summary>All people of a neighbor are gone, and with them our deal.</summary>
    NobodyThere,

    /// <summary>It lasts like a problem: families earn nearly nothing for days, and think of leaving. The count is the people.</summary>
    NoPay,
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
/// <param name="Place">The person or the building that it is about, or 0. <see cref="NoticeThings"/> says what is there now.</param>
/// <param name="Count">How many people, homes or units. The kind says which.</param>
/// <param name="Since">The tick of the start.</param>
/// <param name="Until">For news: the tick of the end. Else 0.</param>
/// <param name="City">The neighbor that it is about, or 0.</param>
/// <param name="Then">What a click finds when <paramref name="Place"/> is gone, or 0.</param>
/// <param name="Pieces">The pieces of knowledge that it is about, or null.</param>
public sealed record Notice(
    NoticeKind Kind, Severity Severity, Position At, int Place, int Count, long Since, long Until, int City = 0, int Then = 0, PieceList? Pieces = null)
{
    /// <summary>The first piece, or none.</summary>
    public Piece Piece => Pieces?.Items is [var first, ..] ? first : Piece.None;

    /// <summary>The key of the text, such as <c>notice.LittleFood</c>.</summary>
    public string Key => $"notice.{Kind}";
}

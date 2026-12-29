namespace Terra.Sim.Core;

/// <summary>Why the rules refuse an order or an action. The screen has one text for each.</summary>
public enum Refusal : byte
{
    None,

    // A place for a building.
    OutsideTheMap,
    Water,
    TooSteep,

    /// <summary>The ground has nothing that this building digs, such as stone for a quarry.</summary>
    NeedsStone,
    NotFertile,
    SomethingInTheWay,

    /// <summary>No rule uses it now: people cut the trees of a site before they build.</summary>
    TreesInTheWay,
    GoodsInTheWay,
    NoWayIn,
    BlocksAnEntrance,
    FieldInParts,
    TooFarFromTheFarm,
    TooLarge,

    // An action or an order.
    Gone,
    TooFar,
    HandsFull,
    HandsEmpty,
    NothingThere,
    NoRoom,
    WrongPlace,
    NotReady,
    NoJobs,
    TooYoung,

    /// <summary>The order has a missing part or an unknown value. Only another computer can send one.</summary>
    Malformed,

    /// <summary>The player controls this body directly.</summary>
    UnderControl,

    /// <summary>The person is on the way out of the city for ever.</summary>
    LeavesTheCity,

    /// <summary>It belongs to another city.</summary>
    NotOurs,

    /// <summary>No healthy, rested person has free hands.</summary>
    NobodyCanGo,

    /// <summary>Nobody in the city knows how to make this building. See <c>Sim.Knowledge</c>.</summary>
    NotKnown,

    /// <summary>The person has too little breath for this movement of combat.</summary>
    OutOfBreath,

    /// <summary>People already took all that this ground had.</summary>
    DugOut,

    /// <summary>The city never saw it, or it is out of sight now. See <c>Sim.Sight</c>.</summary>
    NotSeen,

    /// <summary>The city does not know where the other city lives.</summary>
    NotMet,

    /// <summary>The people of the city never build it. See <c>Sim.Civilizations</c>.</summary>
    NotOfThisPeople,

    /// <summary>A canal does not touch the river or another canal.</summary>
    CanalNeedsWater,

    /// <summary>The ground of a canal rises too far above the water that comes to it.</summary>
    WaterCannotClimb,

    /// <summary>A bridge needs water between its two ends.</summary>
    NothingToCross,

    /// <summary>The water is too wide for this kind of bridge.</summary>
    TooWide,

    /// <summary>One bank is much higher than the other one.</summary>
    BanksTooDifferent,

    /// <summary>Without this bridge, people or goods stay on the other bank for ever.</summary>
    OnlyWayOver,

    /// <summary>In winter, the warmth of the person does not last for this walk and the way home.</summary>
    TooCold,

    /// <summary>Nobody builds on a grave.</summary>
    GraveInTheWay,

    /// <summary>A messenger with another deal is not home yet.</summary>
    MessengerOnTheWay,

    /// <summary>The two cities have as many deals as the page can show. See <c>Sim.Deals</c>.</summary>
    EnoughDeals,

    /// <summary>Only a person with empty hands swims. See <c>Sim.Swimming</c>.</summary>
    TooHeavyToSwim,

    /// <summary>A soldier needs a way on foot, or food and home are out of reach.</summary>
    NoWay,

    /// <summary>Nobody can work or rest in deep water.</summary>
    InDeepWater,

    /// <summary>A well finds nothing here. See <c>Sim.Water.GroundWater</c>.</summary>
    NoGroundWater,

    /// <summary>The place has as many lines as its panel can show. See <c>Sim.Asks</c>.</summary>
    ListFull,

    /// <summary>Nobody catches a large animal with empty hands. See <c>Sim.Hunting</c>.</summary>
    NeedsSpear,

    /// <summary>Hunters leave the young and the last pair. See <c>Sim.Hunting</c>.</summary>
    Spared,

    /// <summary>A feast needs an open market.</summary>
    NoOpenMarket,

    /// <summary>The last feast was less than a year ago, or one comes soon.</summary>
    TooSoon,

    /// <summary>The chest must still pay the work after it.</summary>
    NotEnoughCoins,

    /// <summary>The building belongs to a stage that the city did not reach yet. See <c>Sim.Civilizations.StageRules</c>.</summary>
    LaterStage,

    /// <summary>The feast of a new stage is on this ground, or its fire still burns. See <c>Sim.Pastimes.StageFeast</c>.</summary>
    FeastInTheWay,

    /// <summary>A messenger of that city waits here with an offer. The player answers it first.</summary>
    OfferWaits,

    /// <summary>That city said no to exactly this offer a short time ago.</summary>
    AlreadyAnswered,
}

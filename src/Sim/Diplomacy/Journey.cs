using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Diplomacy;

/// <summary>Why a person walks to another city.</summary>
public enum Purpose : byte
{
    // With words. The person waits for an answer.
    Greet,
    Complain,

    ComplainOfTrees,

    /// <summary>The last words before the city closes.</summary>
    Warn,
    WarnOfTrees,
    AskForFood,
    AskForWood,
    OfferPeace,

    // With goods only.

    /// <summary>For a debt: see <see cref="Agreement"/>.</summary>
    Trade,
    BringGift,

    // With words again.

    /// <summary>Nothing is wrong. The messenger tells something and looks around.</summary>
    Visit,

    /// <summary>Somebody of the host struck their people without a war.</summary>
    ComplainOfViolence,

    /// <summary>Their stone ends, and we dig in the next zone or hold it.</summary>
    AskToDig,

    /// <summary>We began to dig where they dig, and not much is left there.</summary>
    AskToShare,

    /// <summary>The host broke a deal.</summary>
    ComplainOfDeal,

    /// <summary>A deal that the subject names.</summary>
    Propose,

    /// <summary>A friend offers a <see cref="SharedView"/>, for some goods.</summary>
    OfferView,

    // With no words, for a promise of a deal.
    Teach,
    Settle,

    // With nothing.

    /// <summary>The person only looks, for the own city. See <see cref="Lookout"/>.</summary>
    Look,

    // The last words before soldiers come. Only a city with closed doors says them.

    /// <summary>About a building.</summary>
    Threaten,

    /// <summary>The same about trees or people.</summary>
    ThreatenForHarm,

    /// <summary>A worker of a square fetches what the other city promised in a deal. The subject is the promise.</summary>
    Fetch,
}

/// <summary>What a visitor talks about, or why somebody offers a deal. Each one is true when the messenger leaves.</summary>
public enum Topic : byte
{
    None,

    /// <summary>The visitor's city had a good harvest.</summary>
    Harvest,

    /// <summary>A child was born there.</summary>
    Newborn,

    /// <summary>More people live there than before.</summary>
    Growth,

    /// <summary>Our wood is not enough for the winter.</summary>
    Winter,

    /// <summary>We build close to their land, and nothing is wrong yet.</summary>
    Border,

    /// <summary>They trust us.</summary>
    Friends,

    /// <summary>They want to know how we live.</summary>
    Daily,

    /// <summary>The walk was long. This and the one before are always true, so nobody must say the same words again.</summary>
    Road,

    // The need behind an offer. See Terra.Sim.Deals.NeedOffers.

    /// <summary>We have too little food, and buy some.</summary>
    Hungry,

    /// <summary>We have too little wood for the winter, and buy some.</summary>
    Cold,

    /// <summary>We have no place to dig this material, and buy some.</summary>
    Material,

    /// <summary>You have too little food, and we sell some.</summary>
    YourHunger,

    /// <summary>They thought that our people are hungry, and see at the door that it is not so.</summary>
    FoodToSpare,
}

/// <summary>Why no carrier goes today. The screen says it beside the debt or the deal.</summary>
public enum Pause : byte
{
    None,
    Winter,

    /// <summary>The carriers' city needs its goods for itself.</summary>
    TheyNeedTheirs,

    /// <summary>The other city needs its goods for itself, or has none.</summary>
    WeNeedOurs,

    /// <summary>No healthy, rested person has time.</summary>
    NobodyCanGo,
}

/// <summary>What the other city can answer. Each purpose allows two or three of them.</summary>
public enum Choice : byte
{
    /// <summary>No answer yet, or none at all.</summary>
    None,
    Welcome,
    GiveGift,
    SendAway,
    Apologize,
    TakeAway,
    Pay,
    Accept,
    Refuse,
}

public enum Stage : byte
{
    /// <summary>Takes the goods at home.</summary>
    Load,
    Go,

    /// <summary>Stands at the store of the other city and waits for the answer.</summary>
    Wait,
    Deliver,
    Collect,
    Return,
}

/// <summary>Units of one good.</summary>
public sealed record Load(Good Good, int Amount)
{
    public static Load None { get; } = new(Good.None, 0);
}

/// <summary>A person on the way for the own city. It is a component of that person, who does nothing else.</summary>
/// <param name="Host">The city that the person visits. It is the own city for a person who only looks.</param>
/// <param name="Purpose">Why.</param>
/// <param name="Subject">The grievance of a complaint or a warning, the agreement of a carrier, the deal or its promise, the zone or the
/// quarry of a question about it, or 0.</param>
/// <param name="Stage">How far the person is.</param>
/// <param name="Since">The tick when the stage began.</param>
/// <param name="Gives">The goods for the other city.</param>
/// <param name="Gets">The goods that the person takes home, if the other city agrees.</param>
/// <param name="Answer">The person knows it. The own city hears it when the person is home.</param>
/// <param name="Loads">The loads of goods in full. The person takes the first one, and carriers come for the others.</param>
/// <param name="Tone">How the person says it. It comes from the character of the city.</param>
/// <param name="Topic">What a visitor talks about, or the need behind a deal.</param>
/// <param name="IsClosed">The doors are closed already, so the messenger cannot threaten with that.</param>
/// <param name="Until">The tick when a guest goes home, also with no answer. It is 0 for somebody who never arrived.</param>
public sealed record Journey(
    int Host, Purpose Purpose, int Subject, Stage Stage, long Since, Load Gives, Load Gets, Choice Answer = Choice.None,
    Trait Tone = Trait.None, int Loads = 1, Topic Topic = Topic.None, bool IsClosed = false, long Until = 0)
{
    /// <summary>The key of the words that the person says, such as <c>message.Complain.Hot</c>.</summary>
    public string Key => $"message.{Purpose}" + (IsClosed ? ".Closed" : Topic != Topic.None ? $".{Topic}" : Tone != Trait.None ? $".{Tone}" : "");

    /// <summary>All the goods that the city asks for. The screen shows these.</summary>
    public Load Price => Gets with { Amount = Gets.Amount * Loads };

    /// <summary>The answers that the player can choose from. The best manners come first.</summary>
    public IReadOnlyList<Choice> Choices => ChoicesOf(Purpose);

    /// <summary>The tones that a purpose can have. The screen has words for each.</summary>
    public static IReadOnlyList<Trait> TonesOf(Purpose purpose) => purpose switch
    {
        Purpose.Greet => [Trait.Open, Trait.Careful],
        Purpose.Complain or Purpose.ComplainOfTrees or Purpose.Warn or Purpose.WarnOfTrees or Purpose.ComplainOfViolence
            or Purpose.Threaten or Purpose.ThreatenForHarm or Purpose.AskToShare or Purpose.ComplainOfDeal => [Trait.Patient, Trait.Hot],
        Purpose.AskToDig => [Trait.Proud, Trait.Greedy],
        _ => [Trait.None],
    };

    public static IReadOnlyList<Choice> ChoicesOf(Purpose purpose) => purpose switch
    {
        Purpose.Greet or Purpose.Visit => [Choice.Welcome, Choice.SendAway],
        Purpose.Complain => [Choice.TakeAway, Choice.Apologize, Choice.Refuse],
        Purpose.Warn or Purpose.Threaten => [Choice.TakeAway, Choice.Pay, Choice.Refuse],
        Purpose.ComplainOfTrees or Purpose.ComplainOfViolence or Purpose.ComplainOfDeal => [Choice.Pay, Choice.Apologize, Choice.Refuse],
        Purpose.WarnOfTrees or Purpose.ThreatenForHarm => [Choice.Pay, Choice.Refuse],
        Purpose.OfferPeace or Purpose.Propose => [Choice.Accept, Choice.Refuse],
        Purpose.AskForFood or Purpose.AskForWood => [Choice.GiveGift, Choice.Refuse],
        Purpose.AskToDig => [Choice.Accept, Choice.GiveGift, Choice.Refuse],
        Purpose.AskToShare => [Choice.GiveGift, Choice.TakeAway, Choice.Refuse],
        Purpose.OfferView => [Choice.Pay, Choice.Refuse],
        _ => [],
    };

    /// <summary>It is about a <see cref="Grievance"/>.</summary>
    internal static bool IsAboutLand(Purpose purpose) =>
        purpose is Purpose.Complain or Purpose.Warn or Purpose.ComplainOfTrees or Purpose.WarnOfTrees or Purpose.ComplainOfViolence
            or Purpose.ComplainOfDeal
            || IsThreat(purpose);

    /// <summary>The last words before the city closes its doors or sends soldiers. Silence is a no there.</summary>
    public static bool IsWarning(Purpose purpose) => purpose is Purpose.Warn or Purpose.WarnOfTrees || IsThreat(purpose);

    /// <summary>After a bad answer, soldiers come.</summary>
    public static bool IsThreat(Purpose purpose) => purpose is Purpose.Threaten or Purpose.ThreatenForHarm;

    /// <summary>With this answer, the person takes the goods home.</summary>
    internal static bool TakesGoods(Choice answer) => answer is Choice.GiveGift or Choice.Pay;
}

/// <summary>
/// Goods that one city still owes the other one, for a payment or for help. Carriers of the first city bring or fetch
/// them until all is there or the last day comes. It is the component of its own entity.
/// </summary>
/// <param name="Carrier">The city that sends the carriers.</param>
/// <param name="Partner">The other city.</param>
/// <param name="Brings">What one carrier brings, or nothing.</param>
/// <param name="Takes">What one carrier takes home, or nothing.</param>
/// <param name="Owed">The loads that are still missing.</param>
/// <param name="Next">No trip starts before this tick.</param>
/// <param name="Until">After this tick, nobody comes any more.</param>
/// <param name="Reason">The grievance that the payment settles, or 0.</param>
/// <param name="Carriers">The people of the last trip. A larger city sends more, and nobody comes for goods that are not there.</param>
/// <param name="Missed">The visits in a row for which the partner had no goods or no room.</param>
/// <param name="Pause">Why nobody goes today.</param>
public sealed record Agreement(
    int Carrier, int Partner, Load Brings, Load Takes, int Owed, long Next, long Until, int Reason = 0, int Carriers = 1, int Missed = 0, Pause Pause = Pause.None)
{
    /// <summary>It joins these two cities, and either of them sends the carriers.</summary>
    public bool IsBetween(int city, int other) => (Carrier == city && Partner == other) || (Carrier == other && Partner == city);

    /// <summary>The key of the reason, such as <c>trade.Winter</c>.</summary>
    public string PauseKey => $"trade.{Pause}";
}

using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Knowledge;

namespace Terra.Play.Diplomacy;

/// <summary>How far one thing of an agreed deal is.</summary>
/// <param name="Card">The thing.</param>
/// <param name="State">What happens with it now, in some words: "They come for it".</param>
/// <param name="Count">How much of it is there, such as "2 of 6". Only goods have it.</param>
/// <param name="Level">Good is done, bad never came, and low is still to do.</param>
/// <param name="More">The last day and the reason of a pause, for the tip.</param>
public sealed record DealProgress(DealCard Card, string State, string Count, Level Level, string More);

/// <summary>A deal that both cities agreed on, with both sides until all is done.</summary>
/// <param name="Id">The number of the deal.</param>
/// <param name="Title">An agreed deal or a present.</param>
/// <param name="Gives">What we give.</param>
/// <param name="Gets">What they give.</param>
/// <param name="IsBreach">To end it now is to break our word.</param>
/// <param name="Cost">What it costs to end it now.</param>
public sealed record AgreedDeal(int Id, string Title, IReadOnlyList<DealProgress> Gives, IReadOnlyList<DealProgress> Gets, bool IsBreach, string Cost);

/// <summary>Our last offer: on the way, or with their no.</summary>
/// <param name="Text">What it was about: "4 logs for 2 stones".</param>
/// <param name="State">Where the messenger is, or their answer with its reason.</param>
/// <param name="IsRefused">They said no.</param>
/// <param name="At">When we heard it.</param>
public sealed record OfferLine(string Text, string State, bool IsRefused, long At);

/// <summary>One line below their offer, such as what we have of it.</summary>
/// <param name="Part">Its picture, or null for words that are a warning.</param>
/// <param name="Text">The words.</param>
/// <param name="IsShort">We have not enough.</param>
public sealed record HaveLine(DealPart? Part, string Text, bool IsShort);

/// <summary>An offer of a neighbor whose messenger waits here.</summary>
/// <param name="Person">The messenger.</param>
/// <param name="Words">Why they ask, for a need. Else it is empty, because the two sides say it all.</param>
/// <param name="Gives">What they offer.</param>
/// <param name="Gets">What they ask for.</param>
/// <param name="Have">What the player should know before the answer.</param>
/// <param name="Obstacle">Why we cannot say yes, or null.</param>
/// <param name="Yes">What comes of a yes.</param>
/// <param name="No">What comes of a no.</param>
public sealed record TheirOffer(int Person, string Words, IReadOnlyList<DealCard> Gives, IReadOnlyList<DealCard> Gets, IReadOnlyList<HaveLine> Have, string? Obstacle, AnswerCard Yes, AnswerCard No);

/// <summary>What goes on between us and one neighbor: our messenger, their answer, their offer and the agreed deals.</summary>
public static class DealRows
{
    private const int Us = Ownership.FirstCity;

    /// <summary>The deals that both cities agreed on.</summary>
    public static IReadOnlyList<AgreedDeal> Agreed(World world, Texts texts, int city) =>
    [
        .. DealRules.Between(world, city, Us).Where(item => item.Deal.State == DealState.Agreed).Select(item =>
        {
            var promises = DealRules.PromisesOf(world, item.Entity);
            IReadOnlyList<DealProgress> Of(int giver) => [.. item.Deal.GivenBy(giver).Items.Select(part => Line(world, texts, item.Deal, giver, part, promises.FirstOrDefault(known => known.Promise.Giver == giver && known.Promise.Part == part)))];
            var isBreach = DealRules.IsBreach(world, item.Entity, Us);
            var isPresent = item.Deal.IsPresentOf(Us) || item.Deal.IsPresentOf(city);
            return new AgreedDeal(
                item.Entity.Id, texts[isPresent ? "deal.agreed.present" : "deal.agreed"], Of(Us), Of(city), isBreach,
                isBreach ? DealWords.Cost(world, texts, item.Deal.Has(DealKind.Peace)) : texts["deal.let-go.help"]);
        }),
    ];

    /// <summary>Our messenger with the last offer, or their no. After a season, nobody speaks about it any more.</summary>
    public static OfferLine? Ours(World world, Texts texts, int city)
    {
        if (DealTalks.Offered(world, Us, city) is { } deal)
        {
            var isBack = world.All<Journey>().Any(item => item.Component.Stage == Stage.Return && item.Component.Purpose == Purpose.Propose && Ownership.Of(world, item.Entity) == Us && item.Component.Host == city);
            return new(DealWords.Both(world, texts, deal.Gives, deal.Gets, city), texts[isBack ? "deal.row.back" : "deal.row.going"], false, deal.Since);
        }
        return DealTalks.LastReply(world, city, Us) is { Why: not Objection.None } reply && world.Now - reply.At < DealTalks.Season
            ? new(DealWords.Both(world, texts, reply.Gives, reply.Gets, city), texts["deal.row.no", DealWords.Why(texts, reply.Why, reply.Gets, reply.About.Items is [var part, ..] ? part : null)], true, reply.At)
            : null;
    }

    /// <summary>The messenger of this neighbor who waits here with an offer, or null.</summary>
    public static int? Waiting(World world, int city) =>
        MessengerWords.Waiting(world, city) is { } person && world.Get<Journey>(new(person)) is { Purpose: Purpose.Propose } journey && world.Has<Deal>(new(journey.Subject)) ? person : null;

    /// <summary>The offer of a messenger who waits here, or null. It copies the world, so do not ask in each picture.</summary>
    public static TheirOffer? Theirs(World world, Texts texts, int city)
    {
        if (Waiting(world, city) is not { } person)
        {
            return null;
        }
        var journey = world.Get<Journey>(new(person));
        var deal = world.Get<Deal>(new(journey.Subject));
        var answers = MessengerWords.Answers(world, texts, person);
        var (yes, no) = (answers.First(answer => answer.Choice == Choice.Accept), answers.First(answer => answer.Choice == Choice.Refuse));
        var stored = CityGoods.Count(world);
        IReadOnlyList<HaveLine> have =
        [
            .. deal.Gets.Items.Where(part => part.Kind == DealKind.Goods).Select(part => (Part: part, Has: stored[(int)part.Load.Good].Stored))
                .Select(item => new HaveLine(item.Part, texts[item.Has == 0 ? "deal.have.none" : "deal.have", item.Has == 0 ? texts[$"good.{item.Part.Load.Good}"] : MessengerWords.Units(texts, new(item.Part.Load.Good, item.Has))], item.Has < item.Part.Whole.Amount)),
            .. MessengerWords.Sleeping(world, texts, deal).Select(text => new HaveLine(null, text, true)),
        ];
        return new(person, journey.Topic != Topic.None ? MessengerWords.Quote(MessengerWords.Says(world, texts, person)) : "",
            DealWords.Cards(world, texts, deal.Gives, city), DealWords.Cards(world, texts, deal.Gets, Us), have, yes.Obstacle, yes, no);
    }

    private static DealProgress Line(World world, Texts texts, Deal deal, int giver, DealPart part, (Entity Entity, Promise Promise) known)
    {
        var card = DealWords.Card(world, texts, part, giver);
        var isOurs = giver == Us;
        if (known.Promise is not { } promise)
        {
            var lost = deal.LostBy(giver).Items.FirstOrDefault(item => item with { Loads = part.Loads } == part);
            return lost is null ? new(card, Done(texts, part, isOurs), Count(texts, part, 0), Level.Good, "")
                : new(card, texts["deal.state.lost"], Count(texts, part, lost.Loads), Level.Bad, texts["deal.state.lost.help"]);
        }
        var until = CityWords.Date(texts, promise.Due);
        var debt = world.All<Agreement>().Select(item => item.Component).FirstOrDefault(item => item.Reason == known.Entity.Id);
        var pause = debt is not null && debt.Pause != Pause.None ? $"{texts[debt.PauseKey]}. " : "";

        // The giver keeps its word for a year, but the place is for ever.
        var state = promise.Land != 0 ? texts["deal.state.ever"]
            : promise.IsLasting ? texts["deal.state.until", until]
            : part.Kind == DealKind.Goods && deal.IsPresentOf(giver) && isOurs ? texts["deal.state.carry"]
            : texts[$"deal.state.{part.Kind}.{(isOurs ? "ours" : "theirs")}"];
        return new(card, state, Count(texts, part, promise.Left), Level.Low, promise.IsLasting ? "" : $"{pause}{texts["deal.state.before", until]}");
    }

    private static string Done(Texts texts, DealPart part, bool isOurs) => part.Kind switch
    {
        DealKind.Goods => texts[isOurs ? "deal.done.Goods.ours" : "deal.done.Goods.theirs"],
        _ => texts[$"deal.done.{part.Kind}"],
    };

    private static string Count(Texts texts, DealPart part, int left) => part.Kind == DealKind.Goods ? texts["goods.of", part.Load.Amount * (part.Loads - left), part.Whole.Amount] : "";
}

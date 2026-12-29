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
/// <param name="More">The last day, for the tip.</param>
public sealed record DealProgress(DealCard Card, string State, string Count, Level Level, string More);

/// <summary>A deal that both cities agreed on, with both sides until all is done.</summary>
/// <param name="Id">The number of the deal.</param>
/// <param name="Title">An agreed deal or a present.</param>
/// <param name="IsPresent">It has only one side.</param>
/// <param name="Gives">What we give.</param>
/// <param name="Gets">What they give.</param>
/// <param name="IsBreach">To end it now is to break our word.</param>
/// <param name="Cost">What it costs to end it now.</param>
public sealed record AgreedDeal(int Id, string Title, bool IsPresent, IReadOnlyList<DealProgress> Gives, IReadOnlyList<DealProgress> Gets, bool IsBreach, string Cost);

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
/// <param name="Risk">What it costs to break our word later, or nothing when we promise nothing.</param>
/// <param name="Obstacle">Why we cannot say yes, or null.</param>
/// <param name="Yes">What comes of a yes.</param>
/// <param name="No">What comes of a no.</param>
public sealed record TheirOffer(int Person, string Words, IReadOnlyList<DealCard> Gives, IReadOnlyList<DealCard> Gets, IReadOnlyList<HaveLine> Have, string Risk, string? Obstacle, AnswerCard Yes, AnswerCard No);

/// <summary>What goes on between us and one neighbor: our messenger, their answer, their offer and the agreed deals.</summary>
public static class DealRows
{
    /// <summary>The deals that both cities agreed on.</summary>
    public static IReadOnlyList<AgreedDeal> Agreed(World world, Texts texts, int city, int us = Ownership.FirstCity) =>
    [
        .. DealRules.Between(world, city, us).Where(item => item.Deal.State == DealState.Agreed).Select(item =>
        {
            var promises = DealRules.PromisesOf(world, item.Entity);
            IReadOnlyList<DealProgress> Of(int giver) => [.. item.Deal.GivenBy(giver).Items.Select(part => Line(world, texts, item.Deal, giver == us, giver, part, promises.FirstOrDefault(known => known.Promise.Giver == giver && known.Promise.Part == part)))];
            var isBreach = DealRules.IsBreach(world, item.Entity, us);
            var isPresent = item.Deal.IsPresentOf(us) || item.Deal.IsPresentOf(city);
            return new AgreedDeal(
                item.Entity.Id, texts[isPresent ? "deal.agreed.present" : "deal.agreed"], isPresent, Of(us), Of(city), isBreach,
                isBreach ? DealWords.Cost(world, texts, DealRules.HasPeace(world, item.Entity)) : texts["deal.let-go.help"]);
        }),
    ];

    /// <summary>Our messenger with the last offer, or their no. After a season or a yes, nobody speaks about it any more.</summary>
    public static OfferLine? Ours(World world, Texts texts, int city, int us = Ownership.FirstCity)
    {
        if (DealTalks.Offered(world, us, city) is { } deal)
        {
            var isBack = world.All<Journey>().Any(item => item.Component.Stage == Stage.Return && item.Component.Purpose == Purpose.Propose && Ownership.Of(world, item.Entity) == us && item.Component.Host == city);
            return new(DealWords.Both(world, texts, deal.Gives, deal.Gets, city, us), texts[isBack ? "deal.row.back" : "deal.row.going"], false, deal.Since);
        }
        // After a yes to another offer, nobody thinks of the old no.
        return DealTalks.LastReply(world, city, us) is { Why: not Objection.None } reply && world.Now - reply.At < DealTalks.Season
            && !DealRules.Between(world, us, city).Any(item => item.Deal.State == DealState.Agreed && item.Deal.Since > reply.At && !item.Deal.IsPresentOf(us))
            ? new(DealWords.Both(world, texts, reply.Gives, reply.Gets, city, us), texts["deal.row.no", DealWords.Why(texts, reply.Why, reply.Gets, reply.About.Items is [var part, ..] ? part : null)], true, reply.At)
            : null;
    }

    /// <summary>The messenger of this neighbor who waits here with an offer, or null.</summary>
    public static int? Waiting(World world, int city, int us = Ownership.FirstCity) =>
        DealTalks.WhoWaits(world, city, us) is { } person && world.Has<Deal>(new(world.Get<Journey>(person).Subject)) ? person.Id : null;

    /// <summary>The offer of a messenger who waits here, or null. It copies the world, so do not ask in each picture.</summary>
    public static TheirOffer? Theirs(World world, Texts texts, int city, int us = Ownership.FirstCity)
    {
        if (Waiting(world, city, us) is not { } person)
        {
            return null;
        }
        var journey = world.Get<Journey>(new(person));
        var deal = world.Get<Deal>(new(journey.Subject));
        var answers = MessengerWords.Answers(world, texts, person);
        var (yes, no) = (answers.First(answer => answer.Choice == Choice.Accept), answers.First(answer => answer.Choice == Choice.Refuse));
        IReadOnlyList<HaveLine> have =
        [
            .. deal.Gets.Items.Where(part => part.Kind == DealKind.Goods).Select(part => Have(world, texts, part, us)),
            .. MessengerWords.Sleeping(world, texts, deal).Select(text => new HaveLine(null, text, true)),
        ];
        return new(person, journey.Topic != Topic.None ? MessengerWords.Quote(MessengerWords.Says(world, texts, person)) : "",
            DealWords.Cards(world, texts, deal.Gives, city), DealWords.Cards(world, texts, deal.Gets, us), have, MessengerWords.Risk(world, texts, journey).Trim(), yes.Obstacle, yes, no);
    }

    // What we promised to others is not for this offer, although it still lies in the stores.
    private static HaveLine Have(World world, Texts texts, DealPart part, int us)
    {
        var (stored, promised) = DealRules.Stock(world, us, part.Load.Good);
        string Units(int amount) => MessengerWords.Units(texts, new(part.Load.Good, amount));
        return new(part, stored == 0 ? texts["deal.have.none", texts[$"good.{part.Load.Good}"]] : texts["deal.have", Units(stored)] + (promised == 0 ? "" : $" {texts["deal.guess.promised", Units(promised)]}"),
            stored - promised < part.Whole.Amount);
    }

    private static DealProgress Line(World world, Texts texts, Deal deal, bool isOurs, int giver, DealPart part, (Entity Entity, Promise Promise) known)
    {
        var card = DealWords.Card(world, texts, part, giver);
        if (known.Promise is not { } promise)
        {
            var lost = deal.LostBy(giver).Items.FirstOrDefault(item => item with { Loads = part.Loads } == part);
            return lost is null ? new(card, Done(texts, part, isOurs), Count(texts, part, 0), Level.Good, "")
                : new(card, texts["deal.state.lost"], Count(texts, part, lost.Whole.Amount), Level.Bad, texts["deal.state.lost.help"]);
        }
        var until = CityWords.Date(texts, promise.Due);
        var debts = world.All<Agreement>().Where(item => item.Component.Reason == known.Entity.Id).ToArray();

        // The giver keeps its word for a year, but the place is for ever.
        var state = promise.Land != 0 ? texts["deal.state.ever"]
            : promise.IsLasting ? texts["deal.state.until", until]
            : part.Kind == DealKind.Goods && deal.IsPresentOf(giver) && isOurs ? Walk(world, texts, known.Entity, promise, true, "deal.state.carry")
            : part.Kind == DealKind.Goods ? Carry(world, texts, debts.Length > 0 ? debts[0] : null, isOurs)
            : part.Kind == DealKind.Knowledge || (part.Kind == DealKind.People && Later(world) is not null) ? Walk(world, texts, known.Entity, promise, isOurs, $"deal.state.{part.Kind}.{(isOurs ? "ours" : "theirs")}")
            : texts[$"deal.state.{part.Kind}.{(isOurs ? "ours" : "theirs")}"];
        return new(card, state, Count(texts, part, promise.Missing), Level.Low, promise.IsLasting ? "" : texts["deal.state.before", until]);
    }

    /// <summary>When our people can leave with a present: "Leaves in the morning". It is null when they can go now.</summary>
    public static string? Leaves(World world, Texts texts) => Later(world) is { } later ? texts[$"deal.state.carry.{later}"] : null;

    private static string? Later(World world) => DealRules.IsTimeToGo(world) ? null : Clock.IsWinter(world.Now) ? "spring" : "morning";

    // Whoever walks for the promise is on the way, or somebody says why not. In the evening and in winter nobody leaves.
    private static string Walk(World world, Texts texts, Entity promise, Promise known, bool isOurs, string going)
    {
        if (world.All<Journey>().Any(item => item.Component.Stage != Stage.Return && item.Component.Subject == promise.Id))
        {
            return texts[going];
        }
        return Later(world) is { } later ? texts[$"deal.state.{(isOurs ? "carry" : "come")}.{later}"]
            : known.Part.Kind == DealKind.Goods && DealRules.Stock(world, known.Giver, known.Part.Load.Good).Stored < known.Part.Load.Amount ? texts["deal.state.wait.goods"]
            : texts[isOurs ? "deal.state.wait.ours" : "deal.state.wait.theirs"];
    }

    // The carriers of the neighbor go for both sides. After one trip, they come again on the next morning.
    private static string Carry(World world, Texts texts, (Entity Entity, Agreement Component)? debt, bool isOurs)
    {
        var coming = texts[isOurs ? "deal.state.Goods.ours" : "deal.state.Goods.theirs"];
        if (debt is not var (entity, owed))
        {
            return Later(world) is { } later ? texts[$"deal.state.come.{later}"] : coming;
        }
        Journey[] walks = [.. world.All<Journey>().Select(item => item.Component).Where(item => item.Purpose == Purpose.Trade && item.Subject == entity.Id)];

        // The goods left our store, although they are not there yet.
        return isOurs && walks.Any(walk => walk is { Stage: Stage.Return, Answer: Choice.Accept }) ? texts["deal.state.Goods.taken"]
            : walks.Any(walk => walk.Stage != Stage.Return) ? coming
            : owed.Pause != Pause.None ? texts[owed.PauseKey]
            : Later(world) is { } next ? texts[$"deal.state.come.{next}"]
            : owed.Next > world.Now ? texts["deal.state.come.morning"]
            : coming;
    }

    private static string Done(Texts texts, DealPart part, bool isOurs) => part.Kind switch
    {
        DealKind.Goods => texts[isOurs ? "deal.done.Goods.ours" : "deal.done.Goods.theirs"],
        _ => texts[$"deal.done.{part.Kind}"],
    };

    private static string Count(Texts texts, DealPart part, int missing) => part.Kind == DealKind.Goods ? texts["goods.of", part.Whole.Amount - missing, part.Whole.Amount] : "";
}

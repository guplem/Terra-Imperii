using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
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
public sealed record TheirOffer(int Person, string Words, IReadOnlyList<DealCard> Gives, IReadOnlyList<DealCard> Gets, IReadOnlyList<HaveLine> Have, string Risk, string? Obstacle, AnswerCard Yes, AnswerCard No)
{
    /// <summary>Our people must walk for it, and the city has no square and builds none. The player can begin one from here.</summary>
    public bool NeedsSquare { get; init; }

    /// <summary>That we still know what we teach, or nothing.</summary>
    public string Keeps { get; init; } = "";
}

/// <summary>What goes on between us and one neighbor: their offer and the agreed deals. <see cref="SquareRows"/> has our orders.</summary>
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

    /// <summary>Where the messenger with this order is: on the way there, or on the way home with the answer.</summary>
    internal static string Walks(World world, Texts texts, Entity deal) =>
        texts[world.All<Journey>().Any(item => item.Component is { Stage: Stage.Return, Purpose: Purpose.Propose } && item.Component.Subject == deal.Id) ? "deal.row.back" : "deal.row.going"];

    /// <summary>Why there is no deal. Only what the other city said is its "no".</summary>
    internal static string No(Texts texts, Deal deal) =>
        texts[deal.Why is Objection.Hungry or Objection.YouCannot or Objection.NoWay ? "deal.row.ended" : "deal.row.no", DealWords.Why(texts, deal.Why, deal.Gets)];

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
            DealWords.Cards(world, texts, deal.Gives, city), DealWords.Cards(world, texts, deal.Gets, us), have, MessengerWords.Risk(world, texts, journey).Trim(), yes.Obstacle, yes, no)
        {
            NeedsSquare = Squares.IsMissing(world, us, deal) && SquareRows.CanBuild(world),
            Keeps = DealWords.Keeps(texts, deal.Gets),
        };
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
        var until = CityWords.Day(texts, promise.Due);
        // The giver keeps its word for a year, but the place is for ever.
        var state = promise.Land != 0 ? texts["deal.state.ever"]
            : promise.IsLasting ? texts["deal.state.until", until]
            : part.Kind == DealKind.Goods ? Carry(world, texts, known.Entity, promise, isOurs, deal.IsPresentOf(giver))
            : part.Kind == DealKind.Knowledge || (part.Kind == DealKind.People && Later(world, promise) is not null) ? Walk(world, texts, known.Entity, promise, isOurs, $"deal.state.{part.Kind}.{(isOurs ? "ours" : "theirs")}")
            : texts[$"deal.state.{part.Kind}.{(isOurs ? "ours" : "theirs")}"];
        return new(card, state, Count(texts, part, promise.Missing), Level.Low, promise.IsLasting ? "" : texts["deal.state.before", until]);
    }

    /// <summary>When our messenger or a present can leave: "Leaves early tomorrow". It is null when somebody can go now.</summary>
    public static string? Leaves(World world, Texts texts, int city, bool isPresent) =>
        Later(world, Ownership.FirstCity, city, isPresent ? Purpose.BringGift : Purpose.Propose) is { } later ? texts[$"deal.state.carry.{later}"] : null;

    private static string? Later(World world, int from, int to, Purpose purpose) =>
        DealRules.Leaves(world, from, to, purpose) is not Departure.Now and var later ? $"{later}".ToLowerInvariant() : null;

    // Who gets the goods fetches them, except of a present. All others walk to the one who gets something.
    private static string? Later(World world, Promise promise) => promise.Part.Kind switch
    {
        DealKind.Knowledge => Later(world, promise.Giver, promise.Taker, Purpose.Teach),
        DealKind.People => Later(world, promise.Giver, promise.Taker, Purpose.Settle),
        _ when Promises.IsBrought(world, promise) => Later(world, promise.Giver, promise.Taker, Purpose.BringGift),
        _ => Later(world, promise.Taker, promise.Giver, Purpose.Fetch),
    };

    // Whoever walks for the promise is on the way, or somebody says why not. In the evening and in winter nobody leaves.
    private static string Walk(World world, Texts texts, Entity entity, Promise promise, bool isOurs, string going) =>
        world.All<Journey>().Any(item => item.Component.Stage != Stage.Return && item.Component.Subject == entity.Id) ? texts[going]
            : Later(world, promise) is { } later ? texts[$"deal.state.{(isOurs ? "carry" : "come")}.{later}"]
            : texts[isOurs ? "deal.state.wait.ours" : "deal.state.wait.theirs"];

    // Who gives a present brings it. In each other deal, who gets the goods fetches them.
    private static string Carry(World world, Texts texts, Entity entity, Promise promise, bool isOurs, bool isPresent)
    {
        var good = promise.Part.Load.Good;
        var walks = world.All<Journey>().Where(item => item.Component.Subject == entity.Id).ToArray();
        var isLoaded = walks.Any(item => world.Get<Hands>(item.Entity).Holds(good) > 0);
        var isWalking = walks.Any(item => item.Component.Stage != Stage.Return);
        var weWalk = isOurs == isPresent;
        if (isLoaded || isWalking)
        {
            return texts[isLoaded ? (isOurs ? weWalk ? "deal.state.carry" : "deal.state.Goods.taken" : "deal.state.Goods.brought")
                : isOurs ? weWalk ? "deal.state.carry" : "deal.state.Goods.ours" : weWalk ? "deal.state.Goods.theirs" : "deal.state.Goods.brought"];
        }
        if (isOurs && DealRules.Stock(world, promise.Giver, good).Stored < Math.Min(promise.Missing, promise.Part.Load.Amount))
        {
            return texts["deal.state.wait.goods"];
        }
        // A promise of the neighbor without our square goes on again with a new one.
        return weWalk && !Squares.Has(world, isOurs ? promise.Giver : promise.Taker) ? SquareRows.NoSquare(world, texts, isOurs ? promise.Giver : promise.Taker)
            : Later(world, promise) is { } later ? texts[$"deal.state.{(weWalk ? isOurs ? "carry" : "fetch" : "come")}.{later}"]
            : weWalk ? texts["deal.state.wait.ours"]
            : texts[isOurs ? "deal.state.Goods.ours" : "deal.state.Goods.brought"];
    }

    private static string Done(Texts texts, DealPart part, bool isOurs) => part.Kind switch
    {
        DealKind.Goods => texts[isOurs ? "deal.done.Goods.ours" : "deal.done.Goods.theirs"],
        _ => texts[$"deal.done.{part.Kind}"],
    };

    private static string Count(Texts texts, DealPart part, int missing) => part.Kind == DealKind.Goods ? texts["goods.of", part.Whole.Amount - missing, part.Whole.Amount] : "";
}

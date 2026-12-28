using Terra.Play.Cities;
using Terra.Play.Knowledge;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Sight;

namespace Terra.Play.Diplomacy;

/// <summary>A deal that goes on, as one row of the page.</summary>
/// <param name="Id">The number of the deal.</param>
/// <param name="Gives">What we give, one line for each part, with what is left of it and its own last day.</param>
/// <param name="Gets">What we get.</param>
/// <param name="IsBreach">To end it now is to break our word.</param>
/// <param name="Cost">What it costs to end it now.</param>
public sealed record DealLine(int Id, IReadOnlyList<string> Gives, IReadOnlyList<string> Gets, bool IsBreach, string Cost)
{
    /// <summary>The same parts, only with their names. The rest is for a tip.</summary>
    public (IReadOnlyList<string> Gives, IReadOnlyList<string> Gets) Names { get; init; } = ([], []);
}

/// <summary>One thing that the player can put into a deal.</summary>
/// <param name="Part">The part. A good has one load.</param>
/// <param name="Name">What the button says.</param>
/// <param name="Text">What the part means, for the tip.</param>
/// <param name="Id">The name of the button for the robot.</param>
/// <param name="Trade">The exchange of each day, or null.</param>
public sealed record DealOption(DealPart Part, string Name, string Text, string Id, Agreement? Trade = null)
{
    public bool IsGoods => Part.Kind == DealKind.Goods;
}

/// <summary>The deals in words: what we give, what we get, and until when.</summary>
public static class DealWords
{
    private const int MostLessons = 3;
    private const int MostPlaces = 2;

    /// <summary>The deals that both cities agreed on.</summary>
    public static IReadOnlyList<DealLine> Rows(World world, Texts texts, int city) =>
    [
        .. DealRules.Between(world, city, Ownership.FirstCity).Where(item => item.Deal.State == DealState.Agreed).Select(item =>
        {
            var promises = DealRules.PromisesOf(world, item.Entity).Select(promise => promise.Promise).ToArray();
            IReadOnlyList<string> Of(int giver) => [.. promises.Where(promise => promise.Giver == giver).Select(promise => Left(world, texts, promise))];
            IReadOnlyList<string> NamesOf(int giver) => [.. promises.Where(promise => promise.Giver == giver).Select(promise => TopCase(Name(world, texts, promise.Part, giver)))];
            var isBreach = DealRules.IsBreach(world, item.Entity, Ownership.FirstCity);
            return new DealLine(
                item.Entity.Id, Of(Ownership.FirstCity), Of(city), isBreach,
                isBreach ? Cost(world, texts, item.Deal.Has(DealKind.Peace)) : texts["deal.let-go.help"])
            {
                Names = (NamesOf(Ownership.FirstCity), NamesOf(city)),
            };
        }),
    ];

    /// <summary>What happens to a city that breaks its word.</summary>
    public static string Cost(World world, Texts texts, bool hasPeace) => string.Join(' ', ((string[])
    [
        "deal.cost",
        .. hasPeace ? ["deal.cost.peace"] : Array.Empty<string>(),
        .. world.All<City>().Count(item => item.Entity.Id != Ownership.FirstCity) > 1 ? ["deal.cost.others"] : Array.Empty<string>(),
    ]).Select(key => texts[key]));

    /// <summary>All parts of one side in one sentence, such as "6 logs and peace".</summary>
    public static string List(World world, Texts texts, DealParts parts, int giver) => parts.Items.Count == 0 ? texts["deal.part.nothing"]
        : parts.Items.Select(part => Name(world, texts, part, giver)).ToArray() is var all && all.Length == 1 ? all[0]
        : $"{string.Join(", ", all[..^1])}{texts["and"]}{all[^1]}";

    /// <summary>What the player can put on one side now.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="city">The neighbor.</param>
    /// <param name="isGift">We give it.</param>
    /// <param name="draft">The deal so far. What is in it stays in the list, so the player can always take it out.</param>
    public static IReadOnlyList<DealOption> Options(World world, Texts texts, int city, bool isGift, DealDraft? draft = null)
    {
        var (giver, taker) = isGift ? (Ownership.FirstCity, city) : (city, Ownership.FirstCity);
        List<DealOption> all =
        [
            // What lies in their stores is a secret, unless we see all.
            .. GoodKinds.Traded.Select(good => DealPart.Goods(good, 1)).Where(part => (!isGift && IsSecret(world)) || DealRules.CanGive(world, giver, taker, part))
                .Select(part => Option(part, $"{part.Load.Good}")),
        ];
        if (!DealRules.HavePeace(world, city, Ownership.FirstCity))
        {
            all.Add(Option(DealPart.Peace, "Peace"));
        }
        if (!isGift && DealRules.FairTrade(world, city, Ownership.FirstCity) is { } trade)
        {
            all.Add(Option(DealPart.Trade(trade.Brings), "Trade") with { Name = texts["deal.option.Trade", Units(texts, trade.Brings), Units(texts, trade.Takes)], Trade = trade });
        }

        // First our own houses on their land, because they are the reason of most quarrels.
        var guests = DealRules.Guests(world, Ownership.FirstCity, city).Concat(DealRules.Guests(world, city, Ownership.FirstCity).Where(house => Sights.Of(world, Ownership.FirstCity, house) != Sim.Sight.View.Unknown)).Take(MostPlaces);
        all.AddRange(guests.Select((guest, i) => Option(DealPart.Land(guest.Id), $"Land{i}")));
        all.AddRange(DealRules.Lessons(world, giver, taker).OrderBy(piece => Sleepers.IsHidden(world, taker, piece)).ThenBy(piece => Books.Opens(Culture.Of(world, taker), PieceKinds.Of(piece)).Count == 0).ThenBy(piece => piece).Take(MostLessons).Select(piece => Option(DealPart.Teach(piece), $"Teach{piece}")));
        all.AddRange(((DealPart[])[DealPart.Family, DealPart.View]).Where(part => DealRules.CanGive(world, giver, taker, part)).Select(part => Option(part, $"{part.Kind}")));
        var others = draft?.Side(isGift).Items.Where(part => part.Kind != DealKind.Trade && !all.Any(option => draft.Chosen(isGift, option.Part) == part)) ?? [];
        all.AddRange(others.Select((part, i) => Option(part.Kind == DealKind.Tribute ? DealPart.Goods(part.Load.Good, 1) : part, $"Other{i}")));
        return all;

        DealOption Option(DealPart part, string id) =>
            new(part, TopCase(Name(world, texts, part, giver)), Help(world, texts, part, giver), (isGift ? "Give" : "Get") + id);
    }

    /// <summary>What the neighbor said to our last deal, or null.</summary>
    public static string? Reply(World world, Texts texts, int city) => DealTalks.LastReply(world, city, Ownership.FirstCity) is not { Why: not Objection.None } reply ? null
        : reply.IsCounter ? texts[reply.Gets.Items.Count == 0 ? "deal.reply.price.nothing" : "deal.reply.price", RelationWords.Name(world, city), List(world, texts, reply.Gives, Ownership.FirstCity), List(world, texts, reply.Gets, city)]
        : texts[$"deal.reply.{reply.Why}", RelationWords.Name(world, city), List(world, texts, reply.About, GiverOf(reply.Why, city))];

    /// <summary>What they will probably say.</summary>
    public static string Hint(World world, Texts texts, DealDraft draft)
    {
        if (draft.Limit is { } limit)
        {
            return limit == "parts" ? texts["deal.limit.parts", DealParts.Most]
                : draft.IsEachSeason ? texts["deal.limit.season", DealPart.MostEachSeason]
                : texts["deal.limit.loads", DealPart.MostLoads];
        }
        if (draft.IsEmpty || IsSecret(world))
        {
            return texts[draft.IsEmpty ? "deal.hint.empty" : "deal.hint.unknown"];
        }
        var verdict = draft.Opinion(world);
        return texts[$"deal.hint.{verdict.Why}", verdict.About is { } part ? Name(world, texts, part, GiverOf(verdict.Why, draft.City)) : ""];
    }

    /// <summary>The line below the title: why no messenger can go, or what they will probably say.</summary>
    public static PageNow Now(World world, Texts texts, DealDraft draft)
    {
        var (hint, obstacle) = (Hint(world, texts, draft), ObstacleKey(world, draft));
        var isKnown = !draft.IsEmpty && !IsSecret(world);
        var name = draft.Limit is not null ? "limit" : obstacle ?? (draft.IsEmpty ? "empty" : isKnown ? $"{draft.Opinion(world).Why}" : "unknown");
        var isGood = draft.Limit is null && (obstacle is null || draft.IsEmpty) && (!isKnown || draft.Opinion(world).Why == Objection.None);
        return new(texts[$"brief.deal.{name}"], isGood ? Level.Good : Level.Low, draft.Limit is null ? Obstacle(world, texts, draft) ?? hint : hint);
    }

    /// <summary>They will probably say yes, or null when nobody can know it.</summary>
    public static bool? IsLikely(World world, DealDraft draft) => IsSecret(world) ? null : draft.Opinion(world).Why == Objection.None;

    /// <summary>Why no messenger can go with the deal now, or null.</summary>
    public static string? Obstacle(World world, Texts texts, DealDraft draft) => ObstacleKey(world, draft) switch
    {
        null => null,
        "empty" => texts["deal.hint.empty"],
        "lacks" => texts["choice.not-enough"],
        "nobody" => texts["page.gifts.nobody"],
        var refusal => texts[$"refusal.{refusal}"],
    };

    private static string? ObstacleKey(World world, DealDraft draft) =>
        !Sights.Knows(world, Ownership.FirstCity, draft.City) ? "NotMet"
            : DealTalks.Open(world, Ownership.FirstCity, draft.City) != null ? "MessengerOnTheWay"
            : DealRules.Between(world, draft.City, Ownership.FirstCity).Count(item => item.Deal.State == DealState.Agreed) >= DealRules.Most ? "EnoughDeals"
            : draft.IsEmpty ? "empty"
            : DealTalks.Check(world, Ownership.FirstCity, draft.City, draft.Gives) != Refusal.None ? "lacks"
            : Envoys.CanGo(world, Ownership.FirstCity) ? null : "nobody";

    /// <summary>What it would cost to break the new deal, or null when we promise nothing in it. A trade can end at any time.</summary>
    public static string? Cost(World world, Texts texts, DealDraft draft) =>
        draft.Has(DealKind.Peace) || draft.Gives.Items.Any(part => part.Kind != DealKind.Trade) ? Cost(world, texts, draft.Has(DealKind.Peace)) : null;

    // The neighbor speaks of its own part, or of ours.
    private static int GiverOf(Objection why, int city) => why is Objection.WeCannot or Objection.Distrust ? city : Ownership.FirstCity;

    // In the fog, only a messenger brings home what they think and what they have.
    private static bool IsSecret(World world) => !Vision.Of(world).IsAbsolute;

    private static string Units(Texts texts, Load load) => MessengerWords.Units(texts, load);

    private static string Name(World world, Texts texts, DealPart part, int giver) => part.Kind switch
    {
        DealKind.Goods => All(texts, part),
        DealKind.Tribute => texts["deal.part.Tribute", All(texts, part)],
        DealKind.Trade => texts["deal.part.Trade", Units(texts, part.Load)],
        DealKind.Land when world.TryGet<Building>(new(part.Place), out var building) =>
            texts[$"deal.part.Land.{(Ownership.Of(world, new(part.Place)) == giver ? "leaves" : "stays")}", BuildingWords.NameInside(world, texts, building)],
        DealKind.Land => texts["deal.part.Land.gone"],
        DealKind.Knowledge => texts["deal.part.Knowledge", KnowledgeWords.Name(texts, part.Piece)],
        _ => texts[$"deal.part.{part.Kind}"],
    };

    private static string Help(World world, Texts texts, DealPart part, int giver) => part.Kind switch
    {
        DealKind.Goods => texts[giver == Ownership.FirstCity ? "deal.help.Goods.ours" : "deal.help.Goods.theirs"],
        DealKind.Land => texts[Ownership.Of(world, new(part.Place)) == giver ? "deal.help.Land.leaves" : "deal.help.Land.stays"],
        // The lesson counts only from the day of its stage, and the player must know it before the deal.
        DealKind.Knowledge when giver != Ownership.FirstCity && Sleepers.IsHidden(world, Ownership.FirstCity, part.Piece) =>
            $"{texts["deal.help.Knowledge.later", StageWords.Name(world, texts, Sleepers.StageOf(world, Ownership.FirstCity, part.Piece))]} {KnowledgeWords.Gives(world, texts, PieceKinds.Of(part.Piece))}. {texts["deal.help.Knowledge"]}",
        DealKind.Knowledge when giver != Ownership.FirstCity => $"{KnowledgeWords.Gives(world, texts, PieceKinds.Of(part.Piece))}. {texts["deal.help.Knowledge"]}",
        DealKind.View => texts[giver == Ownership.FirstCity ? "deal.help.View.ours" : "deal.help.View.theirs"],
        _ => texts[$"deal.help.{part.Kind}"],
    };

    // What is still missing says more than what the deal said.
    private static string Left(World world, Texts texts, Promise promise)
    {
        var name = TopCase(Name(world, texts, promise.Part, promise.Giver));
        // The giver keeps its word for a year, but the place is for ever.
        return promise.Land != 0 ? name
            : promise.Left > 0 && promise.Part.Load.Amount > 0 ? texts["deal.row.trips", name, promise.Left, CityWords.Date(texts, End(promise))]
            : texts["deal.row", name, CityWords.Date(texts, End(promise))];
    }

    // A tribute goes on after its next payment.
    private static long End(Promise promise) => promise.Part.Kind == DealKind.Tribute
        ? Math.Max(promise.Due, promise.Next + ((promise.Left - 1) / promise.Part.Loads * (long)Calendar.TicksPerDay))
        : promise.Due;

    private static string All(Texts texts, DealPart part) => Units(texts, part.Load with { Amount = part.Load.Amount * part.Loads });

    private static string TopCase(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}

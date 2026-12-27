using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Sight;

namespace Terra.Play.Diplomacy;

/// <summary>One reason of a part of the relation.</summary>
/// <param name="Text">The whole sentence.</param>
/// <param name="Points">What it adds or takes.</param>
/// <param name="At">Its place, or null.</param>
/// <param name="Brief">At most four words. Only a bad one has them.</param>
public sealed record Reason(string Text, int Points, Position? At = null, string Brief = "");

/// <summary>One part of the relation: what it is now, what that means, and why.</summary>
/// <param name="Name">The key is <c>relation.</c> and this name.</param>
/// <param name="Value">The points.</param>
/// <param name="Least">The start of the scale.</param>
/// <param name="Word">What the value means for the player.</param>
/// <param name="Level">Good, low or bad for the player.</param>
/// <param name="Change">The change since one day ago.</param>
/// <param name="Past">The last days, the oldest first. The value of now is the last one.</param>
/// <param name="Reasons">The strongest first.</param>
public sealed record RelationMeter(
    string Name, int Value, int Least, string Word, Level Level, int Change, IReadOnlyList<int> Past, IReadOnlyList<Reason> Reasons);

/// <summary>A trade that goes on, or a payment in some trips.</summary>
/// <param name="IsWaiting">No carrier comes today. The state says why.</param>
/// <param name="IsView">It is no trade: the two cities share what they see.</param>
public sealed record TradeLine(int Id, Load Brings, Load Takes, string Text, string State, bool CanEnd, bool IsWaiting = false, bool IsView = false)
{
    /// <summary>The goods as signs. The text is the same as a sentence.</summary>
    public IReadOnlyList<GoodLine> Goods { get; init; } = [];
}

/// <summary>A gift that one person can carry.</summary>
/// <param name="Effects">Everything that it changes, such as the trust and the anger about trees.</param>
public sealed record GiftOffer(Load Load, string Text, int Trust, string Effects);

/// <summary>What a neighbor feels about another one.</summary>
public sealed record Tie(int City, string Text, Level Level);

/// <summary>Everything about one neighbor, for the page of the relation.</summary>
public static class RelationWords
{
    /// <summary>The rules offer trade above this trust.</summary>
    private const int Doubt = -10;

    /// <summary>From here on, the neighbor also brings food in a bad time.</summary>
    private const int Friend = 30;
    private const int Some = 10;
    private const int Much = 25;

    private static readonly Good[] Presents = [.. GoodKinds.Traded.OrderBy(good => GoodKinds.Foods.IndexOf(good) is >= 0 and var at ? at : GoodKinds.Count)];

    private static readonly string[] AboutDeals = ["notice.DealAgreed", "notice.DealDone", "notice.DealRefused", "notice.DealLapsed", "notice.PartLapsed", "notice.WeBrokeADeal", "notice.TheyBrokeADeal"];

    // A place on the map does not answer these. The page does.
    private static readonly string[] OnThePage = ["notice.TradeWaits", "notice.TradeStopped", "notice.TradeMissed", "notice.DoorsClosed", "notice.DoorsOpened", "notice.NoFamilies", "notice.ViewShared", "notice.ViewEnded", "notice.SoldiersGather", "notice.SoldiersLeft",
        .. AboutDeals];

    /// <summary>A click on this notice opens the page of the deals, with the last answer and what goes on.</summary>
    public static bool IsAboutDeals(Words.Notice notice) => AboutDeals.Contains(notice.Key);

    /// <summary>A click on this notice opens the page of the relation.</summary>
    public static bool IsOnThePage(Words.Notice notice) => OnThePage.Contains(notice.Key);

    /// <summary>The names of the cities that keep their doors closed to us.</summary>
    public static string ClosedTo(World world, Texts texts) =>
        texts.List([.. Relations.ClosedTo(world, Ownership.FirstCity).Select(city => NeighborNews.InWords(world, texts, city))]);

    /// <summary>The neighbor of the news, or null for news about ourselves.</summary>
    public static int? Of(World world, Terra.Sim.Notices.Notice notice) =>
        // Its place is a soldier, or nobody in the fog.
        notice.Kind == NoticeKind.SoldiersCome ? world.All<Raid>().Where(item => item.Component is { Victim: Ownership.FirstCity, Stage: RaidStage.March }).Select(item => (int?)item.Component.City).FirstOrDefault()
        : !News.IsOfNeighbor(notice.Kind) && notice.Kind != NoticeKind.NoFamilies ? null
        : world.Has<City>(new(notice.Place)) ? notice.Place

        // A save from before the second neighbor has no number there, and only one neighbor.
        : Ownership.Cities(world).Skip(1).ToArray() is [var only] ? only : null;

    public static string Name(World world, int city) => world.Get<City>(new(city)).Name;

    /// <summary>The most important thing, in one sentence.</summary>
    public static string Summary(World world, Texts texts, int city)
    {
        var (state, name) = (StateOf(world, city), Name(world, city));
        return state switch
        {
            "closed" => $"{texts["summary.closed"]} {WayOut(world, texts, city)}.",
            "land" => texts["summary.land", OnTheirLand(world, city), name],
            _ => texts[$"summary.{state}", name],
        };
    }

    /// <summary>What matters most in the relation now. The keys <c>summary.</c> and <c>brief.relation.</c> have its words.</summary>
    internal static string StateOf(World world, int city)
    {
        var relation = Relations.Of(world, city, Ownership.FirstCity);
        return NeighborNews.IsEmpty(world, city) ? "empty"
            : Raids.Of(world, city, Ownership.FirstCity) is { Stage: not RaidStage.Plan } raid ? $"raid.{raid.Stage}"
            : MessengerWords.Waiting(world, city) is not null ? "waits"
            : MessengerWords.IsAnswerOnTheWay(world, city) ? "answer"
            : Wars.IsOn(world, city, Ownership.FirstCity) ? "war"
            : relation.LastMessage < 0 ? "unknown"
            : relation.Stance == Stance.Closed ? "closed"
            : OnTheirLand(world, city) > 0 ? "land"
            : relation.Trust >= Friend ? "friend"
            : relation.Trust <= Doubt ? "doubt"
            : TradesWith(world, city).ToArray() is { Length: > 0 } trades ? trades.All(trade => trade.Pause != Pause.None) ? "trade-waits" : "trade"
            : "calm";
    }

    private static int OnTheirLand(World world, int city) =>
        Grievances.Of(world, city, Ownership.FirstCity).Count(item => item.Grievance.Talks != Talks.Settled && Grievances.BuildingOf(world, item.Grievance) != null);

    // The trades that go on until somebody ends them. A payment in some trips and a part of a deal are none.
    private static IEnumerable<Agreement> TradesWith(World world, int city) => world.All<Agreement>().Select(item => item.Component)
        .Where(trade => trade is { IsAgreed: true, Partner: Ownership.FirstCity, Owed: <= 0 } && trade.Carrier == city && !world.Has<Promise>(new(trade.Reason)));

    /// <summary>
    /// The button that ends a raid at once: what the player gives for it, or null when no soldiers come. It is always
    /// there, so a player who wants no fight never needs one.
    /// </summary>
    public static (string Title, string Result, Order Order)? Peace(World world, Texts texts, int city)
    {
        if (Raids.Of(world, city, Ownership.FirstCity) is not { Stage: not RaidStage.Plan } raid)
        {
            return null;
        }
        var isLand = world.TryGet<Grievance>(new(raid.Subject), out var wrong) && wrong.Cause == GrievanceCause.Building;
        return (texts["peace.title"], texts[isLand ? "peace.building" : "peace.pay"], new GiveIn(city));
    }

    /// <summary>
    /// What the player can do now to open the doors again. All words about closed doors end with it, so no problem is
    /// without a way out.
    /// </summary>
    public static string WayOut(World world, Texts texts, int city) => Amends.IsBlocked(world, city, Ownership.FirstCity)
        ? texts["way-out.building"]
        : texts["way-out.gift", Amends.GiftsLeft(world, city, Ownership.FirstCity)];

    /// <summary>The line below the name of the city.</summary>
    public static (string Text, bool IsBad) StanceOf(World world, Texts texts, int city)
    {
        var isEmpty = NeighborNews.IsEmpty(world, city);
        var stance = Relations.Of(world, city, Ownership.FirstCity).Stance;
        return !isEmpty && Wars.IsOn(world, city, Ownership.FirstCity) ? (texts["stance.war"], true) : (texts[isEmpty ? "stance.empty" : $"stance.{stance}"], !isEmpty && stance == Stance.Closed);
    }

    /// <summary>What the player learned about them, from the talks.</summary>
    public static IReadOnlyList<string> Character(World world, Texts texts, int city) =>
        [.. Terra.Sim.Diplomacy.Character.Known(world, city).Select(trait => texts[Terra.Sim.Diplomacy.Character.Key(trait)])];

    /// <summary>What they feel about the other neighbors: friends, a trade or closed doors. Without a second one there is nothing.</summary>
    public static IReadOnlyList<Tie> Ties(World world, Texts texts, int city) =>
    [
        .. NeighborNews.Known(world).Where(other => other != city && NeighborNews.IsMet(world, other) && Ownership.HasPeople(world, other) && Ownership.HasPeople(world, city)).Select(other =>
        {
            // Each one has its own opinion. But both sides know a closed door, and that they met.
            var (relation, back) = (Relations.Of(world, city, other), Relations.Of(world, other, city));
            var word = relation.Stance == Stance.Closed || back.Stance == Stance.Closed ? "closed" : relation.Trust >= Friend ? "friend" : relation.Trust <= Doubt ? "doubt"
                : world.All<Agreement>().Any(item => item.Component.IsAgreed && item.Component.IsBetween(city, other)) ? "trade"
                : Math.Max(relation.LastMessage, back.LastMessage) < 0 ? "unknown" : "calm";
            return new Tie(other, texts[$"tie.{word}", Name(world, other)], word switch { "closed" or "doubt" => Level.Bad, "friend" or "trade" => Level.Good, _ => Level.Low });
        }),
    ];

    /// <summary>For the sign in the top bar.</summary>
    public static Level LevelOf(World world, int city)
    {
        var relation = Relations.Of(world, city, Ownership.FirstCity);
        return NeighborNews.IsEmpty(world, city) ? Level.Low
            : relation.Stance == Stance.Closed ? Level.Bad
            : relation.Trust <= Doubt || Grievances.Total(world, city, Ownership.FirstCity) >= Some ? Level.Low
            : Level.Good;
    }

    public static IReadOnlyList<RelationMeter> Meters(World world, Texts texts, int city)
    {
        const int us = Ownership.FirstCity;
        var relation = Relations.Of(world, city, us);
        var past = RelationDiary.Of(world, city, us);
        var wrongs = Grievances.Of(world, city, us).OrderByDescending(item => item.Grievance.Points)
            .Select(item => new Reason(Wrong(world, texts, item.Entity, item.Grievance), item.Grievance.Points, item.Grievance.At, BriefOf(world, texts, item.Grievance))).ToArray();
        IReadOnlyList<Reason> Why(RelationPart part) =>
        [
            .. relation.Reasons.Items.Where(reason => reason.Part == part && reason.Points != 0)
                .OrderByDescending(reason => Math.Abs(reason.Tenths)).Select(reason => new Reason(ReasonText(world, texts, city, reason), reason.Points, Brief: texts.Has($"brief.reason.{reason.Cause}") ? texts[$"brief.reason.{reason.Cause}"] : "")),
        ];
        RelationMeter Meter(string name, int value, int least, int step, Level level, Func<RelationMark, int> of, IReadOnlyList<Reason> why)
        {
            int[] all = [.. past.Select(of), value];
            return new(name, value, least, texts[$"level.{name}.{step}"], level, value - all[Math.Max(0, all.Length - 1 - RelationDiary.PerDay)], all, why);
        }
        var grievances = Grievances.Total(world, city, us);
        return
        [
            Meter("Trust", relation.Trust, -100, relation.Trust <= Doubt ? 0 : relation.Trust < Friend ? 1 : 2,
                relation.Trust <= Doubt ? Level.Bad : relation.Trust < Friend ? Level.Low : Level.Good, mark => mark.Trust, Why(RelationPart.Trust)),
            Meter("Fear", relation.Fear, 0, Step(relation.Fear), Level.Low, mark => mark.Fear, Why(RelationPart.Fear)),
            Meter("Trade", relation.Trade, 0, Step(relation.Trade), relation.Trade >= Some ? Level.Good : Level.Low, mark => mark.Trade, Why(RelationPart.Trade)),
            Meter("Grievances", grievances, 0, relation.Stance == Stance.Closed && grievances >= Much ? 3 : Step(grievances),
                grievances >= Much ? Level.Bad : grievances >= Some ? Level.Low : Level.Good, mark => mark.Grievances, wrongs),
        ];
    }

    public static IReadOnlyList<TradeLine> Deals(World world, Texts texts, int city) =>
    [
        .. world.All<Agreement>().Where(item => item.Component is { IsAgreed: true, Partner: Ownership.FirstCity } && item.Component.Carrier == city && !NeighborNews.IsEmpty(world, city)
                // The page of the deals shows what belongs to one.
                && !world.Has<Promise>(new(item.Component.Reason)))
            .Select(item => DealOf(texts, item.Entity.Id, item.Component)),
        .. world.All<SharedView>().Where(item => item.Component is { To: Ownership.FirstCity } && item.Component.From == city)
            .Select(item => new TradeLine(item.Entity.Id, Load.None, Load.None, texts["deal.view"], texts["deal.view.until", CityWords.Date(texts, item.Component.Until)], true, IsView: true)),
    ];

    /// <summary>What the player can hope for when there is no agreement, or null.</summary>
    public static string? NextDeal(World world, Texts texts, IReadOnlyList<TradeLine> deals) =>
        deals.Count == 0 ? texts["deal.none"]
        : Vision.Of(world).IsAbsolute || deals.Any(deal => deal.IsView) ? null
        : texts["deal.view.none"];

    /// <summary>The gifts that our stores allow. It copies the world for each one, so do not ask in each picture.</summary>
    public static IReadOnlyList<GiftOffer> Gifts(World world, Texts texts, int city) => NeighborNews.IsEmpty(world, city) ? [] :
    [
        .. Presents.Select(good => Forecast.GiftOf(world, good)).OfType<Load>()
            .Select(load => (Load: load, Forecast: Forecast.OfGift(world, city, load)))
            .Select(gift => new GiftOffer(
                gift.Load, MessengerWords.Units(texts, gift.Load), gift.Forecast.Trust,
                string.Join('\n', MessengerWords.Effects(texts, gift.Forecast).Select(effect => effect.Text)))),
    ];

    /// <summary>Why nobody can carry a gift now, or null.</summary>
    public static string? GiftObstacle(World world, Texts texts, int city) =>
        !Sights.Knows(world, Ownership.FirstCity, city) ? texts["refusal.NotMet"] : Envoys.CanGo(world, Ownership.FirstCity) ? null : texts["page.gifts.nobody"];

    // A payment in some trips is no trade. The player cannot end it here, because half a payment settles nothing.
    private static TradeLine DealOf(Texts texts, int id, Agreement deal) => deal.Owed > 0
        ? new(id, deal.Brings, deal.Takes, texts["deal.owed", MessengerWords.Units(texts, deal.Takes with { Amount = deal.Takes.Amount * deal.Owed })], texts["deal.loads", deal.Owed], false)
        {
            Goods = [.. new[] { GoodLines.Of(texts, "goods.owed", deal.Takes with { Amount = deal.Takes.Amount * deal.Owed }) }.OfType<GoodLine>()],
        }
        : new(
            id, deal.Brings, deal.Takes,
            texts["deal", MessengerWords.Units(texts, deal.Brings), MessengerWords.Units(texts, deal.Takes)],
            deal.Pause != Pause.None ? texts[deal.PauseKey]
                : deal.Missed > 0 ? texts["deal.missed", deal.Missed]
                : texts["deal.done", deal.Done],
            true, deal.Pause != Pause.None)
        {
            Goods = GoodLines.Trade(texts, deal.Brings, deal.Takes),
        };

    private static int Step(int value) => value < Some ? 0 : value < Much ? 1 : 2;

    // With fog, they can only believe what they saw or heard, and the player wants to know from whom.
    private static string ReasonText(World world, Texts texts, int city, RelationReason reason) => reason.Cause switch
    {
        RelationCause.Larger when !Vision.Of(world).IsAbsolute => texts["relation.Larger.seen"],
        RelationCause.BuildsClose when Rumors.LastClose(world, city, Ownership.FirstCity) is { } last =>
            $"{texts[reason.Key]}. {Told(texts, last, texts["told.building", BuildingWords.NameInside(world, texts, last.Building)])}",
        _ => texts[reason.Key],
    };

    private static string Told(Texts texts, KnownBuilding building, string what) => texts[$"told.{building.Told}", what];

    private static string BriefOf(World world, Texts texts, Grievance wrong) => wrong.Cause switch
    {
        GrievanceCause.Trees => texts["brief.reason.Trees"],
        GrievanceCause.Violence => texts[$"brief.reason.{RelationCause.Attacked}"],
        GrievanceCause.BrokenDeal => texts[$"brief.reason.{RelationCause.BrokenDeal}"],
        _ => world.TryGet<Building>(new(wrong.Place), out var building) ? texts["brief.reason.Building", BuildingWords.Name(world, texts, building)] : texts["brief.reason.past"],
    };

    private static string Wrong(World world, Texts texts, Entity entity, Grievance wrong)
    {
        var zone = texts[$"zone.{wrong.Zone}"];
        if (wrong.Cause == GrievanceCause.Trees)
        {
            return texts["wrong.Trees", zone];
        }
        if (wrong.Cause == GrievanceCause.Violence)
        {
            return texts["wrong.Violence", zone];
        }
        if (wrong.Cause == GrievanceCause.BrokenDeal)
        {
            return texts["wrong.BrokenDeal"];
        }
        if (!world.TryGet<Building>(new(wrong.Place), out var building))
        {
            return texts[wrong.Place != 0 && !Vision.Of(world).IsAbsolute ? "wrong.unseen" : "wrong.past", zone];
        }
        var talks = texts[$"talks.{MessengerWords.Talk(world, entity) ?? $"{wrong.Talks}"}"];
        return texts[
            "wrong.Building", BuildingWords.Name(world, texts, building), zone,
            Rumors.Of(world, wrong.Victim, wrong.Place) is { } rumor ? $"{Told(texts, rumor, texts["told.it"])}. {talks}" : talks];
    }
}

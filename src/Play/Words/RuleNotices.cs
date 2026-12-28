using RuleNotice = Terra.Sim.Notices.Notice;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Knowledge;
using Terra.Play.Money;
using Terra.Play.Stories;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Water;

namespace Terra.Play.Words;

/// <summary>Turns the notices of the rules into words, with the thing or the person that shows the problem best.</summary>
internal static class RuleNotices
{
    // Good news is a small sign for the whole day of the rules. A loss has a line, so it goes away sooner. Advice is short too.
    private const int GoodNews = 120 * World.TicksPerSecond;
    private const int SadNews = 300 * World.TicksPerSecond;
    private const int Kept = Calendar.TicksPerDay;

    /// <summary>A well so near is a help for a home, in millimetres.</summary>
    internal const int WellReach = 60_000;

    /// <summary>The problems that go on.</summary>
    public static IEnumerable<Notice> Problems(World world, Texts texts)
    {
        // The missing logs are the reason of the cold, so both are one message.
        var isCold = Find(world, NoticeKind.Freezing) is not null;
        return Say(world, texts, notice => notice.Until == 0 && !(isCold && notice.Kind == NoticeKind.LittleFuel) && !IsQuiet(world, notice));
    }

    // Good advice shows for a short time of each day. The player can want a small city, or one with no sheep. And the rules look for a messenger
    // only from time to time, so the notice stays some seconds after the answer.
    private static bool IsQuiet(World world, RuleNotice notice) =>
        (notice.Kind == NoticeKind.MessengerWaits && MessengerWords.Waiting(world) is null) ||
        (notice.Kind is NoticeKind.SoldiersGather or NoticeKind.SoldiersCome && world.All<Raid>().Count == 0) ||
        (notice.Kind == NoticeKind.KnowledgeFades && Memory.AtRisk(world).Count == 0) ||
        (notice.Kind == NoticeKind.NoFamilies && !Relations.IsShunned(world, Ownership.FirstCity)) ||
        (notice.Kind == NoticeKind.LittleFuel && MissingLogs(world) is null) ||
        // Both say the same, and the empty chest is the worse one.
        (notice.Kind == NoticeKind.ChestFalls && (Money.CoinWords.IsShort(world) || (Find(world, NoticeKind.LessPay) is { } less && IsFresh(world, less)))) ||
        (notice.Kind == NoticeKind.NoTrees && !EffortWords.NeedsCamp(world)) ||
        // The end of a zone or of a wood is far away, and a full chest is no need. So the city hears of it once in a year. An empty quarry is a short word each day.
        (notice.Kind is NoticeKind.LittleLeftToDig or NoticeKind.FewTrees or NoticeKind.ChestFull && (world.Now - notice.Since) % Calendar.TicksPerYear >= GoodNews) ||
        (notice.Kind == NoticeKind.NothingLeftToDig && (world.Now - notice.Since) % Calendar.TicksPerDay >= GoodNews) ||
        ((notice.Kind == NoticeKind.HomesFull || (notice.Kind == NoticeKind.FewClothes && notice.Severity == Severity.Info)) && (world.Now - notice.Since) % Calendar.TicksPerDay >= GoodNews);

    /// <summary>What happened a short time ago.</summary>
    public static IEnumerable<Notice> News(World world, Texts texts) =>
        Say(world, texts, notice => notice.Until > 0 && IsFresh(world, notice)
            && (notice.Kind != NoticeKind.DoorsClosed || RelationWords.Of(world, notice) is not { } city || Relations.ClosedTo(world, Ownership.FirstCity).Contains(city)));

    private static IEnumerable<Notice> Say(World world, Texts texts, Func<RuleNotice, bool> isWanted) =>
        world.All<RuleNotice>().Select(item => item.Component).Where(isWanted)
            .OrderBy(notice => notice.Kind).Select(notice => Say(world, texts, notice));

    public static RuleNotice? Find(World world, NoticeKind kind) =>
        world.All<RuleNotice>().FirstOrDefault(item => item.Component.Kind == kind).Component;

    /// <summary>
    /// The notice about the logs for the winter. The camps count the trees that somebody cuts now, and the notice does not.
    /// So it is quiet while the camps say that the wood is enough.
    /// </summary>
    public static RuleNotice? MissingLogs(World world) =>
        Find(world, NoticeKind.LittleFuel) is { } notice && EffortWords.Enough(world, Culture.PeopleOf(world).First(Role.Wood)) is null ? notice : null;

    // It only happened. After a loss, the end of a trade or a no, the player can want to do something, so these have a line.
    private static bool IsSign(RuleNotice notice) =>
        notice is { Until: > 0, Severity: Severity.Info, Kind: not (NoticeKind.TradeStopped or NoticeKind.DealRefused) };

    private static bool IsFresh(World world, RuleNotice notice) =>
        world.Now < notice.Until - Kept + (IsSign(notice) ? Kept : SadNews);

    private static Notice Say(World world, Texts texts, RuleNotice notice)
    {
        var dug = Dug(world, notice);
        var next = dug is null ? null : DigGround.Of(world, dug.Type).Next;
        var help = Help(world, notice.Kind, next is not null, dug?.Kind.Digs ?? Good.Stone);
        var neighbor = RelationWords.Of(world, notice);
        var name = neighbor is { } known ? NeighborNews.InWords(world, texts, known) : "";
        var text = notice.Kind switch
        {
            // With hungry people, the days of food are not the news. The food can also be too far away.
            NoticeKind.LittleFood when notice.Count > 0 => texts["notice.Hungry", notice.Count],
            NoticeKind.LittleFood => texts[notice.Key, CityWords.Days(texts, Pantry.FoodDays(world))],
            NoticeKind.Freezing when MissingLogs(world) is { } fuel =>
                texts[notice.Count == 1 ? "notice.Freezing.fuel-one" : "notice.Freezing.fuel", notice.Count, texts["units.Wood", fuel.Count]],
            NoticeKind.Birth when notice.Count == 1 && Youngest(world) is { } child =>
                texts[$"notice.Birth.{world.Get<Citizen>(new(child)).Sex}", PersonWords.Name(world, texts, child)],
            NoticeKind.Wedding when Named.Of(world, notice.Place) is not null && Named.Of(world, Family.Of(world, new(notice.Place)).Partner) is { } groom =>
                More(texts, texts["notice.Wedding.names", PersonWords.Name(world, texts, notice.Place), PersonWords.Name(world, texts, groom.Id)], "notice.married.more", notice),

            // An old save has the news and no grave.
            >= NoticeKind.DiedOfAge and <= NoticeKind.DiedInCombat when world.Has<Grave>(new(notice.Place)) =>
                More(texts, StoryWords.Death(world, texts, notice.Place), "notice.died.more", notice),
            NoticeKind.MessengerWaits when notice.Count == 1 => texts["notice.messenger-waits", world.CityName(notice.Place)],
            NoticeKind.NoFamilies when neighbor is { } city =>
                $"{texts[notice.Key, RelationWords.ClosedTo(world, texts)]}. {RelationWords.WayOut(world, texts, city)}",
            NoticeKind.DoorsClosed when neighbor is { } city => $"{texts[notice.Key, name]}. {RelationWords.WayOut(world, texts, city)}",
            NoticeKind.DoorsOpened or NoticeKind.TradeStopped or NoticeKind.TradeWaits or NoticeKind.ViewShared or NoticeKind.ViewEnded => texts[notice.Key, name],
            NoticeKind.TradeMissed or NoticeKind.GiftCame => texts[notice.Key, notice.Count, name],
            NoticeKind.LittleLeftToDig or NoticeKind.NothingLeftToDig when dug is not null =>
                string.Join(". ", ((string?[])[
                    texts[notice.Key, notice.Kind == NoticeKind.LittleLeftToDig ? texts[$"units.{dug.Kind.Digs}", notice.Count] : notice.Count, BuildingWords.Name(world, texts, dug)],
                    DigWords.Next(world, texts, dug, next)]).OfType<string>()),
            // The place itself is gone.
            NoticeKind.LittleLeftToDig or NoticeKind.NothingLeftToDig => texts[$"short.{notice.Kind}"],
            NoticeKind.SoldiersGather or NoticeKind.SoldiersCome => texts[notice.Key, name, notice.Count],
            NoticeKind.SoldiersLeft or NoticeKind.MatterSolved => texts[notice.Key, name],
            >= NoticeKind.DealAgreed and <= NoticeKind.TheyBrokeADeal => texts[notice.Key, name],
            NoticeKind.OnForeignLand when Hosts(world, texts, notice.Count) is { } hosts => texts[notice.Count == 1 ? "notice.OnForeignLand.of-one" : "notice.OnForeignLand.of", notice.Count, hosts],
            NoticeKind.NewStage => StageWords.Say(world, texts, notice),
            NoticeKind.Learned or NoticeKind.NewIdea or NoticeKind.Forgotten or NoticeKind.KnowledgeFades => KnowledgeWords.Say(world, texts, notice),
            NoticeKind.ChestFalls => $"{texts[notice.Key]}. {texts["budget.help"]} {CoinReasons.Say(world, texts)}".TrimEnd(' ', '.'),
            _ => texts[notice.Key, notice.Count],
        };
        // A well near these homes would find nothing, so the way out is another place for the homes.
        if (notice.Kind == NoticeKind.WaterFar && help is not null && !GroundWater.IsAround(world, notice.At, WellReach))
        {
            (help, text) = (null, $"{text}. {texts["notice.help.no-water"]}");
        }
        return new(
            help is null ? text : $"{text}. {texts[$"notice.help.{help}"]}",
            (notice.Kind == NoticeKind.SoldiersCome ? null : neighbor) ?? Person(world, notice) ?? notice.Place, help, notice.Severity, notice.At, notice.Key)
        {
            Line = LineOf(world, texts, notice, name),
            IsNews = IsSign(notice),
            City = neighbor,
            Count = notice.Count,
        };
    }

    // At most five words. Good news has none, because it is only a sign.
    private static string LineOf(World world, Texts texts, RuleNotice notice, string neighbor)
    {
        var key = notice is { Kind: NoticeKind.LittleFood, Count: > 0 } ? "short.Hungry" : $"short.{notice.Kind}";
        return !texts.Has(key) ? ""
            : notice.Kind switch
            {
                NoticeKind.LittleFood when notice.Count == 0 => texts[key, CityWords.Days(texts, Pantry.FoodDays(world))],
                _ when RelationWords.Of(world, notice) is not null => texts[key, neighbor],
                _ => texts[key, notice.Count],
            };
    }

    // The cities on whose land our houses stand, or null when not each of them knows it yet.
    private static string? Hosts(World world, Texts texts, int houses)
    {
        var known = world.All<Grievance>().Select(item => item.Component)
            .Where(wrong => wrong is { Offender: Ownership.FirstCity, Cause: GrievanceCause.Building } && Grievances.BuildingOf(world, wrong) is not null).ToArray();
        return known.Select(wrong => wrong.Place).Distinct().Count() == houses
            ? texts.List([.. known.Select(wrong => wrong.Victim).Distinct().Select(city => NeighborNews.InWords(world, texts, city)).Distinct()]) : null;
    }

    // The quarry of a notice about its ground. The guide looks for the next place then.
    private static Building? Dug(World world, RuleNotice notice)
    {
        if (notice.Kind is not (NoticeKind.LittleLeftToDig or NoticeKind.NothingLeftToDig) || !world.TryGet<Building>(new(notice.Place), out var place))
        {
            return null;
        }
        DigGround.Of(world, place.Type).Refresh();
        return place;
    }

    // The newest one by name, and then the number of the others.
    private static string More(Texts texts, string newest, string key, RuleNotice notice) =>
        notice.Count == 1 ? newest : $"{newest}. {texts[key, notice.Count - 1]}";

    // A person who suffers says more than a place on the ground: the panel shows the reasons.
    private static int? Person(World world, RuleNotice notice) => notice.Kind switch
    {
        NoticeKind.Unhappy => world.Ours<Mood>().Where(item => MoodWords.ThinksOfLeaving(world, item.Entity.Id))
            .OrderBy(item => item.Component.LowSince).Select(item => (int?)item.Entity.Id).FirstOrDefault(),
        NoticeKind.LittleFood when notice.Count > 0 => First(world, needs => needs.Food),
        NoticeKind.Thirsty => First(world, needs => needs.Water),
        NoticeKind.Birth => Youngest(world),
        NoticeKind.Freezing => First(world, needs => needs.Warmth, person => world.TryGet<Resident>(person, out var resident) && !Hearth.HasFuel(world, new(resident.Home))),
        NoticeKind.NoHome => world.Ours<Needs>().Where(item => !world.Has<Resident>(item.Entity) && !world.Has<Leaving>(item.Entity))
            .Select(item => (int?)item.Entity.Id).FirstOrDefault(),

        // The finder can be gone, and a forgotten piece is no thing on the map.
        NoticeKind.Learned => world.Has<Citizen>(new(notice.Place)) ? null : 0,
        NoticeKind.Forgotten or NoticeKind.NewIdea or NoticeKind.NewStage or NoticeKind.SoldiersGather => 0,
        _ => null,
    };

    private static int? Youngest(World world) =>
        world.Ours<Citizen>().OrderByDescending(item => item.Component.Born).ThenByDescending(item => item.Entity.Id)
            .Select(item => (int?)item.Entity.Id).FirstOrDefault();

    private static int? First(World world, Func<Needs, int> need, Func<Entity, bool>? isWanted = null) =>
        world.Ours<Needs>().Where(item => !world.Has<Leaving>(item.Entity) && need(item.Component) == 0 && isWanted?.Invoke(item.Entity) != false)
            .OrderBy(item => item.Component.Health).Select(item => (int?)item.Entity.Id).FirstOrDefault();

    // The building that ends the problem, if nobody builds it already and the people know it.
    private static BuildingType? Help(World world, NoticeKind kind, bool hasNext, Good dug)
    {
        var people = Culture.PeopleOf(world);
        BuildingType? help = kind switch
        {
            NoticeKind.NoHome or NoticeKind.HomesFull => IsPlanned(Role.Home) ? null : people.First(Role.Home),
            NoticeKind.NoTrees or NoticeKind.FewTrees => IsPlanned(Role.Wood) || EffortWords.HasFreeCamp(world) ? null : people.First(Role.Wood),
            NoticeKind.DryFields or NoticeKind.DryYear => IsPlanned(Role.Canal) ? null : people.First(Role.Canal),
            NoticeKind.LittleLeftToDig or NoticeKind.NothingLeftToDig => !hasNext || DigRights.HasPlace(world, Ownership.FirstCity, dug) ? null : people.First(dug == Good.Clay ? Role.Clay : Role.Stone),
            NoticeKind.FewClothes => new[] { Role.Herd, Role.Weaver }
                .Where(wanted => !world.Ours<Building>().Any(item => item.Component.Role == wanted)).Select(wanted => (BuildingType?)people.First(wanted)).FirstOrDefault(),
            NoticeKind.GoodsWait => IsPlanned(Role.Store) ? null : people.First(Role.Store),
            NoticeKind.WaterFar => IsPlanned(Role.Water) ? null : people.First(Role.Water),
            _ => null,
        };
        return help is { } type && people.Builds(type) && StageRules.IsOpen(world, type) ? help : null;

        bool IsPlanned(Role role) =>
            world.Ours<Building>().Any(item => world.Has<Site>(item.Entity) && item.Component.Role == role);
    }
}

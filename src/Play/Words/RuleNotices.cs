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
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Turns the notices of the rules into words.</summary>
internal static class RuleNotices
{
    // Advice is short, because the player can want another city than the one of the advice.
    private const int Advice = 120 * World.TicksPerSecond;

    /// <summary>What happened is on the screen for so long.</summary>
    internal const int Told = 300 * World.TicksPerSecond;

    /// <summary>A well so near is a help for a home, in millimetres.</summary>
    internal const int WellReach = 60_000;

    /// <summary>The problems that go on.</summary>
    public static IEnumerable<Notice> Problems(World world, Texts texts)
    {
        // The missing logs are the reason of the cold, so both are one message.
        var isCold = Find(world, NoticeKind.Freezing) is not null;
        return Say(world, texts, notice => notice.Until == 0 && !(isCold && notice.Kind == NoticeKind.LittleFuel) && !IsQuiet(world, notice));
    }

    // The rules look only from time to time, so a notice can stay some seconds after its reason.
    private static bool IsQuiet(World world, RuleNotice notice) => notice.Kind switch
    {
        NoticeKind.SoldiersGather or NoticeKind.SoldiersCome => world.All<Raid>().Count == 0,
        NoticeKind.NoFamilies => !Relations.IsShunned(world, Ownership.FirstCity),
        NoticeKind.LittleFuel => MissingLogs(world) is null,

        // Both say the same, and the empty chest is the worse one.
        NoticeKind.ChestFalls => Money.CoinWords.IsShort(world) || (Find(world, NoticeKind.LessPay) is { } less && IsFresh(world, less)),
        NoticeKind.NoTrees => !ImportanceWords.NeedsCamp(world),

        // The end of a place is far away, so the city hears of it once. A full chest is no need, and full homes are only advice.
        NoticeKind.LittleLeftToDig or NoticeKind.FewTrees => world.Now - notice.Since >= Told,
        NoticeKind.ChestFull => (world.Now - notice.Since) % Calendar.TicksPerYear >= Told,
        NoticeKind.HomesFull => (world.Now - notice.Since) % Calendar.TicksPerDay >= Advice,
        _ => false,
    };

    /// <summary>What happened a short time ago.</summary>
    public static IEnumerable<Notice> News(World world, Texts texts) =>
        Say(world, texts, notice => notice.Until > 0 && IsFresh(world, notice)
            && (notice.Kind != NoticeKind.DoorsClosed || Relations.ClosedTo(world, Ownership.FirstCity).Contains(notice.City)));

    private static IEnumerable<Notice> Say(World world, Texts texts, Func<RuleNotice, bool> isWanted) =>
        world.All<RuleNotice>().Where(item => isWanted(item.Component))
            // Two notices of one problem are one row, and the worse one wins.
            .OrderBy(item => item.Component.Kind).ThenByDescending(item => item.Component.Severity)
            .Select(item => Say(world, texts, item.Component, IdOf(item.Entity, item.Component)));

    // A problem that goes on keeps its name, also when the rules make its notice again. Each news is one of its own.
    internal static string IdOf(Entity entity, RuleNotice notice)
    {
        if (notice.Until > 0)
        {
            return $"rule:{entity.Id}";
        }

        // The soldiers who gather are the ones who come. Each wood camp and quarry has its own end.
        var kind = notice.Kind == NoticeKind.SoldiersCome ? NoticeKind.SoldiersGather : notice.Kind;
        return kind is NoticeKind.FewTrees or NoticeKind.LittleLeftToDig ? $"problem:{kind}:{notice.Place}" : $"problem:{kind}";
    }

    /// <summary>
    /// The words of a row that the list keeps are still true. A problem holds while the rules have its notice. News holds until
    /// an event takes it back, or a newer count of the same loss takes its place.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="notice">The notice of the rules behind the row.</param>
    /// <param name="id">The name of the row.</param>
    /// <param name="isPinned">A pinned row is history for the player, so closed doors stay told.</param>
    internal static bool Holds(World world, RuleNotice notice, string id, bool isPinned)
    {
        var all = world.All<RuleNotice>();
        if (notice.Until == 0)
        {
            return all.Any(item => item.Component.Until == 0 && IdOf(item.Entity, item.Component) == id);
        }
        if (NoticeRules.Joins(notice.Kind) == Calendar.TicksPerDay
            && all.Any(item => item.Component is var other && other.Kind == notice.Kind && other.City == notice.City && other.Since > notice.Since
                && $"rule:{item.Entity.Id}" != id))
        {
            return false;
        }
        if (!isPinned && notice.Kind == NoticeKind.DoorsClosed && !Relations.ClosedTo(world, Ownership.FirstCity).Contains(notice.City))
        {
            return false;
        }

        // The rules drop news after a day. Before that, only an event takes it away.
        return world.Now >= notice.Until || all.Any(item => $"rule:{item.Entity.Id}" == id);
    }

    public static RuleNotice? Find(World world, NoticeKind kind) =>
        world.All<RuleNotice>().FirstOrDefault(item => item.Component.Kind == kind).Component;

    /// <summary>
    /// The notice about the logs for the winter. The camps count the trees that somebody cuts now, and the notice does not.
    /// So it is quiet while the camps say that the wood is enough. Its number is the one of now, as on each other place of the screen.
    /// </summary>
    public static RuleNotice? MissingLogs(World world) =>
        Find(world, NoticeKind.LittleFuel) is { } notice && Pantry.MissingWinterLogs(world) is > 0 and var missing
            && ImportanceWords.Enough(world, Culture.PeopleOf(world).First(Role.Wood)) is null ? notice with { Count = missing } : null;

    /// <summary>The logs are the reason of the cold. When only the open sites take them, the city has enough, and somebody must carry them home.</summary>
    internal static bool LacksLogs(World world) => Pantry.MissingFuel(world) > 0 && MissingLogs(world) is not null;

    // The rules keep the news longer than the screen shows it.
    private static long ToldAt(RuleNotice notice) => notice.Until > 0 ? notice.Until - Sim.Notices.News.Lasts : notice.Since;

    private static bool IsFresh(World world, RuleNotice notice) => world.Now < ToldAt(notice) + Told;

    // The tick when the screen stops to get it from the rules by its age, or null for a problem that lasts.
    private static long? UntilOf(World world, RuleNotice notice) => notice.Kind switch
    {
        NoticeKind.LittleLeftToDig or NoticeKind.FewTrees => notice.Since + Told,
        NoticeKind.ChestFull => world.Now - ((world.Now - notice.Since) % Calendar.TicksPerYear) + Told,
        NoticeKind.HomesFull => world.Now - ((world.Now - notice.Since) % Calendar.TicksPerDay) + Advice,
        _ => notice.Until > 0 ? ToldAt(notice) + Told : null,
    };

    private static Length LengthOf(RuleNotice notice) => notice.Kind switch
    {
        NoticeKind.Birth or NoticeKind.Wedding or NoticeKind.DiedOfAge or NoticeKind.FamilyCame or NoticeKind.SoldiersLeft => Length.Moment,
        NoticeKind.LittleLeftToDig or NoticeKind.FewTrees or NoticeKind.HomesFull or NoticeKind.ChestFull => Length.News,
        _ => notice.Until > 0 ? Length.News : Length.Lasts,
    };

    /// <summary>The words of one notice of the rules.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="notice">The notice.</param>
    /// <param name="id">The same row keeps it.</param>
    internal static Notice Say(World world, Texts texts, RuleNotice notice, string id)
    {
        notice = notice.Kind == NoticeKind.LittleFuel && MissingLogs(world) is { } logs ? logs : notice;
        var dug = Dug(world, notice);
        var next = dug is null ? null : DigGround.Of(world, dug.Type).Next;
        var help = Help(world, notice, next is not null, dug);
        int? neighbor = notice.City == 0 ? null : notice.City;
        var name = neighbor is { } known ? NeighborNews.InWords(world, texts, known) : "";
        var target = NoticeThings.Of(world, notice);
        var text = notice.Kind switch
        {
            // With hungry people, the days of food are not the news. The food can also be too far away.
            NoticeKind.LittleFood when notice.Count > 0 => texts["notice.Hungry", notice.Count],
            NoticeKind.LittleFood => texts[notice.Key, CityWords.HowLong(texts, Pantry.FoodDays(world))],
            NoticeKind.StoreFar when HasNoStore(world, notice) => texts[notice.Count == 1 ? "notice.StoreFar.no-way.one" : "notice.StoreFar.no-way", notice.Count],
            NoticeKind.StoreRunsOut => $"{texts[notice.Count == 1 ? $"{notice.Key}.one" : notice.Key, notice.Count, CityWords.Days(texts, NearStore.FoodDays(world, new(notice.Place)))]}. {texts[WhyNoFood(world, new(notice.Place))]}",
            NoticeKind.Freezing when LacksLogs(world) && MissingLogs(world) is { } fuel =>
                texts[notice.Count == 1 ? "notice.Freezing.fuel-one" : "notice.Freezing.fuel", notice.Count, texts["units.Wood", fuel.Count]],
            NoticeKind.Birth when world.TryGet<Citizen>(new(notice.Place), out var child) => texts[$"notice.Birth.{child.Sex}", PersonWords.Name(world, texts, notice.Place)],
            NoticeKind.Birth => texts["short.Birth"],
            NoticeKind.Wedding when world.Has<Citizen>(new(notice.Place)) && world.Has<Citizen>(new(notice.Then)) =>
                texts["notice.Wedding.names", PersonWords.Name(world, texts, notice.Place), PersonWords.Name(world, texts, notice.Then)],
            >= NoticeKind.DiedOfAge and <= NoticeKind.DiedInCombat when world.Has<Grave>(new(notice.Place)) =>
                More(texts, StoryWords.Death(world, texts, notice.Place), "notice.died.more", notice),
            NoticeKind.MessengerWaits => texts[$"{notice.Key}{MessengerWords.Until(world, notice.Place)}", world.CityName(notice.Place)],
            NoticeKind.NoFamilies when neighbor is { } city =>
                $"{texts[notice.Key, RelationWords.ClosedTo(world, texts)]}. {RelationWords.WayOut(world, texts, city)}",
            NoticeKind.DoorsClosed when neighbor is { } city => $"{texts[notice.Key, name]}. {RelationWords.WayOut(world, texts, city)}",
            NoticeKind.PeaceEnded when neighbor is { } city && Relations.Of(world, city, Ownership.FirstCity).Stance == Stance.Open => texts["notice.PeaceEnded.open", name],
            NoticeKind.DoorsOpened or NoticeKind.TradeStopped or NoticeKind.TradeWaits or NoticeKind.NoWayThere or NoticeKind.NoWayHome or NoticeKind.NobodyThere or NoticeKind.ViewShared or NoticeKind.ViewEnded or NoticeKind.PeaceEnded => texts[notice.Key, name],
            NoticeKind.TradeMissed or NoticeKind.GiftCame => texts[notice.Key, notice.Count, name],
            NoticeKind.LittleLeftToDig or NoticeKind.NothingLeftToDig when dug is not null =>
                string.Join(". ", ((string?[])[
                    texts[notice.Key, notice.Kind == NoticeKind.LittleLeftToDig ? DigWords.Units(texts, dug, notice.Count) : notice.Count, BuildingWords.Name(world, texts, dug)],
                    DigWords.Next(world, texts, dug, next)]).OfType<string>()),
            // The place itself is gone.
            NoticeKind.LittleLeftToDig or NoticeKind.NothingLeftToDig => texts[$"short.{notice.Kind}"],
            NoticeKind.SoldiersGather or NoticeKind.SoldiersCome => texts[notice.Key, name, notice.Count],
            NoticeKind.SoldiersLeft => texts[notice.Key, name],
            >= NoticeKind.DealAgreed and <= NoticeKind.TheyBrokeADeal => texts[notice.Key, name],
            NoticeKind.OnForeignLand when Hosts(world, texts, notice.Count) is { } hosts => texts[notice.Count == 1 ? "notice.OnForeignLand.of-one" : "notice.OnForeignLand.of", notice.Count, hosts],
            NoticeKind.NewStage => StageWords.Say(world, texts, notice),
            NoticeKind.Learned => KnowledgeWords.Say(world, texts, notice),
            NoticeKind.ChestFalls => $"{texts[notice.Key]}. {texts["budget.help"]} {CoinReasons.Say(world, texts)}".TrimEnd(' ', '.'),
            _ => texts[notice.Key, notice.Count],
        };
        var problem = text;

        // A well near these homes would find nothing, so the way out is another place for the homes.
        if (notice.Kind == NoticeKind.WaterFar && help is not null && !GroundWater.IsAround(world, notice.At, WellReach))
        {
            (help, text) = (null, $"{text}. {texts["notice.help.no-water"]}");
        }
        if (notice.Kind == NoticeKind.GoodsWait && Waiting(world, notice) is { } good && StoreChoice.HasRoom(world, good))
        {
            text = $"{text}. {texts["notice.help.carry"]}";
        }
        if (notice.Kind is NoticeKind.LittleFood or NoticeKind.LittleFuel or NoticeKind.Freezing && JobWords.FixedBeside(world, notice.Kind == NoticeKind.LittleFood) is > 0 and var others)
        {
            text = $"{text}. {texts["notice.fixed-elsewhere", others]}";
        }
        if ((notice.Kind == NoticeKind.LittleFuel || (notice.Kind == NoticeKind.Freezing && LacksLogs(world))) && Pantry.ForSites(world) is > 0 and var walls)
        {
            text = $"{text}. {texts["notice.fuel.sites", texts["units.Wood", walls]]}";
        }
        var way = WayOut.Of(world, texts, notice);
        text = way is null ? text : $"{text}. {way.Help}";
        var isFavorite = world.Has<Remembered>(new(target)) || (world.TryGet<Grave>(new(target), out var grave) && grave.WasRemembered);
        return new(
            help is null ? text : $"{text}. {texts[notice.Kind == NoticeKind.StoreFar ? "notice.help.store-near" : $"notice.help.{help}"]}",
            target, help, notice.Severity, target != 0 || IsAboutPlace(notice.Kind) ? notice.At : null, notice.Key)
        {
            Problem = problem,
            Line = LineOf(world, texts, notice, name),
            Id = id,
            Since = ToldAt(notice),
            // All news of a favorite stays as long as other news.
            Length = isFavorite && LengthOf(notice) == Length.Moment ? Length.News : LengthOf(notice),
            Until = UntilOf(world, notice),
            Source = notice,
            Weight = ((int)notice.Severity * 2) + (notice is { Kind: NoticeKind.LittleFood, Count: > 0 } or { Kind: NoticeKind.SoldiersCome } ? 1 : 0),
            City = neighbor,
            Piece = notice.Piece,
            Way = way,
            IsFavorite = isFavorite,
        };
    }

    // The place itself is what the notice is about: the feast, or where somebody died.
    private static bool IsAboutPlace(NoticeKind kind) => kind is NoticeKind.NewStage or (>= NoticeKind.DiedOfAge and <= NoticeKind.DiedInCombat);

    // At most five words.
    private static string LineOf(World world, Texts texts, RuleNotice notice, string neighbor)
    {
        var key = notice is { Kind: NoticeKind.LittleFood, Count: > 0 } ? "short.Hungry"
            : notice.Kind == NoticeKind.MessengerWaits && MessengerWords.Until(world, notice.Place) == ".soon" ? "short.MessengerWaits.soon"
            : $"short.{notice.Kind}";
        return notice.Kind switch
        {
            NoticeKind.LittleFood when notice.Count == 0 => texts[key, CityWords.HowLong(texts, Pantry.FoodDays(world))],
            NoticeKind.NewStage => texts[$"short.NewStage.{Culture.PeopleOf(world).Stages[notice.Count].Name}"],
            NoticeKind.Learned => KnowledgeWords.Short(texts, notice),
            NoticeKind.StoreFar when HasNoStore(world, notice) => texts[notice.Count == 1 ? "short.StoreFar.no-way.one" : "short.StoreFar.no-way", notice.Count],
            _ when notice.City != 0 => texts[key, neighbor],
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

    // The reason says what the player can do.
    private static string WhyNoFood(World world, Entity store) => $"notice.StoreRunsOut.{LongHaul.Help(world, store) switch
    {
        StoreHelp.NoWay => "no-way",
        StoreHelp.Nobody => "nobody",
        StoreHelp.Morning => "morning",
        StoreHelp.Spring => "spring",
        StoreHelp.Slow => "slow",
        _ => "none",
    }}";

    // No way leads to any store. It is not only far.
    private static bool HasNoStore(World world, RuleNotice notice) => world.TryGet<NearStore>(new(notice.Place), out var near) && near.Store == 0;

    // The newest one by name, and then the number of the others.
    private static string More(Texts texts, string newest, string key, RuleNotice notice) =>
        notice.Count == 1 ? newest : $"{newest}. {texts[key, notice.Count - 1]}";

    // The good that lies ready at the first full place.
    private static Good? Waiting(World world, RuleNotice notice) => world.TryGet<Building>(new(notice.Place), out var full)
        ? GoodKinds.All.Where(good => full.Kind.Makes(good) || full.Kind.Gathers == good).OrderByDescending(good => Storage.Held(world, new(notice.Place), good)).Select(good => (Good?)good).FirstOrDefault() : null;

    // The building that ends the problem, if nobody builds it already and the people know it.
    private static BuildingType? Help(World world, RuleNotice notice, bool hasNext, Building? dug)
    {
        var people = Culture.PeopleOf(world);
        BuildingType? help = notice.Kind switch
        {
            // One hut that is being built does not end the problem of forty people.
            NoticeKind.NoHome => world.Ours<Site>().Sum(item => world.Get<Building>(item.Entity).Kind.Home?.Beds ?? 0) >= notice.Count ? null : people.First(Role.Home),
            NoticeKind.HomesFull => IsPlanned(Role.Home) ? null : people.First(Role.Home),
            NoticeKind.NoTrees or NoticeKind.FewTrees => IsPlanned(Role.Wood) || ImportanceWords.HasFreeCamp(world) ? null : people.First(Role.Wood),
            NoticeKind.DryFields or NoticeKind.DryYear => IsPlanned(Role.Canal) ? null : people.First(Role.Canal),
            NoticeKind.LittleLeftToDig or NoticeKind.NothingLeftToDig => !hasNext || dug is null || DigRights.HasPlace(world, Ownership.FirstCity, dug.Role) ? null : people.First(dug.Role),
            NoticeKind.FewClothes => new[] { Role.Herd, Role.Weaver }
                .Where(wanted => !world.Ours<Building>().Any(item => item.Component.Role == wanted)).Select(wanted => (BuildingType?)people.First(wanted)).FirstOrDefault(),
            // The words say it: a way or a store on this side.
            NoticeKind.StoreFar when HasNoStore(world, notice) => null,
            // Another shelf helps only when all are full. Else somebody has to carry it.
            NoticeKind.GoodsWait when Waiting(world, notice) is { } good => StoreChoice.HasRoom(world, good) || StoreChoice.IsPlanned(world, good) ? null : StoreChoice.For(world, good),
            NoticeKind.GoodsWait or NoticeKind.StoreFar => IsPlanned(Role.Store) ? null : people.First(Role.Store),
            NoticeKind.WaterFar => IsPlanned(Role.Water) ? null : people.First(Role.Water),
            _ => null,
        };
        return help is { } type && people.Builds(type) && StageRules.IsOpen(world, type) ? help : null;

        bool IsPlanned(Role role) =>
            world.Ours<Building>().Any(item => world.Has<Site>(item.Entity) && item.Component.Role == role);
    }
}

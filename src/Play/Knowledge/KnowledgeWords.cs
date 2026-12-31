using Terra.Play.Cities;
using Terra.Play.Civilizations;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using NoticeKind = Terra.Sim.Notices.NoticeKind;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Knowledge;

/// <summary>How far a piece is from the city.</summary>
public enum Nearness : byte
{
    Known,

    /// <summary>The city can learn it now.</summary>
    Near,

    /// <summary>Something else comes first.</summary>
    Far,
}

/// <summary>What the page shows for one piece.</summary>
/// <param name="Piece">The piece.</param>
/// <param name="Realm">Its family.</param>
/// <param name="Name">The name.</param>
/// <param name="Nearness">Known, near or far.</param>
/// <param name="Gives">What it opens or makes better, with both numbers.</param>
/// <param name="Count">The one number that brings it. Null for a known piece.</param>
/// <param name="Ways">What else helps: the lessons with their goods, and a neighbor.</param>
/// <param name="Needs">The names of the pieces that come first and are missing.</param>
/// <param name="Story">Who brought it, how and in which year, or null before that.</param>
/// <param name="Practice">What a school can practice for it: its own number, or the one of what comes first. Null when no practice helps.</param>
/// <param name="IsWish">It is what the choice of the player for the school brings next.</param>
/// <param name="IsPracticed">The player chose the practice that helps it.</param>
public sealed record PieceCard(
    Piece Piece, Realm Realm, string Name, Nearness Nearness, string Gives, PieceCount? Count, IReadOnlyList<string> Ways, IReadOnlyList<string> Needs,
    string? Story, Statistic? Practice, bool IsWish, bool IsPracticed);

/// <summary>Says what the city knows, what is near, and why.</summary>
public static class KnowledgeWords
{
    /// <summary>
    /// All pieces that the city can find or already has, or nothing before the first tick of a city. What belongs to a closed stage
    /// is not there: nobody can do anything about it.
    /// </summary>
    public static IReadOnlyList<PieceCard> Page(World world, Texts texts) => KnowledgeRules.Of(world) is not { } known ? [] :
    [
        .. PieceKinds.All.Where(kind => IsShown(world, known, kind.Piece))
            .Select(kind => Card(world, texts, known, kind)),
    ];

    /// <summary>The page has a tile for it. A piece of others comes only with a deal, so it is there only when the people know it.</summary>
    internal static bool IsShown(World world, CityKnowledge known, Piece piece) =>
        (known.Knows(piece) || Culture.PeopleOf(world).Row(piece) is not null) && !Sleepers.IsHidden(world, Ownership.FirstCity, piece);

    public static string Name(Texts texts, Piece piece) => texts[$"piece.{piece}"];

    /// <summary>What comes before the piece, in one sentence, or null when nothing is missing.</summary>
    public static string? First(Texts texts, PieceCard card) => First(texts, card.Needs);

    private static string? First(Texts texts, IReadOnlyList<string> needs) => needs.Count == 0 ? null
        : texts["knowledge.first", string.Join(texts["and"], needs.Select((name, number) => number == 0 ? name : Inside(name)))];

    /// <summary>What the city must learn before it can make this building, or null when it knows how. The page has the ways to learn it.</summary>
    public static string? Missing(World world, Texts texts, Design design) =>
        KnowledgeRules.Lacks(world, design) is { } kind ? texts["knowledge.missing", Inside(Name(texts, kind.Piece))] : null;

    /// <summary>The number that brings the piece and how far it is, such as "Trees cut: 16 of 40", or null when only a neighbor can teach it.</summary>
    public static string? HowFar(World world, Texts texts, Piece piece) =>
        KnowledgeRules.Of(world) is { } known && !known.Knows(piece) && Culture.PeopleOf(world).Row(piece) is { } row
            ? texts["knowledge.count", texts[$"statistic.{row.Statistic}"], PieceCount.Say(texts, Headway.Of(world, known, row))] : null;

    /// <summary>What the player reads when a building waits for the piece: its number, or that a neighbor must teach it, and what comes first.</summary>
    public static string HowToLearn(World world, Texts texts, Piece piece)
    {
        var known = KnowledgeRules.Of(world)!;
        string[] first = [.. Books.Row(Culture.Of(world), piece).Needs.Where(need => !known.Knows(need)).Select(need => Name(texts, need))];
        return string.Join('\n', new[] { HowFar(world, texts, piece) ?? texts["way.Deal.only"], First(texts, first) }.OfType<string>());
    }

    /// <summary>The works that open the closed ones of these buildings, such as "cut trees and mill grain", or null.</summary>
    internal static string? WorksFor(World world, Texts texts, IEnumerable<BuildingType> buildings)
    {
        string[] works = [.. buildings.Select(type => KnowledgeRules.Lacks(world, type)).OfType<PieceKind>().Select(kind => Culture.PeopleOf(world).Row(kind.Piece)).OfType<BookRow>()
            .Select(row => Inside(texts[$"practice.{row.Statistic}"])).Distinct()];
        return works.Length == 0 ? null : texts.List(works);
    }

    // A name in the middle of a sentence.
    public static string Inside(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    /// <summary>What the piece gives. A gain counts from what the city has now.</summary>
    public static string Gives(World world, Texts texts, PieceKind kind)
    {
        if (Opens(world, kind) is { Count: > 0 } designs)
        {
            return WithGain(world, texts, kind, texts["knowledge.opens", Names(texts, designs)]);
        }
        return OfGain(world, texts, kind);
    }

    // The wedges do both. There is no hidden bonus, so the words say both.
    private static string WithGain(World world, Texts texts, PieceKind kind, string opens) =>
        Gains.IsFor(kind, Culture.Of(world)) ? $"{opens}. {OfGain(world, texts, kind)}" : opens;

    private static string OfGain(World world, Texts texts, PieceKind kind)
    {
        var now = Gains.Percent(world, Ownership.FirstCity, kind.Gain);
        var before = KnowledgeRules.Knows(world, kind.Piece) ? now - kind.Percent : now;
        BuildingType? place = kind.Gain == Gain.Water ? BestWell(world) : null;
        return texts[$"gain.{kind.Gain}", Shown(before), Shown(before + kind.Percent), place is { } well ? texts[$"at.{well}"] : ""];

        int Shown(int percent) => Gains.Shown(kind.Gain, percent, Culture.Of(world), place);
    }

    // A later well has a larger bucket. So the text names the best one of the city, or the first one that these people can build.
    private static BuildingType BestWell(World world)
    {
        var people = Culture.PeopleOf(world);
        var wells = Ownership.All<Building>(world, Ownership.FirstCity).Where(item => item.Component.Role == Role.Water && Storage.IsReady(world, item.Entity)).Select(item => item.Component.Type).ToHashSet();
        return people.All(Role.Water).LastOrDefault(wells.Contains, people.First(Role.Water));
    }

    // What the city could build with it. The buildings of a later stage come only after those of an earlier one, so they are not named.
    private static IReadOnlyList<Design> Opens(World world, PieceKind kind)
    {
        var all = Books.Opens(Culture.Of(world), kind);
        if (all.Count == 0)
        {
            return all;
        }
        var last = Math.Max(StageRules.Last(world), all.Min(design => StageRules.Of(world, design)));
        return [.. all.Where(design => StageRules.Of(world, design) <= last)];
    }

    private static string Names(Texts texts, IReadOnlyList<Design> designs) => string.Join(texts["and"], designs.Select(design => BuildingWords.Name(texts, design)));

    /// <summary>Who brought a piece and how. The words outlive the person.</summary>
    public static string Story(World world, Texts texts, Learning piece) =>
        piece.Finder is { } finder ? texts[$"knowledge.by.{piece.By}", CivilizationKinds.Of(Culture.Of(world)).Names.Of(texts, finder.Person, finder.Sex == Sex.Female, finder.Father)]
        : piece.By == Way.Practice ? texts["knowledge.by.Practice.all"]
        : texts[$"knowledge.by.{piece.By}", texts["knowledge.somebody"]];

    // Nobody saw the day of what the people always knew, and some old saves lost the day. Then there is no year.
    private static string InYear(World world, Texts texts, Learning piece) => piece.By == Way.Old || piece.At < 0 ? Story(world, texts, piece)
        : texts["story.year", (piece.At / Calendar.TicksPerYear) + 1, Story(world, texts, piece)];

    /// <summary>The words of the news. Several pieces that came at once are one piece of news.</summary>
    public static string Say(World world, Texts texts, RuleNotice notice)
    {
        Piece[] pieces = [.. (notice.Pieces?.Items ?? []).Where(piece => KnowledgeRules.Knows(world, piece))];
        if (pieces.Length == 0)
        {
            return Short(texts, notice);
        }
        if (pieces is [var one])
        {
            var kind = PieceKinds.Of(one);
            var gives = Opens(world, kind) is { Count: > 0 } designs ? WithGain(world, texts, kind, texts["knowledge.now", Names(texts, designs)]) : Gives(world, texts, kind);
            return texts[notice.Key, Name(texts, one), Story(world, texts, KnowledgeRules.Of(world)!.Find(one)!), gives];
        }
        Design[] opened = [.. pieces.SelectMany(piece => Opens(world, PieceKinds.Of(piece))).Distinct()];
        var all = texts["notice.Learned.many", All(texts, pieces)];
        return opened.Length == 0 ? all : $"{all}. {texts["knowledge.now", texts.List([.. opened.Select(design => BuildingWords.Name(texts, design))])]}";
    }

    /// <summary>The row of the news. Three names do not fit in it.</summary>
    internal static string Short(Texts texts, RuleNotice notice) => notice.Pieces?.Items is { Count: > 2 } many ? texts["short.Learned.many", many.Count]
        : texts["short.Learned", All(texts, notice.Pieces?.Items ?? [])];

    private static string All(Texts texts, IReadOnlyList<Piece> pieces) => texts.List([.. pieces.Select((piece, number) => number == 0 ? Name(texts, piece) : Inside(Name(texts, piece)))]);

    private static PieceCard Card(World world, Texts texts, CityKnowledge known, PieceKind kind)
    {
        var row = Books.Row(Culture.Of(world), kind.Piece);
        var story = known.Find(kind.Piece);
        var nearness = story is not null ? Nearness.Known : KnowledgeRules.IsNear(known, row) ? Nearness.Near : Nearness.Far;
        return new(
            kind.Piece, kind.Realm, Name(texts, kind.Piece), nearness, Gives(world, texts, kind), story is null ? PieceCount.Of(world, texts, known, row) : null,
            story is null ? Ways(world, texts, known, row) : [],
            [.. row.Needs.Where(need => !known.Knows(need)).Select(need => Name(texts, need))],
            story is null ? null : InYear(world, texts, story), Practice.For(world, known, kind.Piece), false, false);
    }

    /// <summary>The choice of the player for the school brings this piece next.</summary>
    internal static bool IsWished(World world, CityKnowledge known, Statistic? study, Piece piece) => study is { } statistic && Practice.Next(world, known, statistic)?.Piece == piece;

    /// <summary>The stage that brings the school, or null when the city can build one.</summary>
    internal static string? SchoolStage(World world, Texts texts) => Culture.PeopleOf(world).First(Role.School) is var type && StageRules.IsOpen(world, type) ? null
        : StageWords.Name(world, texts, StageRules.Of(world, type));

    // What else brings it. The number itself is always in sight.
    private static string[] Ways(World world, Texts texts, CityKnowledge known, BookRow row)
    {
        List<string> ways = [];
        if (Headway.Of(world, known, row) is { IsReached: false } way)
        {
            var lessons = Practice.Lessons(row.Statistic, way.Left);
            var lesson = Culture.PeopleOf(world).Of(Culture.PeopleOf(world).First(Role.School)).Recipe!.In;
            ways.Add(texts["way.School", lessons, BuildingWords.Price(texts, GoodKinds.All.Aggregate(Amounts.Empty, (all, good) => all.With(good, lesson[good] * lessons)))]);
        }
        ways.Add(texts["way.Deal"]);
        return [.. ways];
    }
}

using Terra.Play.Cities;
using Terra.Play.Civilizations;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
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
/// <param name="Share">How much of it is done, from 0 to 1.</param>
/// <param name="Gives">What it opens or makes better, with both numbers.</param>
/// <param name="Ways">Each way to learn it, with its price.</param>
/// <param name="Needs">The names of the pieces that come first and are missing.</param>
/// <param name="Story">Who brought it, or null before that.</param>
/// <param name="Who">The people of the city who know it now, or null for a piece that nobody found yet.</param>
/// <param name="IsWish">The player chose it for the school.</param>
/// <param name="IsTaught">The own school can teach it. A piece of others comes only with a trade.</param>
public sealed record PieceCard(
    Piece Piece, Realm Realm, string Name, Nearness Nearness, float Share, string Gives, IReadOnlyList<string> Ways, IReadOnlyList<string> Needs,
    string? Story, PieceHolders? Who, bool IsWish, bool IsTaught)
{
    /// <summary>What the school still needs for it: the lessons and their goods. Zero when only another way brings it.</summary>
    public (int Lessons, Amounts Goods) Price { get; init; }

    /// <summary>The work that brings it now with no school, and how far it is. Null when no work brings it.</summary>
    public string? AtWork { get; init; }
}

/// <summary>Who keeps a piece.</summary>
/// <param name="People">The people, for a selection.</param>
/// <param name="Text">Their names, or what keeps the piece without them.</param>
/// <param name="IsInDanger">One more death, or only time, takes the piece away.</param>
public sealed record PieceHolders(IReadOnlyList<int> People, string Text, bool IsInDanger);

/// <summary>Says what the city knows, what is near, and why.</summary>
public static class KnowledgeWords
{
    /// <summary>More names say nothing more.</summary>
    private const int MostNames = 3;

    /// <summary>
    /// All pieces that the city can find or already has, or nothing before the first tick of a city. What belongs to a closed stage
    /// is not there: nobody can do anything about it.
    /// </summary>
    public static IReadOnlyList<PieceCard> Page(World world, Texts texts) => KnowledgeRules.Of(world) is not { } known ? [] :
    [
        .. PieceKinds.All.Where(kind => IsShown(world, known, kind.Piece))
            .Select(kind => Card(world, texts, known, kind)),
    ];

    /// <summary>The page has a tile for it.</summary>
    internal static bool IsShown(World world, CityKnowledge known, Piece piece) =>
        (known.Find(piece) != null || Culture.PeopleOf(world).Row(piece) is not null) && !Sleepers.IsHidden(world, Ownership.FirstCity, piece);

    public static string Name(Texts texts, Piece piece) => texts[$"piece.{piece}"];

    /// <summary>What comes before the piece, in one sentence, or null when nothing is missing.</summary>
    public static string? First(Texts texts, PieceCard card) => card.Needs.Count == 0 ? null
        : texts["knowledge.first", string.Join(texts["and"], card.Needs.Select((name, number) => number == 0 ? name : Inside(name)))];

    /// <summary>What the city must learn before it can make this building, or null when it knows how. The page has the ways to learn it.</summary>
    public static string? Missing(World world, Texts texts, Design design) =>
        KnowledgeRules.Lacks(world, design) is { } kind ? texts["knowledge.missing", Inside(Name(texts, kind.Piece))] : null;

    /// <summary>
    /// The people learn it now by a work that they do each day, with how much is done, or null. It is the way that needs no order,
    /// so the player must see it first.
    /// </summary>
    public static string? AtWork(World world, Texts texts, Piece piece) => PracticeOf(world, piece) is { } row
        ? texts["knowledge.at-work", texts[$"skill.by.{row.Skill}"], (KnowledgeRules.Of(world)!.Find(piece)?.Progress ?? 0) * 100L / Learning.Full] : null;

    private static BookRow? PracticeOf(World world, Piece piece) =>
        KnowledgeRules.Of(world) is { } known && Culture.PeopleOf(world).Row(piece) is { Practice: > 0 } row && KnowledgeRules.CanLearn(world, known, row) ? row : null;

    /// <summary>The works that bring the knowledge for the closed ones of these buildings, such as "by cutting wood", or null.</summary>
    internal static string? WorksFor(World world, Texts texts, IEnumerable<BuildingType> buildings)
    {
        string[] works = [.. buildings.Select(type => KnowledgeRules.Lacks(world, type)).OfType<PieceKind>().Select(kind => PracticeOf(world, kind.Piece)).OfType<BookRow>()
            .Select(row => texts[$"skill.by.{row.Skill}"]).Distinct()];
        return works.Length == 0 ? null : texts.List(works);
    }

    // A name in the middle of a sentence.
    private static string Inside(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    /// <summary>The own school can teach it. A piece of others comes only with a trade.</summary>
    private static bool IsTaught(World world, Piece piece) => Culture.PeopleOf(world).Row(piece) is not null;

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
    public static string Story(World world, Texts texts, Learning piece)
    {
        var who = piece.Finder is { } finder
            ? CivilizationKinds.Of(Culture.Of(world)).Names.Of(texts, finder.Person, finder.Sex == Sex.Female, finder.Father)
            : texts["knowledge.somebody"];
        return texts[$"knowledge.by.{piece.By}", who];
    }

    /// <summary>The words of the news and of the warning.</summary>
    public static string Say(World world, Texts texts, RuleNotice notice)
    {
        switch (notice.Kind)
        {
            case NoticeKind.Learned when KnowledgeRules.Of(world)?.Find(notice.Piece) is { } last:
                var kind = PieceKinds.Of(last.Piece);
                var gives = Opens(world, kind) is { Count: > 0 } designs ? WithGain(world, texts, kind, texts["knowledge.now", Names(texts, designs)]) : Gives(world, texts, kind);
                return texts[notice.Key, Name(texts, last.Piece), Story(world, texts, last), gives];
            case NoticeKind.NewIdea when world.Has<Citizen>(new(notice.Place)):
                return texts[notice.Key, Name(texts, notice.Piece), PersonWords.Name(world, texts, notice.Place)];
            case NoticeKind.Forgotten:
                return texts[Culture.PeopleOf(world).Row(notice.Piece) is null ? "notice.Forgotten.others" : notice.Key, Name(texts, notice.Piece)];
            case NoticeKind.KnowledgeFades:
                // The most urgent one has its name, so that the player knows what to do.
                var urgent = !world.Has<Citizen>(new(notice.Place)) ? AskForSchool(world, texts, "notice.KnowledgeFades.nobody", Name(texts, notice.Piece))
                    : AskForSchool(world, texts, "notice.KnowledgeFades.last", PersonWords.Name(world, texts, notice.Place), Name(texts, notice.Piece));
                return notice.Count > 1 ? $"{urgent}. {texts[notice.Key, notice.Count - 1]}" : urgent;
            default:
                return texts[$"short.{notice.Kind}", Name(texts, notice.Piece)];
        }
    }

    private static PieceCard Card(World world, Texts texts, CityKnowledge known, PieceKind kind)
    {
        var row = Books.Row(Culture.Of(world), kind.Piece);
        var state = known.Find(kind.Piece);
        var nearness = state is { IsKnown: true } ? Nearness.Known : KnowledgeRules.IsNear(known, row) ? Nearness.Near : Nearness.Far;
        return new(
            kind.Piece, kind.Realm, Name(texts, kind.Piece), nearness, (state?.Progress ?? 0) / (float)Learning.Full,
            Gives(world, texts, kind), nearness == Nearness.Known ? [] : Ways(world, texts, row, state?.Progress ?? 0, nearness == Nearness.Near),
            [.. row.Needs.Where(need => !known.Knows(need)).Select(need => Name(texts, need))],
            state is { IsKnown: true } ? Story(world, texts, state) : null, state is { IsKnown: true } ? Who(world, texts, state) : null, known.Study == kind.Piece, IsTaught(world, kind.Piece))
        {
            Price = nearness == Nearness.Known ? default : Price(world, row, state?.Progress ?? 0),
            AtWork = AtWork(world, texts, kind.Piece),
        };
    }

    /// <summary>The stage that brings the school, or null when the city can build one.</summary>
    internal static string? SchoolStage(World world, Texts texts) => Culture.PeopleOf(world).First(Role.School) is var type && StageRules.IsOpen(world, type) ? null
        : StageWords.Name(world, texts, StageRules.Of(world, type));

    // Only a school keeps all knowledge. A hamlet has none yet, so its words name what helps until then.
    private static string AskForSchool(World world, Texts texts, string key, params object[] parts) =>
        SchoolStage(world, texts) is { } stage ? texts[$"{key}.later", [.. parts, stage]] : texts[key, parts];

    private static PieceHolders Who(World world, Texts texts, Learning piece)
    {
        var people = Memory.Living(world, Ownership.FirstCity, piece);
        var isInDanger = Memory.AtRisk(world).Any(item => item.Piece.Piece == piece.Piece);
        var names = people.Take(MostNames).Select(person => PersonWords.Name(world, texts, person)).ToArray();
        var text = people.Count switch
        {
            0 => isInDanger ? AskForSchool(world, texts, "knowledge.who.nobody") : texts["knowledge.who.kept"],
            1 when isInDanger => AskForSchool(world, texts, "knowledge.who.last", names[0]),
            <= MostNames => texts["knowledge.who", names.Length == 1 ? names[0] : $"{string.Join(", ", names[..^1])}{texts["and"]}{names[^1]}"],
            _ => texts["knowledge.who.more", string.Join(", ", names), people.Count - MostNames],
        };
        return new(people, text, isInDanger);
    }

    // Only what is missing: other ways and an old knowledge already filled a part.
    private static (int Lessons, Amounts Goods) Price(World world, BookRow row, int progress)
    {
        if (!IsTaught(world, row.Piece))
        {
            return default;
        }
        var lessons = Learning.StepsLeft(progress, row.Lessons);
        var lesson = Culture.PeopleOf(world).Of(Culture.PeopleOf(world).First(Role.School)).Recipe!.In;
        return (lessons, GoodKinds.All.Aggregate(Amounts.Empty, (all, good) => all.With(good, lesson[good] * lessons)));
    }

    private static string[] Ways(World world, Texts texts, BookRow row, int progress, bool isNear)
    {
        List<string> ways = [];
        if (IsTaught(world, row.Piece))
        {
            var (lessons, price) = Price(world, row, progress);
            ways.Add(texts["way.School", lessons, BuildingWords.Price(texts, price)]);
            if (row.Practice > 0)
            {
                ways.Add(texts[isNear ? "way.Practice" : "way.Practice.later", texts[$"skill.{row.Skill}"]]);
            }
        }
        if (row.TradeDays > 0)
        {
            ways.Add(texts["way.Trade", Learning.StepsLeft(progress, row.TradeLoads)]);
        }
        return [.. ways];
    }
}

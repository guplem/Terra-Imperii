using Terra.Play.Cities;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.History;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Work;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Play.History;

/// <summary>Everything about the life of the city, for its page.</summary>
public static class LifeWords
{
    private const int MostReasons = 8;

    /// <summary>The most problems on one page.</summary>
    public const int MostProblems = 3;

    public static LifeSheet Of(World world, Texts texts, LifePage page, LifeTime time)
    {
        if (page == LifePage.Statistics)
        {
            return new(0, world.Now, [], [], [], "", "", [], [], null, false) { Statistics = StatisticWords.Of(world, texts) };
        }
        var past = new Past(world, time);
        var (title, rows) = page switch
        {
            LifePage.Work => (texts["life.workplaces"], Workplaces(world, texts)),
            LifePage.Mood => (texts["life.reasons"], Reasons(world, texts, past)),
            _ => ("", []),
        };
        var problems = Problems(world, texts, page);
        return new(
            past.First.At, past.Now.At, LifeCharts.Of(world, texts, page, past), past.Axis(texts), Marks(world, texts, past),
            past.IsLate ? texts["life.begins-here"] : "", title, rows, problems,
            page == LifePage.People ? Growth(world, texts) : null, problems.Count == 0 && GrowthWords.IsWell(world))
        {
            Now = NowOf(world, texts, page, problems),
        };
    }

    // The first problem in few words. A click on it does the same as a click on its line.
    private static PageNow NowOf(World world, Texts texts, LifePage page, IReadOnlyList<LifeRow> problems) =>
        problems is [{ Brief.Length: > 0 } worst, ..] ? new(worst.Brief, worst.Level, worst.Text)
        : page == LifePage.People && GrowthWords.StandsStill(world) ? new(texts[$"short.{NoticeKind.NoFamilies}"], Level.Low, GrowthWords.Outlook(world, texts, GrowthWords.Families(world, texts)) ?? texts["growth.stands"])
        : new("");

    /// <summary>The problems that belong to the page, the most serious first. They are the same as at the side of the screen.</summary>
    public static IReadOnlyList<LifeRow> Problems(World world, Texts texts, LifePage page)
    {
        var rows = NoticeList.Order(CityWords.Each(world, texts)).OrderByDescending(notice => notice.Severity)
            .Where(notice => Pages(world, notice).Contains(page)).DistinctBy(notice => notice.Text).Take(MostProblems)
            .Select(notice => new LifeRow(notice.Text, "", LevelOf(notice.Severity), notice, []) { Brief = notice.Line }).ToArray();
        var idle = page == LifePage.Work ? CityWords.Idle(world) : [];
        if (rows.Length + idle.Count == 0 && page != LifePage.People && GrowthWords.StandsStill(world))
        {
            // The page of the people shows each condition. The others only say that the city waits for something.
            var families = GrowthWords.Families(world, texts);
            var missing = families.FirstOrDefault(line => !line.IsMet);
            return [new(missing is null ? GrowthWords.Outlook(world, texts, families)! : texts["life.stands", missing.Text], "", Level.Low, missing is { People.Count: 0 } ? missing.Help : null, missing?.People ?? [])];
        }
        return [.. rows, .. idle.Count == 0 ? [] : (LifeRow[])[new(texts["life.idle", idle.Count], "", Level.Good, null, idle) { Brief = texts["brief.life.idle", idle.Count] }]];
    }

    private static GrowthSheet Growth(World world, Texts texts)
    {
        var families = GrowthWords.Families(world, texts);
        return new([.. families.Select(Row)], [.. GrowthWords.Births(world, texts).Select(Row)], GrowthWords.Outlook(world, texts, families) ?? texts["growth.stands"]);

        static LifeRow Row(GrowthLine line) =>
            new(line.Text, "", line.IsMet || line.Help is null ? Level.Good : Level.Low, line.People.Count > 0 ? null : line.Help, line.People, IsDone: line.IsMet) { Part = line.Part, Meter = line.Meter };
    }

    // A remark about a building is about its work, and the work of some of them is the food or the wood.
    private static LifePage[] Pages(World world, Notice notice) => notice.IsRemark
        ? world.TryGet<Building>(new(notice.Target), out var building) && !world.Has<Site>(new(notice.Target))
            && (building.Role is Role.Wood or Role.Store || Culture.PeopleOf(world).FoodChain.Contains(building.Role))
                ? [LifePage.Work, LifePage.Food] : [LifePage.Work]
        : Enum.TryParse<NoticeKind>(notice.Key.Split('.')[^1], out var kind) ? kind switch
        {
            NoticeKind.LittleFood or NoticeKind.StoreFar or NoticeKind.StoreRunsOut or NoticeKind.DiedOfHunger => [LifePage.Food, LifePage.People, LifePage.Mood],
            NoticeKind.LittleFuel or NoticeKind.NoTrees or NoticeKind.FewTrees => [LifePage.Food],
            NoticeKind.Freezing or NoticeKind.DiedOfCold => [LifePage.Food, LifePage.People, LifePage.Mood],
            NoticeKind.Thirsty or NoticeKind.DiedOfThirst or NoticeKind.DiedInCombat or NoticeKind.FamilyLeft or NoticeKind.NoHome or NoticeKind.Unhappy or NoticeKind.NoPay => [LifePage.People, LifePage.Mood],
            NoticeKind.WaterFar => [LifePage.Mood],
            NoticeKind.HomesFull or NoticeKind.NoFamilies => [LifePage.People],
            _ => [],
        }
        : [];

    private static Level LevelOf(Severity severity) => severity switch { Severity.Danger => Level.Bad, Severity.Warning => Level.Low, _ => Level.Good };

    // One line for each type of workplace. A click selects the buildings, and their panel shows the people.
    private static LifeRow[] Workplaces(World world, Texts texts) =>
    [
        .. world.Ours<Building>().Where(item => Sim.Money.Shops.Jobs(world, item.Entity) > 0 && Storage.IsReady(world, item.Entity)).GroupBy(item => (item.Component.Type, item.Component.Builders)).OrderBy(group => group.Key).Select(group =>
        {
            var workers = group.Sum(item => HireSystem.Workers(world, item.Entity).Count);
            var places = group.Sum(item => HireSystem.Workers(world, item.Entity).Count + ImportanceWords.OpenJobs(world, item.Entity) is var wanted && item.Component.Role == Role.Store ? wanted : Sim.Money.Shops.Jobs(world, item.Entity));
            return new LifeRow(
                Many(texts, BuildingWords.Name(world, texts, group.Key.Type, group.Key.Builders), group.Count()),
                $"{workers}/{places}", group.All(item => ImportanceWords.LacksPeople(world, item.Entity)) ? Level.Bad
                    : group.Any(item => ImportanceWords.OpenJobs(world, item.Entity) > 0) ? Level.Low : Level.Good, null,
                [.. group.Select(item => item.Entity.Id)], group.Key.Type)
            {
                Meter = new(workers, places, IsShort: group.Any(item => ImportanceWords.OpenJobs(world, item.Entity) > 0)),
            };
        }),
    ];

    // The strongest ones, and first the bad ones, because there the player can help.
    private static LifeRow[] Reasons(World world, Texts texts, Past past)
    {
        var people = HistorySystem.Moods(world);
        return
        [
            .. past.Now.Reasons.Items.OrderByDescending(reason => Math.Abs(reason.Value)).ThenBy(reason => reason.Value).Take(MostReasons).OrderBy(reason => reason.Value > 0).Select(reason =>
            {
                int[] feel = [.. people.Where(item => item.Component.Reasons.Items.Any(own => own.Cause == reason.Cause)).Select(item => item.Entity.Id)];
                return new LifeRow($"{texts[reason.Key]}: {texts["life.people-count", feel.Length]}", Signed(texts, LifeSentences.Points(past.Now, reason.Cause)), reason.Value < 0 ? Level.Bad : Level.Good, null, feel) { Brief = texts[reason.Key] };
            }),
        ];
    }

    // Tenths, such as "+4.5". A small part of the people still counts.
    private static string Signed(Texts texts, int tenths) =>
        $"{(tenths < 0 ? "−" : "+")}{Math.Abs(tenths) / 10}{(Math.Abs(tenths) >= 100 ? "" : $"{texts["decimal"]}{Math.Abs(tenths) % 10}")}";

    private static EventMark[] Marks(World world, Texts texts, Past past) =>
    [
        .. (CityHistory.Of(world)?.Marks.Items ?? []).Where(mark => mark.Until >= past.First.At).Select(mark => new EventMark(
            mark.Kind, Math.Max(mark.At, past.First.At), mark.Until,
            $"{CityWords.Date(texts, mark.At)}: {(mark.Kind == MarkKind.Built ? Building(world, texts, mark) : mark.Kind == MarkKind.Stage ? texts[$"life.mark.Stage.{Culture.PeopleOf(world).Stages[mark.Count].Name}"] : texts[$"life.mark.{mark.Kind}", mark.Count])}")),
    ];

    private static string Building(World world, Texts texts, Mark mark) =>
        texts["life.mark.Built", Many(texts, BuildingWords.Name(world, texts, mark.Type, mark.Builders ?? Culture.Of(world)), mark.Count)];

    private static string Many(Texts texts, string name, int count) => count == 1 ? name : texts["life.many", name, count];
}

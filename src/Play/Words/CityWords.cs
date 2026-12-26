using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.Stories;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>A calm warning. A click on it goes to the thing.</summary>
/// <param name="Text">The words.</param>
/// <param name="Target">The thing that needs help.</param>
/// <param name="Build">The building that would help, or null.</param>
/// <param name="Severity">A danger looks different from a remark.</param>
/// <param name="At">The place for the camera, or null for the place of the target.</param>
/// <param name="Key">The same key means the same problem, also when the numbers in the text change.</param>
public sealed record Notice(
    string Text, int Target, BuildingType? Build = null, Severity Severity = Severity.Info, Position? At = null, string Key = "")
{
    /// <summary>At most five words for the line on the screen. The text is in its tip.</summary>
    public string Line { get; init; } = "";

    /// <summary>It happened, and it needs nothing from the player.</summary>
    public bool IsNews { get; init; }

    /// <summary>The number of the neighbor that it is about, or null.</summary>
    public int? City { get; init; }

    /// <summary>How many people or things it speaks of.</summary>
    public int Count { get; init; } = 1;
}

/// <summary>
/// The notices of the screen. A remark waits a moment, because many of them solve themselves: a new workplace gets its
/// people one second after it is ready.
/// </summary>
public sealed class NoticeList
{
    private const int Patience = 3 * World.TicksPerSecond;

    private Dictionary<string, long> _since = [];

    public IReadOnlyList<Notice> Update(World world, Texts texts)
    {
        var all = CityWords.AllNotices(world, texts);
        _since = all.Where(IsRemark).ToDictionary(notice => notice.Text, notice => _since.GetValueOrDefault(notice.Text, world.Now));
        return [.. all.Where(notice => !IsRemark(notice) || world.Now - _since[notice.Text] >= Patience)];
    }

    private static bool IsRemark(Notice notice) => notice.Key.Length == 0;
}

/// <summary>The city in numbers and words.</summary>
public static class CityWords
{
    private const int SiteWaits = 90 * World.TicksPerSecond;

    /// <summary>More lines than this are a wall of text and not a calm message.</summary>
    public const int MostNotices = 3;

    public static readonly IReadOnlyList<string> Seasons = ["spring", "summer", "autumn", "winter"];

    /// <summary>Such as "Spring, year 1".</summary>
    public static string Date(Texts texts, long now) =>
        texts["date", texts[$"season.{Seasons[(int)(now / Calendar.TicksPerDay % Calendar.DaysPerYear)]}"], (now / Calendar.TicksPerYear) + 1];

    /// <summary>The part of the season that is over, from 0 to 1.</summary>
    public static float SeasonShare(long now) => now % Calendar.TicksPerDay / (float)Calendar.TicksPerDay;

    /// <summary>The adults with no workplace. They carry and build.</summary>
    public static IReadOnlyList<int> Free(World world) => [.. Everybody(world).Where(id => Idleness.IsFree(world, new(id)))];

    /// <summary>The adults who do nothing useful at this moment.</summary>
    public static IReadOnlyList<int> Idle(World world) =>
        [.. Everybody(world).Where(id => Idleness.IsIdle(world, new(id)))];

    /// <summary>Hundredths of a day in words, such as "3.4". Above ten days, the part of a day does not matter.</summary>
    public static string Days(Texts texts, int hundredths) =>
        hundredths >= 1_000 ? $"{hundredths / 100}" : $"{hundredths / 100}{texts["decimal"]}{hundredths / 10 % 10}";

    /// <summary>
    /// How long something lasts, for one look: "7 days", and "14 hours" when it is less than a day. It never says more
    /// than there is. The tip has the exact number.
    /// </summary>
    public static string WholeDays(Texts texts, int hundredths) =>
        hundredths >= 200 ? texts["top.days", hundredths / 100]
        : hundredths >= 100 ? texts["top.day"]
        : hundredths * 24 / 100 == 1 ? texts["top.hour"]
        : texts["top.hours", hundredths * 24 / 100];

    /// <summary>What the player should know, the most important first. It is never more than three lines.</summary>
    public static IReadOnlyList<Notice> Notices(World world, Texts texts) => [.. AllNotices(world, texts).Take(MostNotices)];

    /// <summary>Everything, the most serious first. Of two equal ones, a problem comes before the news.</summary>
    public static IReadOnlyList<Notice> AllNotices(World world, Texts texts)
    {
        Notice[] news = [.. RuleNotices.News(world, texts)];
        return Order(
        [
            .. RuleNotices.Problems(world, texts).Concat(Visitors(world, texts)).Concat(Remarks(world, texts))
                .Concat(news).Concat(StoryNews.Of(world, texts, news))
                .DistinctBy(notice => notice.Text),
        ]);
    }

    /// <summary>The most serious first. A messenger waits for an answer, so only a danger comes before that.</summary>
    public static IReadOnlyList<Notice> Order(IReadOnlyList<Notice> notices) =>
        [.. notices.OrderByDescending(notice => notice.Severity == Severity.Danger ? 3 : notice.Key == "notice.MessengerWaits" ? 2 : notice.Severity == Severity.Warning ? 1 : 0)];

    // The rules look for a messenger only from time to time. So the calm word before that comes from here, and the first
    // seconds at the store too.
    private static IEnumerable<Notice> Visitors(World world, Texts texts)
    {
        var coming = MessengerWords.Coming(world)
            .Select(person => new Notice(texts["notice.messenger-comes", NeighborNews.CityOf(world, texts, person)], person, Key: "notice.messenger-comes") { IsNews = true });
        if (GrowthWords.Speaker(world) is { } speaker)
        {
            coming = coming.Append(new(texts["notice.traveller", MessengerWords.Quote(GrowthWords.Says(world, texts, speaker))], speaker, Key: "notice.traveller") { Line = texts["short.traveller"] });
        }
        return MessengerWords.Waiting(world) is { } waiting && RuleNotices.Find(world, NoticeKind.MessengerWaits) is null
            ? coming.Append(new(texts["notice.messenger-waits", world.CityName(waiting)], waiting, Key: "notice.MessengerWaits") { Line = texts["short.MessengerWaits", 1] })
            : coming;
    }

    // What a building waits for. Nobody suffers from it.
    private static List<Notice> Remarks(World world, Texts texts)
    {
        List<Notice> notices = [];
        Amounts? there = null;
        foreach (var (entity, site) in world.Ours<Site>())
        {
            var building = world.Get<Building>(entity);
            var type = building.Type;
            if (BuildingKinds.IsOpen(type) || world.Now - site.Since < SiteWaits || Construction.CanBuild(world, entity) || !Construction.IsClear(world, entity))
            {
                continue;
            }
            var lacks = SiteWords.Lacks(world, entity, there ??= SiteWords.There(world));
            foreach (var good in GoodKinds.All.Where(good => lacks[good] > 0).Take(1))
            {
                var help = Maker(world, good) is { } maker && Culture.PeopleOf(world).Builds(maker) && !world.Ours<Building>().Any(item => item.Component.Role == BuildingKinds.RoleOf(maker)) ? maker : (BuildingType?)null;

                // The camp needs wood itself, so without a first tree nothing goes on.
                var isStuck = building.Role == Role.Wood && good == Good.Wood && help is null
                    && !world.Ours<Building>().Any(item => item.Component.Role == Role.Wood && Storage.IsReady(world, item.Entity));
                notices.Add(new(
                    texts[isStuck ? "notice.needs.Tree" : good == Good.Straw ? "notice.needs.Straw" : help is null ? "notice.site-waits" : $"notice.needs.{help}", BuildingWords.Name(world, texts, building), texts[$"good.{good}"]], entity.Id, help)
                {
                    Line = texts["short.site-waits", BuildingWords.Name(world, texts, building), texts[$"good.{good}"]],
                });
            }
        }
        foreach (var (entity, building) in world.Ours<Building>())
        {
            if (EffortWords.LacksPeople(world, entity))
            {
                notices.Add(new(texts["notice.no-workers", BuildingWords.Name(world, texts, building)], entity.Id) { Line = texts["short.no-workers", BuildingWords.Name(world, texts, building)] });
            }
            else if (Storage.IsStore(world, entity))
            {
                // Another store can still have room, and enough logs need no more shelves.
                foreach (var good in GoodKinds.All.Where(good => GoodKinds.Of(good).Stored && Storage.Held(world, entity, good) >= Storage.Capacity(world, entity, good) && NeedsRoom(world, good)).Take(1))
                {
                    notices.Add(new(texts["notice.store-full", texts[$"good.{good}"]], entity.Id) { Line = texts["short.store-full", texts[$"good.{good}"]] });
                }
            }
        }
        return notices;
    }

    private static bool NeedsRoom(World world, Good good) =>
        !world.Ours<Building>().Any(item => Storage.IsStore(world, item.Entity) && Storage.Room(world, item.Entity, good) > 0)
        && (Maker(world, good) is not { } maker || EffortWords.Enough(world, maker) is null);

    // Where the material for a site comes from.
    private static BuildingType? Maker(World world, Good good) => good switch
    {
        Good.Stone => Culture.PeopleOf(world).First(Role.Stone),
        Good.Clay => Culture.PeopleOf(world).First(Role.Clay),
        Good.Wood => Culture.PeopleOf(world).First(Role.Wood),
        _ => null,
    };

    private static IEnumerable<int> Everybody(World world) => world.Ours<Citizen>().Select(item => item.Entity.Id);
}

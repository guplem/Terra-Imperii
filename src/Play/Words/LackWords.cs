using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>A sign over a place: the good that it lacks, and why, for the tip.</summary>
public sealed record LackSign(int Place, Good Good, Position At, string Tip, bool IsSite);

/// <summary>The signs and the notices of places that stand still for want of a good.</summary>
public static class LackWords
{
    private const int City = Ownership.FirstCity;

    // A short lack solves itself, so a sign waits a quarter of a day.
    private const int SignWait = Calendar.TicksPerDay / 4;

    // While somebody makes the good, the notice waits a whole day.
    private const int LongWait = Calendar.TicksPerDay;
    private const int ShortWait = 90 * World.TicksPerSecond;

    // Places so near that one sign says it for all of them, in millimetres.
    private const int Near = 24_000;

    /// <summary>What waits now, the oldest first.</summary>
    public static IReadOnlyList<Lack> Now(World world, long? start = null) => LackWatch.Of(world).Look(world, City, Sites(world), start);

    private static IEnumerable<(Entity, Good)> Sites(World world)
    {
        Amounts? there = null;
        foreach (var (entity, _) in world.Ours<Site>())
        {
            if (BuildingKinds.IsOpen(world.Get<Building>(entity).Type) || Construction.CanBuild(world, entity) || !Construction.IsClear(world, entity))
            {
                continue;
            }
            var lacks = SiteWords.Lacks(world, entity, there ??= SiteWords.There(world));
            var comes = SiteWords.Comes(world, entity);
            if (GoodKinds.All.FirstOrDefault(good => lacks[good] > 0 && comes[good] == 0) is var first and not Good.None)
            {
                yield return (entity, first);
            }
        }
    }

    /// <summary>All signs of now, the worst first. The screen shows only a few of them. At night nobody works, so there is none.</summary>
    public static IReadOnlyList<LackSign> Signs(World world, Texts texts)
    {
        // The watch must look at night too, so a lack does not begin again each morning.
        var all = Now(world);
        if (Clock.IsNight(world.Now))
        {
            return [];
        }
        Amounts? there = null;
        List<LackSign> signs = [];
        foreach (var lack in all.Where(lack => world.Now - lack.Since >= SignWait).OrderBy(lack => Rank(world, lack)))
        {
            var at = world.Get<Building>(new(lack.Place)).Middle;
            if (signs.Any(sign => sign.Good == lack.Good && Math.Abs(sign.At.X - at.X) + Math.Abs(sign.At.Z - at.Z) <= Near))
            {
                continue;
            }
            var isNone = lack.IsSite || (there ??= SiteWords.There(world))[lack.Good] == 0;
            signs.Add(new(lack.Place, lack.Good, at, texts[isNone ? "lack.none" : "lack.waiting", texts[$"good.{lack.Good}"]], lack.IsSite));
        }
        return signs;
    }

    // Without food people die first, and then without wood.
    private static int Rank(World world, Lack lack) =>
        lack.Good == Good.Wood ? 1 : Supply.MakesFood(world, City, world.Get<Building>(new(lack.Place)).Type) ? 0 : 2;

    /// <summary>One row for each good that the city itself lacks, and not one for each place.</summary>
    public static IEnumerable<Notice> Notices(World world, Texts texts)
    {
        var all = Now(world);
        if (all.Count == 0)
        {
            yield break;
        }
        var there = SiteWords.There(world);
        var stopped = all.Select(lack => lack.Place).ToHashSet();
        var manned = world.Ours<Job>().Select(item => item.Component.Workplace).ToHashSet();
        var makers = world.Ours<Building>()
            .Where(item => Storage.IsReady(world, item.Entity) && !stopped.Contains(item.Entity.Id)
                && (item.Component.Role == Role.Farm || manned.Contains(item.Entity.Id)))
            .Select(item => item.Component.Kind).ToArray();
        var told = all.Where(lack => (lack.IsSite || there[lack.Good] == 0)
            && world.Now - lack.Since >= (makers.Any(kind => kind.Makes(lack.Good)) && !lack.IsSite ? LongWait : ShortWait));
        foreach (var group in told.GroupBy(lack => lack.Good))
        {
            yield return Row(world, texts, group.First(), group.Count());
        }
    }

    private static Notice Row(World world, Texts texts, Lack first, int count)
    {
        var entity = new Entity(first.Place);
        var building = world.Get<Building>(entity);
        var good = first.Good;
        var (name, goods) = (BuildingWords.Name(world, texts, building), texts[$"good.{good}"]);
        var help = SiteWords.Maker(world, good) is { } maker && !SiteWords.HasMaker(world, maker) ? maker : (BuildingType?)null;

        // The camp needs wood itself, so without a first tree nothing goes on.
        var isStuck = first.IsSite && building.Role == Role.Wood && good == Good.Wood && help is null
            && !world.Ours<Building>().Any(item => item.Component.Role == Role.Wood && Storage.IsReady(world, item.Entity));
        var key = isStuck ? "notice.needs.Tree" : good == Good.Straw ? "notice.needs.Straw" : help is not null ? $"notice.needs.{help}"
            : first.IsSite ? "notice.site-waits" : "notice.lack-place";
        // Our own work is the better way out. When nothing is missing for it, a neighbor can help at once.
        var ask = help is null && !isStuck ? GoodAsk.For(world, texts, good) : null;
        var text = texts[key, name, goods];
        text = ask is null ? text : $"{text}. {ask.Help}";
        return new(count == 1 ? text : $"{text}. {texts[count == 2 ? "notice.lack-more.one" : "notice.lack-more", count - 1]}", first.Place, help, Key: "notice.site-waits")
        {
            Id = $"lack:{good}",
            IsRemark = true,
            Way = ask,
            Line = count == 1 ? texts["short.site-waits", name, goods] : texts["short.lack-many", goods, count],
        };
    }
}

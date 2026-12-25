using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Notices;

namespace Terra.Play.Goods;

/// <summary>One good in the list of a group.</summary>
/// <param name="Good">The good.</param>
/// <param name="Name">Its name, with a capital letter.</param>
/// <param name="Amount">What the city has.</param>
/// <param name="Came">What the city made or got in the last day.</param>
/// <param name="Went">What it used or gave away in the last day.</param>
/// <param name="Why">Why it is short, or nothing when there is enough.</param>
public sealed record BarLine(Good Good, string Name, int Amount, int Came, int Went, string Why)
{
    public bool IsShort => Why.Length > 0;
}

/// <summary>
/// What the top bar tells about the goods of the city. It remembers what the city once had, so a good that is gone stays
/// in its list.
/// </summary>
public sealed class GoodsSheet
{
    private const int Day = Calendar.TicksPerDay;

    private readonly bool[] _known = new bool[GoodKinds.Count];
    private readonly bool[] _isShort = new bool[GoodKinds.Count];
    private readonly int[] _lacks = new int[GoodKinds.Count];
    private Holding[] _held = new Holding[GoodKinds.Count];
    private int _missingLogs;
    private int _missingClothes;

    /// <summary>Looks at the city of now.</summary>
    public void Look(World world)
    {
        _held = CityGoods.Count(world);
        Array.Clear(_lacks);
        foreach (var (place, _) in world.Ours<Site>())
        {
            foreach (var good in GoodKinds.All)
            {
                _lacks[(int)good] += Math.Max(0, Storage.Room(world, place, good));
            }
        }
        _missingLogs = RuleNotices.MissingLogs(world)?.Count ?? 0;

        // In the first year it is only a remark, and no lack.
        _missingClothes = RuleNotices.Find(world, NoticeKind.FewClothes) is { Severity: > Severity.Info } notice ? notice.Count : 0;
        if (_lacks.Any(lack => lack > 0))
        {
            // The same count as in the panel of a site: the wood of the homes goes to no wall.
            var there = SiteWords.There(world);
            foreach (var good in GoodKinds.All)
            {
                _lacks[(int)good] -= there[good];
            }
        }
        var log = GoodsLog.Of(world);
        var (year, ticks) = Before(world, Calendar.TicksPerYear);
        foreach (var good in GoodKinds.All)
        {
            var i = (int)good;
            _known[i] |= _held[i].Total > 0 || log.Made[good] + log.Got[good] + log.Used[good] > 0;
            _isShort[i] = _lacks[i] > 0 || (good == Good.Wood && _missingLogs > 0) || (good == Good.Clothes && _missingClothes > 0) || EndsSoon(world, good, log.Used[good] - year.Used[good], ticks);

            // The list must have each good that the bar warns about, also one that the city never had.
            _known[i] |= _isShort[i];
        }
    }

    /// <summary>The city has some of it, or it had some.</summary>
    public bool Knows(Good good) => _known[(int)good];

    public Holding Of(Good good) => _held[(int)good];

    public bool IsShort(Good good) => _isShort[(int)good];

    /// <summary>The first good of the group that is short, or none.</summary>
    public Good ShortIn(BarGroup group) => BarGroups.GoodsOf(group).FirstOrDefault(IsShort);

    /// <summary>
    /// The number of the sign. It is null when the goods are not alike: nobody can add wool to flour. The food has its days
    /// in place of it. Clothes are no tools, and a shield is no weapon.
    /// </summary>
    public int? NumberOf(BarGroup group) => group is BarGroup.Food or BarGroup.Materials ? null
        : BarGroups.GoodsOf(group).Where(good => !GoodKinds.Of(good).IsWorn && !GoodKinds.IsShield(good)).Sum(good => Of(good).Total);

    /// <summary>All goods of a group that the city knows.</summary>
    public IReadOnlyList<BarLine> Lines(World world, Texts texts, BarGroup group) => [.. BarGroups.GoodsOf(group).Where(Knows).Select(good => Line(world, texts, good))];

    public BarLine Line(World world, Texts texts, Good good)
    {
        var (log, (before, ticks)) = (GoodsLog.Of(world), Before(world, Day));

        // The samples are some hours apart, so the time can be a little longer than a day.
        int InOneDay(int amount) => (int)Math.Round(amount * (double)Day / ticks);
        var name = texts[$"good.{good}"];
        return new(
            good, char.ToUpperInvariant(name[0]) + name[1..], Of(good).Total,
            InOneDay(log.Made[good] + log.Got[good] - before.Made[good] - before.Got[good]),
            InOneDay(log.Used[good] + log.Given[good] - before.Used[good] - before.Given[good]),
            Why(world, texts, good));
    }

    private string Why(World world, Texts texts, Good good)
    {
        if (!IsShort(good))
        {
            return "";
        }
        if (_lacks[(int)good] is var lacks and > 0)
        {
            return texts["site.good.lacks", texts[$"units.{good}", lacks]];
        }
        if (good == Good.Clothes)
        {
            return texts["notice.FewClothes", _missingClothes];
        }
        if (good == Good.Wood)
        {
            return texts["goods.short.winter", texts["units.Wood", _missingLogs]];
        }
        if (Of(good).Total == 0)
        {
            return texts["goods.short.gone"];
        }
        var (before, ticks) = Before(world, Calendar.TicksPerYear);
        return texts["goods.short.eaten", texts[$"units.{good}", (int)Math.Max(1, (GoodsLog.Of(world).Used[good] - before.Used[good]) * (long)Day / ticks)]];
    }

    // Food that is ready to eat, and that is gone in less than half a day. It stays short until there is a little more, so
    // the sign does not go on and off with each loaf. A gift that ends is no lack: the city must have a place that makes it.
    private bool EndsSoon(World world, Good good, int used, long ticks) => GoodKinds.Of(good).Home == HomeUse.EachDay && _known[(int)good]
        && (Of(good).Total == 0 || (long)Of(good).Total * ticks * 4 < (long)used * Day * (_isShort[(int)good] ? 3 : 2))
        && world.Ours<Building>().Any(item => (item.Component.Kind.Recipe?.Out == good || item.Component.Kind.Gathers == good) && !world.Has<Site>(item.Entity));

    // The log of a moment in the past, and how long ago it was. A young city has only its first sample.
    private static (GoodsLog Log, long Ticks) Before(World world, int ticks)
    {
        var samples = CityHistory.Of(world)?.Samples.Items ?? [];
        for (var i = samples.Count - 1; i >= 0; i--)
        {
            if (samples[i].At <= world.Now - ticks)
            {
                return (samples[i].Goods, Math.Max(Day, world.Now - samples[i].At));
            }
        }
        return samples.Count > 0 ? (samples[0].Goods, Math.Max(Day, world.Now - samples[0].At)) : (GoodsLog.Empty, Math.Max(Day, world.Now));
    }
}

using Terra.Play.Cities;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;

namespace Terra.Play.Diplomacy;

/// <summary>The relation in few words, for the page that the player sees first. <see cref="RelationWords"/> has the whole sentences.</summary>
public static class RelationBrief
{
    /// <summary>More bad reasons make the page long. All of them are behind the arrow.</summary>
    private const int MostReasons = 2;

    /// <summary>What matters most now, in at most five words. When all is quiet, there is nothing to say.</summary>
    public static PageNow Now(World world, Texts texts, int city)
    {
        var state = RelationWords.StateOf(world, city);
        var key = state == "closed" ? $"brief.relation.closed.{(Amends.IsBlocked(world, city, Ownership.FirstCity) ? "building" : "gift")}" : $"brief.relation.{state}";
        var isBad = state.StartsWith("raid.", StringComparison.Ordinal) || state is "closed" or "war";
        return new(
            texts.Has(key) ? texts[key] : "", isBad ? Level.Bad : state is "waits" or "land" or "doubt" or "trade-waits" ? Level.Low : Level.Good,
            RelationWords.Summary(world, texts, city), MessengerWords.Waiting(world, city) ?? 0);
    }

    /// <summary>The page about a neighbor whom we never saw. Their messenger can be here before we find them.</summary>
    public static PageNow Unmet(World world, Texts texts, int city) => MessengerWords.Waiting(world, city) is { } messenger
        ? new(texts["brief.relation.waits"], Level.Low, texts["summary.waits", NeighborNews.Name(world, texts, city)], messenger)
        : new(texts["brief.relation.unmet"], Level.Good, texts["page.unmet"]);

    /// <summary>What they hold against us, the strongest first.</summary>
    public static IReadOnlyList<Reason> Bad(IReadOnlyList<RelationMeter> meters) =>
    [
        .. meters.Where(meter => meter.Name == "Grievances").SelectMany(meter => meter.Reasons).Where(reason => reason.Points > 0)
            .Concat(meters.Where(meter => meter.Name == "Trust").SelectMany(meter => meter.Reasons).Where(reason => reason.Points < 0))
            .Where(reason => reason.Brief.Length > 0).DistinctBy(reason => reason.Brief).OrderByDescending(reason => Math.Abs(reason.Points)).Take(MostReasons),
    ];

    /// <summary>The bar of one part of the relation. The trust can be below zero, so its bar begins in the middle.</summary>
    public static MeterState Bar(RelationMeter meter) =>
        new(meter.Value - meter.Least, 100 - meter.Least, IsShort: meter.Level == Level.Bad || (meter.Name == "Grievances" && meter.Level == Level.Low), Words: $"{meter.Value}".Replace('-', '−'), Zero: -meter.Least);

    /// <summary>More trust and trade are good, and more anger is bad. More fear is only a fact, so it has no answer.</summary>
    public static bool? IsBetter(RelationMeter meter) => meter.Change == 0 || meter.Name == "Fear" ? null : meter.Change > 0 != (meter.Name == "Grievances");
}

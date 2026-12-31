using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Knowledge;

/// <summary>Says that nobody does the work of a number now, and why. Else a player waits for a number that stands still.</summary>
public static class WorkPause
{
    /// <summary>The places of a work, and what somebody does there. A building site has no role of its own.</summary>
    private static readonly Dictionary<Statistic, (Role[] Places, Deed Deed)> Works = new()
    {
        [Statistic.TreesCut] = ([Role.Wood], Deed.Chop),
        [Statistic.SacksHarvested] = ([Role.Farm], Deed.Harvest),
        [Statistic.WildFoodGathered] = ([Role.Gather], Deed.Gather),
        [Statistic.SacksMilled] = ([Role.Mill], Deed.Grind),
        [Statistic.LoavesBaked] = ([Role.Kitchen], Deed.Bake),
        [Statistic.WaterDrawn] = ([Role.Water], Deed.DrawWater),
        [Statistic.ClayDug] = ([Role.Clay], Deed.Dig),
        [Statistic.StonesDug] = ([Role.Stone, Role.Blocks], Deed.Dig),
        [Statistic.StonesLaid] = ([], Deed.Build),
        [Statistic.BuildingsFinished] = ([], Deed.Build),
        [Statistic.LessonsGiven] = ([Role.School], Deed.Teach),
    };

    /// <summary>Such as "Nobody cuts trees now. There is no room for more wood. When you build more, the work goes on.", or null while somebody does it.</summary>
    public static string? Of(World world, Texts texts, Statistic statistic) =>
        IsDone(world, statistic) ? null : string.Join(". ", new[] { texts[$"idle.{statistic}"], Reason(world, texts, statistic) }.OfType<string>());

    /// <summary>Why the work stands still although the city has a place for it, and what helps. Null when somebody does it, or when nothing stops it.</summary>
    public static string? Why(World world, Texts texts, Statistic statistic) => IsDone(world, statistic) ? null : Reason(world, texts, statistic);

    private static string? Reason(World world, Texts texts, Statistic statistic)
    {
        var places = Places(world, statistic).ToArray();
        if (places.Length > 0 && places.All(item => IsEmpty(world, item.Place, item.Building)))
        {
            return texts[places[0].Building.Role == Role.Wood ? "idle.trees" : "idle.dug-out"];
        }
        foreach (var (place, building) in places.Where(item => !IsEmpty(world, item.Place, item.Building)))
        {
            var good = WorkGoods.Made(world, place);
            if (WorkGoods.IsNearlyFull(world, place))
            {
                return $"{texts["idle.full", texts[$"good.{good}"]]} {Help(good)}";
            }
            if (ImportanceWords.Enough(world, building.Type) is { } plenty)
            {
                return $"{ImportanceWords.EnoughOf(world, texts, plenty, "state.enough").In(texts)}. {Help(plenty)}";
            }
        }
        return null;

        string Help(Good good) => texts[good is Good.Wood or Good.Stone or Good.Block or Good.Clay ? "idle.help.build" : "idle.help.use"];
    }

    private static IEnumerable<(Entity Place, Building Building)> Places(World world, Statistic statistic) =>
        world.Ours<Building>().Where(item => Works[statistic].Places.Contains(item.Component.Role) && Storage.IsReady(world, item.Entity)).Select(item => (item.Entity, item.Component));

    /// <summary>Somebody has this work, or does it in this moment. It must bring the number on: straw is no food, and a hut has no stone.</summary>
    private static bool IsDone(World world, Statistic statistic) => Works[statistic].Places.Length == 0
        ? world.Ours<Building>().Any(item => IsSite(world, item.Entity, statistic) && PlaceParts.Workers(world, item.Entity).Count > 0)
            || world.Ours<Doing>().Any(item => item.Component.Act is { Deed: Deed.Build } act && IsSite(world, new(act.Target), statistic))
        : world.Ours<Doing>().Any(item => Brings(world, statistic, item.Component.Act.Deed, new(item.Component.Act.Target)))
            || world.Ours<Errand>().Any(item => item.Component.Kind is ErrandKind.Chop or ErrandKind.Gather
                && Brings(world, statistic, item.Component.Kind == ErrandKind.Chop ? Deed.Chop : Deed.Gather, new(item.Component.To)))
            || Places(world, statistic).Any(item => !WorkGoods.IsNearlyFull(world, item.Place) && !IsEmpty(world, item.Place, item.Building)
                && PlaceParts.Workers(world, item.Place).Any(person => !BringsOther(world, statistic, person)));

    /// <summary>The land near it gives nothing more.</summary>
    private static bool IsEmpty(World world, Entity place, Building building) => ImportanceWords.HasNoTrees(world, place) || !Digging.HasLeft(world, building);

    // A road and a bridge grow cell by cell, so they do not count.
    private static bool IsSite(World world, Entity place, Statistic statistic) => world.Has<Site>(place) && world.TryGet<Building>(place, out var building) && !building.Kind.Open
        && (statistic != Statistic.StonesLaid || StatisticKinds.StonesIn(building.Kind.Cost) > 0);

    private static bool Brings(World world, Statistic statistic, Deed deed, Entity target) => deed switch
    {
        Deed.Gather => world.TryGet<Wild>(target, out var wild) && StatisticKinds.Counts(statistic, deed, wild.Kind.Good),
        Deed.Dig => world.TryGet<Building>(target, out var pit) && Works[statistic].Places.Contains(pit.Role),
        _ => deed == Works[statistic].Deed,
    };

    // Gatherers bring what the city needs most, and that can be straw.
    private static bool BringsOther(World world, Statistic statistic, Entity person) => statistic == Statistic.WildFoodGathered && world.TryGet<Errand>(person, out var errand)
        && (errand.Kind == ErrandKind.Gather ? !Brings(world, statistic, Deed.Gather, new(errand.To)) : errand.Good != Good.None && !StatisticKinds.Counts(statistic, Deed.Gather, errand.Good));
}

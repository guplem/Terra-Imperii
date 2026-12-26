using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Sight;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// Two cities want the stone or the clay of the same zone. The neighbor speaks about it before it feels a wrong: it asks for
/// the right to dig, or for a part of what lies there.
/// </summary>
internal static class DigTalks
{
    /// <summary>The usual next question comes two years later. A hot city comes sooner.</summary>
    private const int Pause = 2 * Calendar.TicksPerYear;

    /// <summary>What the neighbor wants to ask now, or null. The subject is the zone, or the building of the other city.</summary>
    public static (Purpose Purpose, int Subject)? Choose(World world, int city, int other, Relation relation, KnownBorders borders)
    {
        if (relation.Trust <= Character.Of(world, city).LeastTrust || relation.NextDig > world.Now)
        {
            return null;
        }
        foreach (var kind in MaterialKinds.All)
        {
            if (Choose(world, city, other, kind.Good, borders) is { } wish)
            {
                return wish;
            }
        }
        return null;
    }

    /// <summary>What the two cities talk about: the subject is a zone or a building that digs.</summary>
    public static Good GoodOf(World world, Journey journey) =>
        world.TryGet<Deposit>(new(journey.Subject), out var deposit) ? deposit.Good
        : world.TryGet<Building>(new(journey.Subject), out var building) && building.Kind.Digs != Good.None ? building.Kind.Digs
        : Good.Stone;

    // Each city always wants stone. Clay is for a city that already looked for a place and found none.
    private static bool Needs(World world, int city, Good good) => good == Good.Stone
        || (world.TryGet<Cities.Planning.CityPlan>(new(city), out var plan) && Culture.PeopleOf(world, city).Maker(good) is { } pit && plan.NoPlace.Contains(pit));

    private static (Purpose Purpose, int Subject)? Choose(World world, int city, int other, Good good, KnownBorders borders)
    {
        if (Newcomer(world, city, other, good) is { } building)
        {
            return (Purpose.AskToShare, building.Id);
        }
        if (!Needs(world, city, good) || DigRights.HasPlace(world, city, good))
        {
            return null;
        }
        var zones = DigRights.Around(world, city, good, borders.For(world, city));
        return zones.Any(zone => zone.IsOpen) ? null
            : zones.Where(zone => zone.Rival == other).OrderBy(zone => Digging.Apart(zone.Deposit.Heart, Ownership.Middle(world, city)))
                .Select(zone => ((Purpose, int)?)(Purpose.AskToDig, zone.Entity.Id)).FirstOrDefault();
    }

    /// <summary>The own city hears the answer.</summary>
    public static void Home(World world, int city, Journey journey, bool hasGoods, Action<RelationCause, int> trust)
    {
        Relations.Change(world, city, journey.Host, relation => relation with { NextDig = world.Now + Character.Of(world, city).Delay(Pause) });
        switch (journey.Answer)
        {
            case Choice.Accept when world.TryGet<Deposit>(new(journey.Subject), out var deposit):
                DigRights.Grant(world, city, deposit.Zone);
                trust(RelationCause.Helped, 14);
                break;
            case Choice.GiveGift when hasGoods:
                trust(RelationCause.Helped, 10);
                break;
            case Choice.TakeAway:
                trust(RelationCause.LandReturned, 12);
                break;
            case Choice.Refuse:
                trust(RelationCause.RefusedHelp, -8);
                break;
        }
    }

    // The newest building of the other city in a zone where the city dug first. With much left, there is enough for
    // both. A city that dug there before is no newcomer, also with a second building.
    private static KnownBuilding? Newcomer(World world, int city, int other, Good good)
    {
        if (Digging.IsEndless(world))
        {
            return null;
        }
        int? ZoneOf(Building place) => place.Kind.Digs == good && Digging.Under(world, place) is (_, { Left: > 0 } deposit) && deposit.Left * 2L <= deposit.Whole ? deposit.Zone : null;
        var own = Ownership.All<Building>(world, city).Select(item => (Zone: ZoneOf(item.Component), Age: Territory.Age(world, item.Entity)))
            .Where(item => item.Zone != null).ToArray();
        return Outlook.Buildings(world, city, other).Where(theirs => ZoneOf(theirs.Building) != null).GroupBy(theirs => ZoneOf(theirs.Building))
            .Where(zone => own.Any(item => item.Zone == zone.Key) && zone.Min(theirs => theirs.First) > own.Where(item => item.Zone == zone.Key).Min(item => item.Age))
            .SelectMany(zone => zone).Where(theirs => Outlook.IsLeaving(world, city, theirs) != true).MaxBy(theirs => theirs.First);
    }
}

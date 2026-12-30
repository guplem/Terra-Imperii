using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>A part of the land around a city. Each city counts its grievances for each zone.</summary>
public enum Zone : byte
{
    Center,
    North,
    NorthEast,
    East,
    SouthEast,
    South,
    SouthWest,
    West,
    NorthWest,
}

public enum GrievanceCause : byte
{
    /// <summary>A building of the other city stands on the land.</summary>
    Building,

    /// <summary>The other city cut trees on the land.</summary>
    Trees,

    /// <summary>The other city struck or killed people without a war.</summary>
    Violence,

    /// <summary>The other city broke a deal.</summary>
    BrokenDeal,
}

/// <summary>How far the talks about one grievance are.</summary>
public enum Talks : byte
{
    None,
    Refused,
    Apologized,

    /// <summary>The other city said that it takes the building away.</summary>
    Promised,

    /// <summary>The last warning did not help.</summary>
    Failed,

    /// <summary>The other city paid, so the building can stay.</summary>
    Settled,
}

/// <summary>A wrong that a city does not forget. It is the component of its own entity.</summary>
/// <param name="Victim">The city that suffers it.</param>
/// <param name="Offender">The city that did it.</param>
/// <param name="Cause">The kind of wrong.</param>
/// <param name="Zone">The part of the land of the victim.</param>
/// <param name="Place">The building, or 0.</param>
/// <param name="At">A place for the camera.</param>
/// <param name="Points">How bad it is, from 1 to 100.</param>
/// <param name="Talks">What the two cities said about it.</param>
/// <param name="Since">The tick of the last word about it.</param>
/// <param name="IsBuilt">The building was ready once. To cancel a new site costs nothing, so it earns nothing.</param>
/// <param name="Asked">How many times a messenger came about it. The patience goes down each time.</param>
public sealed record Grievance(
    int Victim, int Offender, GrievanceCause Cause, Zone Zone, int Place, Position At, int Points, Talks Talks, long Since,
    int Asked = 0, bool IsBuilt = false);

public static class Grievances
{
    private const int Center = 30_000;
    private const int MostTrees = 40;

    /// <summary>Up to so many points, the trees, the blows or the words are nothing. The city speaks only about more.</summary>
    internal const int FewTrees = 9;

    public static IReadOnlyList<(Entity Entity, Grievance Grievance)> Of(World world, int victim, int offender) =>
        [.. world.All<Grievance>().Where(item => item.Component.Victim == victim && item.Component.Offender == offender)];

    /// <summary>
    /// The building that is the wrong now, also when it replaced the first one, or null when the land is free. It is the
    /// truth, as the city of the building tells it.
    /// </summary>
    public static Entity? BuildingOf(World world, Grievance wrong)
    {
        if (wrong.Place == 0)
        {
            return null;
        }
        foreach (var (entity, building) in Ownership.All<Building>(world, wrong.Offender))
        {
            if (entity.Id == wrong.Place || (!building.Kind.Open && building.Covers(Cell.Of(wrong.At))))
            {
                return entity;
            }
        }
        return null;
    }

    /// <summary>The building still stands, for all that the victim knows. With fog, it can be wrong.</summary>
    private static bool Believes(World world, Grievance wrong) => wrong.Place != 0
        && Outlook.Buildings(world, wrong.Victim, wrong.Offender)
            .Any(item => item.Id == wrong.Place || (!item.Building.Kind.Open && item.Building.Covers(Cell.Of(wrong.At))));

    /// <summary>
    /// The victim still wants something for it. This is what it knows at this moment, and it does not wait for the next look
    /// at the land.
    /// </summary>
    public static bool IsOpen(World world, Grievance wrong) => wrong.Talks != Talks.Settled
        && (wrong.Cause == GrievanceCause.Building ? Believes(world, wrong) : wrong.Points > FewTrees);

    /// <summary>
    /// Nothing is left of what the messenger came for: the land is free, the quarry is gone, or somebody paid already. A messenger with
    /// another purpose never has a solved matter.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="journey">The messenger.</param>
    /// <param name="isAtHome">Ask what the city of the messenger knows. At our door, the messenger sees and hears the truth.</param>
    public static bool IsSolved(World world, Journey journey, bool isAtHome = false) => journey.Purpose == Purpose.AskToShare
        ? !world.Has<Building>(new(journey.Subject))
        : Journey.IsAboutLand(journey.Purpose) && !(world.TryGet<Grievance>(new(journey.Subject), out var wrong) && IsStanding(world, wrong, isAtHome));

    // Old anger about trees fades while the messenger walks or the soldiers gather. That does not end the matter in the middle of the talk.
    internal static bool IsStanding(World world, Grievance wrong, bool isAtHome) => wrong.Talks != Talks.Settled
        && (wrong.Cause != GrievanceCause.Building || (isAtHome ? Believes(world, wrong) : BuildingOf(world, wrong) != null));

    /// <summary>From 0 to 100, for the whole land or for one zone.</summary>
    public static int Total(World world, int victim, int offender, Zone? zone = null) =>
        Math.Min(100, Of(world, victim, offender).Where(item => zone == null || item.Grievance.Zone == zone).Sum(item => item.Grievance.Points));

    /// <summary>The direction from the middle of the city.</summary>
    public static Zone ZoneOf(World world, int city, Position at)
    {
        var middle = Ownership.Middle(world, city);
        long east = at.X - middle.X;
        long south = at.Z - middle.Z;
        if ((east * east) + (south * south) < (long)Center * Center)
        {
            return Zone.Center;
        }
        // Inside this slope, the place lies straight to one side.
        var isStraightAcross = Math.Abs(south) * 5 < Math.Abs(east) * 2;
        var isStraightDown = Math.Abs(east) * 5 < Math.Abs(south) * 2;
        return (isStraightAcross, isStraightDown, east > 0, south > 0) switch
        {
            (true, _, true, _) => Zone.East,
            (true, _, false, _) => Zone.West,
            (_, true, _, true) => Zone.South,
            (_, true, _, false) => Zone.North,
            (_, _, true, true) => Zone.SouthEast,
            (_, _, true, false) => Zone.NorthEast,
            (_, _, false, true) => Zone.SouthWest,
            _ => Zone.NorthWest,
        };
    }

    /// <summary>What a new building on foreign land is worth. A pit takes the stone or the clay away for ever.</summary>
    internal static int Weight(Role role) => role switch
    {
        Role.Stone or Role.Clay or Role.Blocks => 30,
        Role.Wood or Role.Farm => 25,
        Role.Water => 12,
        _ => 20,
    };

    /// <summary>Somebody of the other city felled a tree on the land. When nobody of the victim sees it, nobody complains.</summary>
    internal static void CutTree(World world, int victim, int offender, Position at)
    {
        if (Sights.Of(world, victim, at) != View.Seen)
        {
            return;
        }
        var zone = ZoneOf(world, victim, at);
        var (entity, known) = Of(world, victim, offender)
            .FirstOrDefault(item => item.Grievance.Cause == GrievanceCause.Trees && item.Grievance.Zone == zone);
        // After a payment, the next tree is a new wrong.
        var before = known is { Talks: not Talks.Settled }
            ? known
            : new Grievance(victim, offender, GrievanceCause.Trees, zone, 0, at, known?.Points ?? 0, Talks.None, world.Now);
        world.Set(known == null ? world.Create() : entity, before with { At = at, Points = Worse(before.Points, 1) });
    }

    /// <summary>These trees are enough for a complaint, together with the ones of before, when the victim sees it.</summary>
    public static bool IsTooMany(World world, int victim, int offender, IEnumerable<Position> trees) =>
        trees.GroupBy(at => ZoneOf(world, victim, at)).Any(zone => Worse(
            Of(world, victim, offender).FirstOrDefault(item => item.Grievance.Cause == GrievanceCause.Trees && item.Grievance.Zone == zone.Key).Grievance?.Points ?? 0,
            zone.Count()) > FewTrees);

    private static int Worse(int points, int trees) => Math.Min(MostTrees, points + (2 * trees));
}

using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;

namespace Terra.Play.Build;

/// <summary>
/// The orders that wait for the end of a pause, or for the other computers of a shared city. The rules do not know their
/// buildings yet, so a new plan must also look at these.
/// </summary>
public static class Waiting
{
    public static IReadOnlyList<Draft> Drafts(World world) => Drafts(world, Orders(world));

    public static IReadOnlyList<Draft> Drafts(World world, IEnumerable<Order> orders) =>
    [
        .. orders.Select(order => order switch
        {
            PlaceBuilding place => new Draft(Culture.Plan(world, new(place.Type, place.Builders), place.Column, place.Row, place.Turn) with { Slant = place.Slant }, new([]), Refusal.None, []),
            PlaceFarm farm => new Draft(Culture.Plan(world, farm.Type, farm.Column, farm.Row, farm.Turn) with { Slant = farm.Slant }, farm.Field, Refusal.None, []),
            PlaceBridge bridge => new Draft(Crossings.Plan(world, new(bridge.Type, bridge.Builders), bridge.From, bridge.Turn), new([]), Refusal.None, []),
            PlaceRoad road => new Draft(Culture.First(world, Role.Road, road.Cells[0].C, road.Cells[0].R, 0), road.Cells, Refusal.None, []),
            PlaceCanal canal => new Draft(Culture.First(world, Role.Canal, canal.Cells[0].C, canal.Cells[0].R, 0), canal.Cells, Refusal.None, []),
            _ => null,
        }).OfType<Draft>(),
    ];

    /// <summary>The buildings that the player already wants to demolish.</summary>
    public static IReadOnlySet<int> Demolitions(World world) => Demolitions(Orders(world));

    public static IReadOnlySet<int> Demolitions(IEnumerable<Order> orders) =>
        orders.OfType<Demolish>().Select(order => order.Building).ToHashSet();

    /// <summary>The same plan, but it does not fit when it needs the ground of a waiting one.</summary>
    public static Draft Among(this Draft draft, IReadOnlyList<Draft> waiting)
    {
        if (!draft.Fits || waiting.Count == 0)
        {
            return draft;
        }
        // A road and a canal can cross: the road is then a bridge.
        var (taken, doors) = (waiting.Where(other => !draft.IsLine || !other.IsLine || draft.Building.Type == other.Building.Type).SelectMany(Ground).ToHashSet(), waiting.Where(HasDoor).Select(other => other.Building.Entrance).ToHashSet());
        if (draft.Building.Role == Role.Road)
        {
            // Two roads can cross. A road can also go to a door.
            Cell[] bad = [.. draft.Bad.Union(draft.Cells.Where(taken.Contains))];
            return draft with { Bad = bad, Reason = bad.Length == draft.Cells.Count ? Refusal.SomethingInTheWay : Refusal.None };
        }
        var ground = Ground(draft).ToHashSet();
        if (draft.Building.Role == Role.Canal)
        {
            return ground.Overlaps(taken) ? draft with { Reason = Refusal.SomethingInTheWay }
                : ground.Overlaps(doors) ? draft with { Reason = Refusal.BlocksAnEntrance } : draft;
        }
        if (waiting.Any(other => HasDoor(other) && other.Building.Overlaps(draft.Building)))
        {
            return draft with { Reason = Refusal.SomethingInTheWay };
        }

        // Two slanted walls that touch both close the cells below them, so for two houses the walls decide.
        var free = waiting.Where(HasDoor).SelectMany(other => other.Building.Slant is null && draft.Building.Slant is null ? [] : other.Building.Cells()).ToHashSet();
        return ground.Except(free.Except(draft.Cells)).Any(taken.Contains) || taken.Contains(draft.Building.Entrance) && !IsRoad(waiting, draft.Building.Entrance)
            ? draft with { Reason = Refusal.SomethingInTheWay }
            : ground.Overlaps(doors) ? draft with { Reason = Refusal.BlocksAnEntrance } : draft;
    }

    private static bool HasDoor(Draft draft) => !draft.Building.Kind.Open;

    private static bool IsRoad(IReadOnlyList<Draft> waiting, Cell cell) =>
        waiting.Any(other => other.Building.Role == Role.Road && other.Cells.Contains(cell));

    private static IEnumerable<Cell> Ground(Draft draft) =>
        draft.IsLine ? draft.Cells : draft.Building.Cells().Concat(draft.Cells);

    /// <summary>The orders of our city that are in the world. The mayor of a neighbor uses the same orders.</summary>
    public static IEnumerable<Order> Orders(World world) => world.All<PendingOrder>()
        .Where(item => item.Component.City == Ownership.FirstCity).Select(item => item.Component.Order);
}

using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Farming;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Play.Build;

/// <summary>What the pointer holds before the player builds it: the place, the reason why it does not fit, and the order.</summary>
/// <param name="Building">The building, or the first cell of a road or a canal.</param>
/// <param name="Cells">The field of a farm, or the cells of a road or a canal. Else it is empty.</param>
/// <param name="Reason">None when it fits.</param>
/// <param name="Bad">The cells of a road that do not fit. The road leaves them out.</param>
public sealed record Draft(Building Building, CellList Cells, Refusal Reason, IReadOnlyList<Cell> Bad)
{
    // A field without a drag has this size, and a longer drag gives more.
    private const int UsualField = 40;
    private const int LeastField = 16;

    // The plots side by side in a field that the player draws.
    private const int Across = 7;

    /// <summary>A road or a canal: many sites of one cell, and no front.</summary>
    public bool IsLine => Building.Kind is { Open: true, Deck: null };

    public bool Fits => Reason == Refusal.None;

    /// <summary>The trees that people must cut first.</summary>
    public int Trees(World world)
    {
        var cells = Building.Cells().Concat(Cells).ToHashSet();
        return world.All<Tree>().Count(item => cells.Contains(Cell.Of(world.Get<Position>(item.Entity))));
    }

    /// <summary>The work of all of it, or null when nobody can walk there. A road asks only for its middle cell, because each cell has nearly the same way.</summary>
    public CostEstimate? Work(World world, Ways ways)
    {
        if (!IsLine)
        {
            return CostEstimates.CanReach(world, ways, Building) ? CostEstimates.Of(world, ways, Building, Cells) : null;
        }
        Cell[] good = [.. Cells.Except(Bad)];
        if (good.Length == 0)
        {
            return CostEstimate.Nothing;
        }
        var middle = Building with { Column = good[good.Length / 2].C, Row = good[good.Length / 2].R };
        return CostEstimates.CanReach(world, ways, middle) ? CostEstimates.Of(world, ways, middle, good, good.Length) : null;
    }

    /// <summary>
    /// It fits, but nobody can walk there from the first people of the city. A swimmer carries no goods, so the site would wait
    /// for ever.
    /// </summary>
    public bool HasNoWay(World world, Ways ways) => Fits && !IsLine && Building.Kind.Deck == null
        && !ways.CanReach(world, FirstPlace(world), Building.Entrance);

    private static Cell FirstPlace(World world) => Ownership.All<Citizen>(world, Ownership.FirstCity).Select(item => Cell.Of(world.Get<Position>(item.Entity))).DefaultIfEmpty(Cell.Of(world.All<Land>()[0].Component.Start)).First();

    /// <summary>The number of sites, for the price.</summary>
    public int Copies => IsLine ? Cells.Count - Bad.Count : 1;

    public Order Order => Building.Role switch
    {
        Role.Road => new PlaceRoad(Cells),
        Role.Canal => new PlaceCanal(Cells),
        _ when Building.Kind.Deck is not null => new PlaceBridge(Building.Type, Building.Entrance, Building.Turn, Building.Builders),
        Role.Farm => new PlaceFarm(Building.Column, Building.Row, Building.Turn, Cells, Building.Type, Building.Slant),
        _ => new PlaceBuilding(Building.Type, Building.Column, Building.Row, Building.Turn, Building.Builders, Building.Slant),
    };

    /// <summary>A building with its middle at the pointer.</summary>
    /// <param name="world">The world.</param>
    /// <param name="design">What the city builds.</param>
    /// <param name="spot">The place of the pointer.</param>
    /// <param name="turn">The side of the front.</param>
    /// <param name="lean">The degrees on top of this side, from 0 to 89. A road, a canal and a bridge stay on the grid.</param>
    public static Draft At(World world, Design design, Position spot, int turn, int lean = 0)
    {
        var building = Leaning(Centered(world, design, spot, turn), spot, (turn * 90) + lean);
        return building.Role switch
        {
            Role.Road => Road(world, Cell.Of(spot), Cell.Of(spot)),
            Role.Canal => Canal(world, Cell.Of(spot), Cell.Of(spot)),
            Role.Farm => WithField(world, building, Farms.Suggest(world, building, UsualField)),
            _ => new(building, new([]), Placement.Check(world, building, Ownership.FirstCity), []),
        };
    }

    /// <summary>
    /// The bridge from one bank to the other one. The builders begin on a bank that the people can reach, so the way of the
    /// drag does not matter.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="design">A building with a deck.</param>
    /// <param name="from">The start of the drag, or the cell of the pointer.</param>
    /// <param name="to">The end of the drag, or null to find the shortest bridge at the pointer.</param>
    /// <param name="ways">The ways of the people.</param>
    public static Draft Bridge(World world, Design design, Cell from, Cell? to, Ways ways)
    {
        // The number of a turn is the side of the front, and a bridge goes away from its front.
        int[] turns = to is not { } goal || goal == from ? [0, 1, 2, 3]
            : Math.Abs(goal.C - from.C) > Math.Abs(goal.R - from.R) ? [goal.C > from.C ? 1 : 3]
            : [goal.R > from.R ? 2 : 0];
        var people = FirstPlace(world);
        return turns.Select(turn => Crossings.Plan(world, design, from, turn))
            .SelectMany(plan => (Building[])[plan, plan with { Turn = (plan.Turn + 2) % 4 }])
            .Select(plan => new Draft(plan, new([]), Placement.Check(world, plan, Ownership.FirstCity), []))
            .OrderByDescending(draft => draft.Fits)
            .ThenBy(draft => draft.Reason == Refusal.NothingToCross)
            .ThenByDescending(draft => ways.CanReach(world, people, draft.Building.Entrance))
            .ThenBy(draft => draft.Building.Length)
            .First();
    }

    /// <summary>
    /// A farm at the start of the drag. Its front turns to the pointer, and its field grows that way. The four sides lean by
    /// the angle that the player chose.
    /// </summary>
    public static Draft Farm(World world, BuildingType type, Position start, Position spot, int lean = 0)
    {
        var (east, south) = (spot.X - start.X, spot.Z - start.Z);
        var turn = Math.Abs(east) > Math.Abs(south) ? (east > 0 ? 3 : 1) : south > 0 ? 0 : 2;
        var building = Leaning(Centered(world, type, start, turn), start, Toward(east, south, turn, lean));
        var goal = Cell.Of(spot);
        var length = Math.Max(Math.Abs(goal.C - building.Entrance.C), Math.Abs(goal.R - building.Entrance.R));
        var most = building.Kind.MostPlots;
        var count = Math.Clamp(length * Across, LeastField, most);
        if (length * Across > most)
        {
            // The field is as long as it can be. A line to a pointer far away would make it one plot wide.
            var door = building.Entrance;
            goal = new(door.C + ((goal.C - door.C) * most / (length * Across)), door.R + ((goal.R - door.R) * most / (length * Across)));
        }
        return WithField(world, building, Farms.Suggest(world, building, count, goal));
    }

    /// <summary>A road from one cell to another one, in small steps, so that there is no gap at a corner.</summary>
    public static Draft Road(World world, Cell from, Cell to)
    {
        var cells = Line(from, to);
        var checks = cells.Select(cell => (cell, Reason: Placement.Check(world, Culture.First(world, Role.Road, cell.C, cell.R, 0), Ownership.FirstCity))).ToArray();
        var bad = checks.Where(check => check.Reason != Refusal.None).ToArray();
        return new(
            Culture.First(world, Role.Road, from.C, from.R, 0),
            new(cells),
            bad.Length == cells.Count ? bad[0].Reason : Refusal.None,
            [.. bad.Select(check => check.cell)]);
    }

    /// <summary>
    /// A canal between the river and another place. It finds its own way along the hill and around houses. When there is
    /// none, the straight line shows the player where the problem is.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="from">One end.</param>
    /// <param name="to">The other end.</param>
    /// <param name="waiting">The plans that wait. A canal can go on from one of them.</param>
    public static Draft Canal(World world, Cell from, Cell to, IReadOnlyList<Draft>? waiting = null)
    {
        Cell[] planned = [.. (waiting ?? []).Where(draft => draft.Building.Role == Role.Canal).SelectMany(draft => draft.Cells)];
        var cells = CanalRoute.Between(world, from, to, planned) ?? new(Line(from, to));
        return new(Culture.First(world, Role.Canal, cells[0].C, cells[0].R, 0), cells, Canals.Check(world, cells, planned: planned), []);
    }

    private static List<Cell> Line(Cell from, Cell to)
    {
        List<Cell> cells = [from];
        var at = from;
        while (at != to)
        {
            // The next step is the one that stays nearest to the straight line.
            var (dc, dr) = (to.C - at.C, to.R - at.R);
            var stepC = at with { C = at.C + Math.Sign(dc) };
            var stepR = at with { R = at.R + Math.Sign(dr) };
            at = dr == 0 || (dc != 0 && OffLine(from, to, stepC) <= OffLine(from, to, stepR)) ? stepC : stepR;
            cells.Add(at);
        }
        return cells;
    }

    private static Draft WithField(World world, Building farm, CellList field)
    {
        var place = Placement.Check(world, farm, Ownership.FirstCity);
        var reason = place != Refusal.None ? place : field.Count < LeastField ? Refusal.NotFertile : Farms.Check(world, farm, field, Ownership.FirstCity);
        if (reason is Refusal.NotFertile or Refusal.FieldInParts && Farms.EndsAtTheUnknown(world, farm, field))
        {
            reason = Refusal.NotSeen;
        }
        return new(farm, field, reason, []);
    }

    private static long OffLine(Cell from, Cell to, Cell at) =>
        Math.Abs(((long)(to.C - from.C) * (at.R - from.R)) - ((long)(to.R - from.R) * (at.C - from.C)));

    // The nearest of the four leaning sides to the way of the drag.
    private static int Toward(long east, long south, int turn, int lean)
    {
        if (lean == 0)
        {
            return turn * 90;
        }
        var way = Math.Atan2(-east, south) * 180 / Math.PI;
        return Enumerable.Range(0, 4).Select(side => (side * 90) + lean).MinBy(angle => Math.Abs(Math.IEEERemainder(way - angle, 360)));
    }

    private static Building Leaning(Building building, Position spot, int degrees) =>
        degrees % 90 == 0 || building.Kind.Open ? building : building.StandAt(new(Quarter(spot.X), Quarter(spot.Z)), degrees);

    // Aslant, the grid of the cells says nothing. Small steps are enough for a hand.
    private static int Quarter(int at) => (at + 125) / 250 * 250;

    private static Building Centered(World world, Design design, Position spot, int turn)
    {
        var shape = Culture.Plan(world, design, 0, 0, turn);
        int First(int at, int cells) => (int)Math.Round((at / (double)Land.CellSize) - (cells / 2.0));
        return shape with { Column = First(spot.X, shape.Columns), Row = First(spot.Z, shape.Rows) };
    }
}

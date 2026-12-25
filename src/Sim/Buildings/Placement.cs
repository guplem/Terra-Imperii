using Terra.Sim.Civilizations;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Buildings;

/// <summary>Says if a building fits in a place. The screen asks before it gives the order, and the order asks again.</summary>
public static class Placement
{
    /// <param name="world">The world.</param>
    /// <param name="building">The planned building.</param>
    /// <param name="city">The city that builds. Its people must know how, and they must know the land.</param>
    /// <param name="instead">A building that goes away first, or nothing.</param>
    /// <param name="asKnown">A plan: a building that the city does not know stands not in the way. The order itself asks for the truth.</param>
    public static Refusal Check(World world, Building building, int city, Entity instead = default, bool asKnown = false)
    {
        var known = KnowledgeRules.Check(world, new(building.Type, building.Builders), city);
        if (known != Refusal.None)
        {
            return known;
        }
        // Before all other reasons, because each of them tells something about the land.
        if (!Vision.Of(world).IsMapKnown && building.Cells().Append(building.Entrance).Any(cell => Sights.IsUnknown(world, city, cell)))
        {
            return Refusal.NotSeen;
        }
        var land = TheLand(world);
        var kind = building.Kind;
        bool IsHidden(Entity other) => asKnown && Sights.IsHidden(world, city, other.Id);
        if (kind.Deck != null)
        {
            return Crossings.Check(world, land, building) is not Refusal.None and var problem ? problem
                : Others(world, building, instead, IsHidden, city) is not Refusal.None and var other ? other
                : Lying(world, building, asKnown ? city : null);
        }
        foreach (var cell in building.Cells())
        {
            var ground = Ground(land, cell);
            if (ground != Refusal.None)
            {
                return ground;
            }
        }
        var digs = Digging.Check(world, land, building);
        if (digs != Refusal.None)
        {
            return digs;
        }
        var (low, high) = land.HeightRange(
            building.Column * Land.CellSize,
            building.Row * Land.CellSize,
            building.Columns * Land.CellSize,
            building.Rows * Land.CellSize);
        if (high - low > kind.MostRise)
        {
            return Refusal.TooSteep;
        }
        if (land.StepCost(building.Entrance.C, building.Entrance.R) == 0)
        {
            return Refusal.NoWayIn;
        }
        var others = Others(world, building, instead, IsHidden, city);
        if (others != Refusal.None)
        {
            return others;
        }
        var things = Lying(world, building, asKnown ? city : null);
        return things != Refusal.None || kind.Open ? things : OpenGround.Check(world, land, building, instead, IsHidden);
    }

    /// <summary>The first problem of one cell with the land itself.</summary>
    internal static Refusal Ground(Land land, Cell cell)
    {
        if (cell.C < 0 || cell.R < 0 || cell.C >= land.Columns || cell.R >= land.Rows)
        {
            return Refusal.OutsideTheMap;
        }
        for (var i = 0; i < 4; i++)
        {
            var (c, r) = (cell.C + (i % 2), cell.R + (i / 2));
            var water = land.CornerWater(c, r);
            if (water != Land.NoWater && water > land.CornerHeight(c, r))
            {
                return Refusal.Water;
            }
        }
        return land.StepCost(cell.C, cell.R) == 0 ? Refusal.TooSteep : Refusal.None;
    }

    /// <summary>Goods on the ground and graves stop a building. Trees do not: people cut them. Rocks do not: the building hides them.</summary>
    internal static Refusal Things(World world, Func<Cell, bool> covers, int? planner = null)
    {
        foreach (var (entity, _) in world.All<Pile>())
        {
            if (covers(Cell.Of(world.Get<Position>(entity))) && !IsUnseenPile(world, entity, planner))
            {
                return Refusal.GoodsInTheWay;
            }
        }
        return KnownGraves(world, planner).Any(covers) ? Refusal.GraveInTheWay : Refusal.None;
    }

    // The things under the building, and a grave where people go in.
    private static Refusal Lying(World world, Building building, int? planner) =>
        Things(world, building.Covers, planner) is not Refusal.None and var thing ? thing
        : KnownGraves(world, planner).Any(Crossings.Mouths(building).Append(building.Entrance).Contains) ? Refusal.GraveInTheWay
        : Refusal.None;

    /// <summary>
    /// The places of the graves. A plan has only those that the city sees. A dead person has no place before the graveyard
    /// finds one.
    /// </summary>
    internal static IEnumerable<Cell> KnownGraves(World world, int? planner)
    {
        foreach (var (entity, _) in world.All<Grave>())
        {
            if (world.TryGet<Position>(entity, out var at) && !(planner is { } city && Sights.IsHidden(world, city, entity.Id)))
            {
                yield return Cell.Of(at);
            }
        }
    }

    /// <summary>The city that plans does not see these goods of others.</summary>
    internal static bool IsUnseenPile(World world, Entity pile, int? planner) =>
        planner is { } city && Ownership.Of(world, pile) != city && Sights.IsHidden(world, city, pile.Id);

    internal static Land TheLand(World world) => world.All<Land>()[0].Component;

    private static Refusal Others(World world, Building building, Entity instead, Func<Entity, bool> isHidden, int city)
    {
        foreach (var (entity, other) in world.All<Building>())
        {
            var problem = entity == instead ? Refusal.None : Problem(world, building, entity, other, city);
            if (problem != Refusal.None && !isHidden(entity))
            {
                return problem;
            }
        }
        return Refusal.None;
    }

    private static Refusal Problem(World world, Building building, Entity entity, Building other, int city)
    {
        // A road over a canal is a small bridge.
        if (Overlap(building, other) && !(Crossings.TakesRoad(building, other) && Ownership.Of(world, entity) == city)
            && (building.Role, other.Role) is not ((Role.Road, Role.Canal) or (Role.Canal, Role.Road)))
        {
            return Refusal.SomethingInTheWay;
        }
        // Nobody wants to wade to a door.
        if (building.Role == Role.Canal && !other.Kind.Open && building.Covers(other.Entrance))
        {
            return Refusal.BlocksAnEntrance;
        }
        if (other.Role == Role.Canal && !building.Kind.Open && other.Covers(building.Entrance))
        {
            return Refusal.NoWayIn;
        }
        if (!other.Kind.Open && !building.Kind.Open)
        {
            if (building.Covers(other.Entrance))
            {
                return Refusal.BlocksAnEntrance;
            }
            if (other.Covers(building.Entrance))
            {
                return Refusal.NoWayIn;
            }
        }
        // Houses and canals keep away from the ends of a bridge. A search for a place asks this thousands of times, so only a
        // bridge makes the list of its ends.
        if (building.Kind.Deck != null && !other.Kind.Open && building.Covers(other.Entrance))
        {
            return Refusal.BlocksAnEntrance;
        }
        if (other.Kind.Deck != null && !building.Kind.Open && other.Covers(building.Entrance))
        {
            return Refusal.NoWayIn;
        }
        if (other.Kind.Deck != null && (!building.Kind.Open || building.Role == Role.Canal) && Crossings.Mouths(other).Any(building.Covers))
        {
            return Refusal.BlocksAnEntrance;
        }
        if (building.Kind.Deck != null && (!other.Kind.Open || other.Role == Role.Canal) && Crossings.Mouths(building).Any(other.Covers))
        {
            return Refusal.NoWayIn;
        }
        return world.TryGet<Field>(entity, out var field) && field.Cells.Any(building.Covers) ? Refusal.SomethingInTheWay : Refusal.None;
    }

    internal static bool Overlap(Building a, Building b) =>
        a.Column < b.Column + b.Columns && b.Column < a.Column + a.Columns
        && a.Row < b.Row + b.Rows && b.Row < a.Row + a.Rows;
}

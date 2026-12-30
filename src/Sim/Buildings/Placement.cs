using Terra.Sim.Civilizations;
using Terra.Sim.Cities;
using Terra.Sim.Core;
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
        var needs = LandGifts.Problem(world, land, building);
        if (needs != Refusal.None)
        {
            return needs;
        }
        var (low, high) = HeightRange(land, building);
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

    /// <summary>The lowest and the highest ground below a building.</summary>
    public static (int Low, int High) HeightRange(Land land, Building building)
    {
        if (building.Slant == null)
        {
            return land.HeightRange(building.Column * Land.CellSize, building.Row * Land.CellSize, building.Columns * Land.CellSize, building.Rows * Land.CellSize);
        }
        const int step = Land.CellSize / 2;
        var (low, high, walls) = (int.MaxValue, int.MinValue, building.Walls);
        for (var aside = -walls.HalfWide; aside <= walls.HalfWide; aside += step)
        {
            for (var ahead = -walls.HalfDeep; ahead <= walls.HalfDeep; ahead += step)
            {
                var at = walls.Out(aside, ahead);
                var height = land.HeightAt(at.X, at.Z);
                (low, high) = (Math.Min(low, height), Math.Max(high, height));
            }
        }
        return (low, high);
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

    /// <summary>Goods on the ground, graves and the fire of a feast stop a building. Trees do not: people cut them. Rocks do not: the building hides them.</summary>
    internal static Refusal Things(World world, Func<Cell, bool> covers, int? planner = null)
    {
        foreach (var (entity, _) in world.All<Pile>())
        {
            if (covers(Cell.Of(world.Get<Position>(entity))) && !IsUnseenPile(world, entity, planner))
            {
                return Refusal.GoodsInTheWay;
            }
        }
        return KnownGraves(world, planner).Any(covers) ? Refusal.GraveInTheWay
            : Pastimes.StageFeast.Grounds(world).Any(cell => covers(cell) && !(planner is { } city && Sights.IsUnknown(world, city, cell))) ? Refusal.FeastInTheWay
            : Refusal.None;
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
        return ComingGround.All(world, instead).Any(item => !isHidden(item.Old) && !IsApart(building, item.Next)) ? Refusal.HouseComesHere : Refusal.None;
    }

    /// <summary>Two new buildings that can stand beside each other, with a way to both doors.</summary>
    public static bool IsApart(Building one, Building other) => !Overlap(one, other) && Doors(one, other) == Refusal.None;

    private static Refusal Problem(World world, Building building, Entity entity, Building other, int city)
    {
        // A road over a canal is a small bridge.
        if (Overlap(building, other) && !(Crossings.TakesRoad(building, other) && Ownership.Of(world, entity) == city)
            && (building.Role, other.Role) is not ((Role.Road, Role.Canal) or (Role.Canal, Role.Road)))
        {
            return Refusal.SomethingInTheWay;
        }
        return Doors(building, other) is not Refusal.None and var closed ? closed
            : world.TryGet<Field>(entity, out var field) && field.Cells.Any(building.Covers) ? Refusal.SomethingInTheWay : Refusal.None;
    }

    private static Refusal Doors(Building building, Building other)
    {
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
            if (other.Slant != null && building.Holds(Doorway.Step(other)))
            {
                return Refusal.BlocksAnEntrance;
            }
            if (building.Slant != null && other.Holds(Doorway.Step(building)))
            {
                return Refusal.NoWayIn;
            }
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
        return Refusal.None;
    }

    internal static bool Overlap(Building a, Building b) =>
        a.Slant != null || b.Slant != null ? OverlapAslant(a, b)
        : a.Column < b.Column + b.Columns && b.Column < a.Column + a.Columns
        && a.Row < b.Row + b.Rows && b.Row < a.Row + a.Rows;

    // Two houses can stand wall to wall at any angle. A road is as wide as its cells, so no wall may cut one of them.
    private static bool OverlapAslant(Building a, Building b)
    {
        var (one, other) = (a.Bounds, b.Bounds);
        if (one.Column >= other.Column + other.Columns || other.Column >= one.Column + one.Columns || one.Row >= other.Row + other.Rows || other.Row >= one.Row + one.Rows)
        {
            return false;
        }
        return a.Kind.Open || b.Kind.Open ? a.Cells().Any(b.Covers) : a.Walls.Overlaps(b.Walls);
    }
}

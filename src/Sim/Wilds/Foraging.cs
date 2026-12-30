using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Wilds;

/// <summary>Finds the next source for a person who gathers.</summary>
internal sealed class Foraging(Ways ways)
{
    /// <summary>A gatherer goes this far from the camp, in the cost of the way: 10 for each cell.</summary>
    public const int Farthest = 500;

    /// <summary>Who has room in the basket looks at the next bush of the same group, in cost of the way.</summary>
    private const int Group = 80;

    private readonly WildMap _map = new();
    private readonly KnownBorders _borders = new();

    /// <summary>The next source for the people of a camp: of the good that the city lacks most, and near the camp and the person.</summary>
    public Entity? ForCamp(World world, Entity person, Entity camp, IReadOnlyList<Good> wanted, Func<int, bool> isTaken)
    {
        var door = world.Get<Building>(camp).Entrance;
        var here = Cell.Of(world.Get<Position>(person));
        var isFree = Woods.FreeFor(world, camp, _borders);
        var load = world.Get<Hands>(person).Load;
        foreach (var good in load == Good.None ? wanted : [load])
        {
            var (best, found) = (int.MaxValue, default(Entity?));
            foreach (var (entity, wild, cell) in _map.Read(world))
            {
                var apart = CostMap.Straight(cell, door) + CostMap.Straight(cell, here);
                if (wild.Kind.Good != good || apart >= best || !Woods.MayReach(cell, door) || WildRules.Left(wild, world.Now) == 0
                    || !isFree(cell) || isTaken(entity.Id) || ways.Distance(world, cell, door) > Farthest)
                {
                    continue;
                }
                (best, found) = (apart, entity);
            }
            if (found != null && HasRoom(world, person, good))
            {
                return found;
            }
        }
        return null;
    }

    /// <summary>There is a source of one of these goods near the camp.</summary>
    public bool HasSource(World world, Entity camp, IReadOnlyList<Good> wanted)
    {
        var door = world.Get<Building>(camp).Entrance;
        var isFree = Woods.FreeFor(world, camp, _borders);
        foreach (var (_, wild, cell) in _map.Read(world))
        {
            if (wanted.Contains(wild.Kind.Good) && Woods.MayReach(cell, door) && WildRules.Left(wild, world.Now) > 0 && isFree(cell) && ways.Distance(world, cell, door) <= Farthest)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The hands still have room after a bush, so the next one of the group comes, or null.</summary>
    public Entity? Next(World world, Entity person, Good good, Func<int, bool> isTaken) => !HasRoom(world, person, good) ? null
        : Nearest(world, Ownership.Of(world, person), Cell.Of(world.Get<Position>(person)), good, Group, isTaken);

    /// <summary>The nearest source of the good on the land of this city, up to this cost of the way.</summary>
    public Entity? Nearest(World world, int city, Cell from, Good good, int farthest, Func<int, bool> isTaken)
    {
        var territory = _borders.For(world, city);
        var (best, found) = (farthest + 1, default(Entity?));
        foreach (var (entity, wild, cell) in _map.Read(world))
        {
            if (wild.Kind.Good == good && CostMap.Straight(cell, from) is var apart && apart < best && WildRules.Left(wild, world.Now) > 0
                && !isTaken(entity.Id) && IsOpen(territory, world, city, cell) && ways.CanReach(world, from, cell))
            {
                (best, found) = (apart, entity);
            }
        }
        return found;
    }

    /// <summary>What people can gather there now, as in <see cref="Nearest"/>. It stops at so many units.</summary>
    public int Units(World world, int city, Cell from, Good good, int farthest, int most)
    {
        var territory = _borders.For(world, city);
        var units = 0;
        foreach (var (_, wild, cell) in _map.Read(world))
        {
            if (units < most && wild.Kind.Good == good && CostMap.Straight(cell, from) <= farthest && IsOpen(territory, world, city, cell) && ways.Distance(world, cell, from) <= farthest)
            {
                units += WildRules.Left(wild, world.Now);
            }
        }
        return Math.Min(units, most);
    }

    // The land of this city, and the land of nobody.
    private static bool IsOpen(Territory territory, World world, int city, Cell cell) => territory.At(world, cell) is not { } holder || holder == city;

    /// <summary>The nearest food that somebody can eat where it grows, or null.</summary>
    public Entity? Food(World world, Entity person, Func<int, bool> isTaken) =>
        Food(world, Ownership.Of(world, person), Cell.Of(world.Get<Position>(person)), _ => true, isTaken)?.Source;

    /// <summary>The nearest food of these goods from this place, with the cost of the way, or null.</summary>
    public (Entity Source, Cell At, int Way)? Food(World world, int city, Cell here, Func<Good, bool> isWanted, Func<int, bool> isTaken)
    {
        var (best, found) = (Farthest + 1, default((Entity, Cell, int)?));
        foreach (var good in WildKinds.Goods)
        {
            // The bush across the river looks near, so the real way decides.
            if (GoodKinds.Of(good).Meal != null && isWanted(good) && Nearest(world, city, here, good, Farthest, isTaken) is { } source
                && Cell.Of(world.Get<Position>(source)) is var at && ways.Distance(world, here, at) is var way && way < best)
            {
                (best, found) = (way, (source, at, way));
            }
        }
        return found;
    }

    private static bool HasRoom(World world, Entity person, Good good) =>
        world.Get<Hands>(person).Room(good, Body.MostWeight(world.Get<Citizen>(person), world.Now)) > 0;
}

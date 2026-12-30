using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Deposits;

/// <summary>
/// Where people can dig a material, how fast, and what is left. A land with no zones comes from a test or an old save:
/// its stone has the usual speed and no end.
/// </summary>
public static class Digging
{
    /// <summary>The speed in percent on ground with nothing in it. The richness of the ground comes on top.</summary>
    private const int LeastPace = 50;
    private const int UsualPace = 100;

    /// <summary>The place has the material, or had it before.</summary>
    internal static bool IsIn(World world, Land land, Cell cell, Good good)
    {
        var at = cell.Center;
        return land.HasZones ? Of(world, land.ZoneAt(at.X, at.Z)) is (_, var deposit) && deposit.Good == good
            : good == Good.Stone && land.GroundAt(at.X, at.Z) == Ground.Stone;
    }

    /// <summary>
    /// The land has a zone of the material, also an empty one. A land from an old save has no clay, and there is no other way
    /// to get it. Stone is in each land.
    /// </summary>
    public static bool Exists(World world, Good good)
    {
        var all = world.All<Deposit>();
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Component.Good == good)
            {
                return true;
            }
        }
        return good == Good.Stone;
    }

    /// <summary>What people dig in this zone or with this building. For all others, and for one that is gone, it is stone.</summary>
    public static Good GoodOf(World world, Entity zoneOrBuilding) =>
        world.TryGet<Deposit>(zoneOrBuilding, out var deposit) ? deposit.Good
        : world.TryGet<Building>(zoneOrBuilding, out var building) && building.Kind.Digs != Good.None ? building.Kind.Digs
        : Good.Stone;

    /// <summary>The first problem of a building that digs, or none for all others.</summary>
    internal static Refusal Check(World world, Land land, Building building)
    {
        var good = building.Kind.Digs;
        if (good == Good.None)
        {
            return Refusal.None;
        }
        var zone = ZoneOf(land, building);
        return building.Cells().Any(cell => !IsIn(world, land, cell, good) || land.ZoneAt(cell.Center.X, cell.Center.Z) != zone) ? Refusal.NeedsStone
            : HasLeft(world, building) ? Refusal.None
            : Refusal.DugOut;
    }

    /// <summary>The zone under a building that digs, or null.</summary>
    public static (Entity Entity, Deposit Deposit)? Under(World world, Building building) =>
        building.Kind.Digs == Good.None ? null : Of(world, ZoneOf(Placement.TheLand(world), building));

    /// <summary>A building that digs still finds something. It is true for each other building.</summary>
    public static bool HasLeft(World world, Building building) => Under(world, building) is not (_, { Left: 0 });

    /// <summary>The work of a person in this place, in percent of the usual work. Rich ground gives more in the same time.</summary>
    public static int Pace(World world, Building building)
    {
        var land = Placement.TheLand(world);
        if (building.Kind.Digs == Good.None || !land.HasZones)
        {
            return UsualPace;
        }
        var (sum, count) = (0, 0);
        foreach (var cell in building.Cells())
        {
            sum += land.RichnessAt(cell.Center.X, cell.Center.Z);
            count++;
        }
        return LeastPace + (sum / count);
    }

    /// <summary>With this choice, the zones never get empty.</summary>
    public static bool IsEndless(World world) =>
        !Placement.TheLand(world).HasZones || GameChoices.Of(world)?.Materials == Materials.Endless;

    /// <summary>
    /// Takes the ground for so many units of what the building makes. The answer is how many units it gives. The last piece of a
    /// zone can be smaller than the others, and it still counts.
    /// </summary>
    internal static int Take(World world, Building building, int units)
    {
        if (Under(world, building) is not var (entity, deposit) || IsEndless(world))
        {
            return units;
        }
        var forOne = building.Kind.GroundForOne;
        var taken = Math.Min(units * forOne, deposit.Left);
        world.Set(entity, deposit with { Left = deposit.Left - taken });
        return (taken + forOne - 1) / forOne;
    }

    internal static bool IsKnown(World world, int city, Deposit deposit) =>
        Vision.Of(world).IsMapKnown || !Sights.IsUnknown(world, city, Cell.Of(deposit.Heart));

    /// <summary>In metres.</summary>
    public static int Apart(Position a, Position b)
    {
        long across = a.X - b.X;
        long down = a.Z - b.Z;
        return (int)(WholeMath.Root((across * across) + (down * down)) / 1_000);
    }

    private static int ZoneOf(Land land, Building building) => land.ZoneAt(building.Middle.X, building.Middle.Z);

    private static (Entity Entity, Deposit Deposit)? Of(World world, int zone)
    {
        if (zone > 0)
        {
            foreach (var item in world.All<Deposit>())
            {
                if (item.Component.Zone == zone)
                {
                    return item;
                }
            }
        }
        return null;
    }
}

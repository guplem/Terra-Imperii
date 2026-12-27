using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Water;

/// <summary>What keeps the ground wet around it.</summary>
public enum WaterPlaceType : byte
{
    River,
    Canal,
}

/// <summary>How a water place gets its water.</summary>
public enum Filling : byte
{
    /// <summary>It is always full.</summary>
    Always,

    /// <summary>The water flows into it from the river, always down. See <see cref="Canals"/>.</summary>
    Flow,
}

/// <summary>
/// One row of the table of water places. The basin for rain, the shaduf and the tunnel of other peoples are new rows, and
/// perhaps a new <see cref="Water.Filling"/>.
/// </summary>
/// <param name="Filling">How it gets water.</param>
/// <param name="Full">Up to this distance, the ground is as wet as grain can wish. In millimetres.</param>
/// <param name="Reach">Here its effect ends. Between both, the water gets less with each metre.</param>
public sealed record WaterPlaceKind(Filling Filling, int Full, int Reach)
{
    /// <summary>From 0 to 100.</summary>
    public int At(long distance) => distance <= Full ? Climate.Enough
        : distance >= Reach ? 0
        : (int)((Reach - distance) * Climate.Enough / (Reach - Full));
}

/// <summary>The water that a cell gets from the places near it, with no rain.</summary>
public static class WaterPlaces
{
    private static readonly WaterPlaceKind[] Kinds =
    [
        // River: its water goes far under the ground of the valley.
        new(Filling.Always, 40_000, 90_000),
        // Canal
        new(Filling.Flow, 24_000, 48_000),
    ];

    public static WaterPlaceKind Of(WaterPlaceType type) => Kinds[(int)type];

    /// <summary>The canals with water in them.</summary>
    public static IReadOnlyList<Cell> Canals(World world) =>
        [.. world.All<Channel>().Where(item => item.Component.HasWater).Select(item => world.Get<Building>(item.Entity).Entrance)];

    /// <summary>A canal with water is in this cell.</summary>
    public static bool HasCanal(World world, Cell cell)
    {
        foreach (var (entity, channel) in world.All<Channel>())
        {
            if (channel.HasWater && world.Get<Building>(entity).Entrance == cell)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The best water place for a cell and what it gives, from 0 to 100. It is null when none is near.</summary>
    public static (WaterPlaceType Type, int Water)? Best(Land land, IReadOnlyList<Cell> canals, Cell cell)
    {
        var at = cell.Center;
        var river = Of(WaterPlaceType.River).At(land.FreshWaterDistance(at.X, at.Z));
        var reach = Of(WaterPlaceType.Canal).Reach;
        var nearest = (long)reach * reach;
        foreach (var canal in canals)
        {
            long dx = canal.Center.X - at.X;
            long dz = canal.Center.Z - at.Z;
            nearest = Math.Min(nearest, (dx * dx) + (dz * dz));
        }
        var ditch = Of(WaterPlaceType.Canal).At(WholeMath.Root(nearest));
        return Math.Max(river, ditch) == 0 ? null
            : river >= ditch ? (WaterPlaceType.River, river) : (WaterPlaceType.Canal, ditch);
    }

    internal static int At(Land land, IReadOnlyList<Cell> canals, Cell cell) => Best(land, canals, cell)?.Water ?? 0;
}

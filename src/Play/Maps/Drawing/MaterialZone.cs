using System.Numerics;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;

namespace Terra.Play.Maps.Drawing;

/// <summary>What a piece of land is rich in. Each one has its own sign on a map.</summary>
internal enum Material
{
    Stone,
    Clay,
    Ore,
}

/// <summary>A piece of land that is rich in a material.</summary>
/// <param name="Material">What the people find there.</param>
/// <param name="Middle">Its middle, from 0 to 1.</param>
internal sealed record MaterialZone(Material Material, Vector2 Middle)
{
    // Corners that are this near belong to the same zone, and a zone with fewer corners gets no sign.
    private const int Reach = 4;
    private const int Fewest = 24;

    /// <summary>All zones of a land, the largest first.</summary>
    public static IReadOnlyList<MaterialZone> Of(World world)
    {
        var land = world.All<Land>()[0].Component;
        if (!land.HasZones)
        {
            return OfGround(land);
        }
        var wide = (float)land.Columns * Land.CellSize;
        return
        [
            .. world.All<Deposit>().Select(item => item.Component).OrderByDescending(zone => zone.Whole)
                .Select(zone => new MaterialZone(MaterialOf(zone.Good), new Vector2(zone.Heart.X, zone.Heart.Z) / wide)),
        ];
    }

    private static Material MaterialOf(Good good) => good switch
    {
        Good.Stone => Material.Stone,
        Good.Clay => Material.Clay,
        Good.Ore => Material.Ore,
        _ => throw new InvalidOperationException($"{good} has no sign on a map."),
    };

    // A land with no zones comes from an old save. Its stone lies where the ground is stone.
    private static IReadOnlyList<MaterialZone> OfGround(Land land)
    {
        HashSet<(int Column, int Row)> left = [];
        for (var row = 0; row <= land.Rows; row++)
        {
            for (var column = 0; column <= land.Columns; column++)
            {
                if (land.GroundAt(column * Land.CellSize, row * Land.CellSize) == Ground.Stone)
                {
                    left.Add((column, row));
                }
            }
        }
        List<List<(int Column, int Row)>> zones = [];
        while (left.Count > 0)
        {
            List<(int Column, int Row)> zone = [left.First()];
            left.Remove(zone[0]);
            for (var i = 0; i < zone.Count; i++)
            {
                for (var at = 0; at < ((2 * Reach) + 1) * ((2 * Reach) + 1); at++)
                {
                    var near = (zone[i].Column + (at % ((2 * Reach) + 1)) - Reach, zone[i].Row + (at / ((2 * Reach) + 1)) - Reach);
                    if (left.Remove(near))
                    {
                        zone.Add(near);
                    }
                }
            }
            zones.Add(zone);
        }
        return
        [
            .. zones.Where(zone => zone.Count >= Fewest).OrderByDescending(zone => zone.Count)
                .Select(zone => new MaterialZone(Material.Stone, new Vector2((float)zone.Average(corner => corner.Column), (float)zone.Average(corner => corner.Row)) / land.Columns)),
        ];
    }
}

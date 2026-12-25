using Terra.Sim.Core;


namespace Terra.Sim.Terrain;

public sealed partial record Land
{
    private const int WadingDepth = 400;
    private const int SteepestWalk = 60;

    /// <summary>
    /// The height of the surface. Each cell is two flat triangles. They meet on the diagonal from the north-east
    /// corner to the south-west corner, so the full-detail mesh must split its cells in the same way.
    /// </summary>
    public int HeightAt(int x, int z)
    {
        x = Math.Clamp(x, 0, Columns * CellSize);
        z = Math.Clamp(z, 0, Rows * CellSize);
        var c = Math.Min(x / CellSize, Columns - 1);
        var r = Math.Min(z / CellSize, Rows - 1);
        long east = x - (c * CellSize);
        long south = z - (r * CellSize);
        long northEast = CornerHeight(c + 1, r);
        long southWest = CornerHeight(c, r + 1);
        if (east + south <= CellSize)
        {
            long northWest = CornerHeight(c, r);
            return (int)(northWest + ((((northEast - northWest) * east) + ((southWest - northWest) * south)) / CellSize));
        }
        long southEast = CornerHeight(c + 1, r + 1);
        return (int)(southEast
            + ((((southWest - southEast) * (CellSize - east)) + ((northEast - southEast) * (CellSize - south))) / CellSize));
    }

    /// <summary>The ground of the nearest corner.</summary>
    public Ground GroundAt(int x, int z) => _ground[NearestCorner(x, z)];

    /// <summary>The number of the zone with a material, or 0.</summary>
    public int ZoneAt(int x, int z) => _zone?[NearestCorner(x, z)] ?? 0;

    /// <summary>From 1 at the poor border of a zone to 100 in its heart, and 0 outside.</summary>
    public int RichnessAt(int x, int z) => _rich?[NearestCorner(x, z)] ?? 0;

    /// <summary>The distance to the nearest river, from the nearest corner. The sea is salt water, so it does not count.</summary>
    public int FreshWaterDistance(int x, int z) => _fresh[NearestCorner(x, z)];

    /// <summary>From 0 to 100. Fields like fresh water and flat ground.</summary>
    public int FertilityAt(int x, int z)
    {
        if (GroundAt(x, z) != Ground.Grass)
        {
            return 0;
        }
        var corner = NearestCorner(x, z);
        var slope = SlopeAtCorner(corner % (Columns + 1), corner / (Columns + 1));
        return Math.Clamp(100 - (_fresh[corner] / 3000) - (2 * slope), 0, 100);
    }

    /// <summary>The cost for a walker to cross the cell: 0 if it cannot, 10 if it can.</summary>
    public int StepCost(int c, int r)
    {
        if (c < 0 || r < 0 || c >= Columns || r >= Rows)
        {
            return 0;
        }
        // The two triangles of HeightAt. The mean of the cell would hide a saddle.
        var (northWest, northEast) = (CornerHeight(c, r), CornerHeight(c + 1, r));
        var (southWest, southEast) = (CornerHeight(c, r + 1), CornerHeight(c + 1, r + 1));
        var steep = TooSteep(northEast - northWest, southWest - northWest)
            || TooSteep(southEast - southWest, southEast - northEast);
        return IsDeep(c, r) || steep ? 0 : 10;
    }

    /// <summary>The water in this cell is too deep to stand in.</summary>
    public bool IsDeep(int c, int r)
    {
        if (c < 0 || r < 0 || c >= Columns || r >= Rows)
        {
            return false;
        }
        var depth = 0;
        for (var i = 0; i < 4; i++)
        {
            var (column, row) = (c + (i % 2), r + (i / 2));
            var water = CornerWater(column, row);
            if (water != NoWater)
            {
                depth += Math.Max(0, water - CornerHeight(column, row));
            }
        }
        return depth / 4 > WadingDepth;
    }

    /// <summary>The highest water at the corners of the cell, or <see cref="NoWater"/>. It can end under the ground.</summary>
    public int SurfaceAt(Cell cell) => Math.Max(
        Math.Max(CornerWater(cell.C, cell.R), CornerWater(cell.C + 1, cell.R)),
        Math.Max(CornerWater(cell.C, cell.R + 1), CornerWater(cell.C + 1, cell.R + 1)));

    // The rise from one side of a cell to the other, to the east and to the south.
    private static bool TooSteep(long east, long south)
    {
        const long rise = SteepestWalk * CellSize / 100;
        return (east * east) + (south * south) > rise * rise;
    }

    /// <summary>The lowest and the highest height in the area from (x, z) to (x + width, z + depth).</summary>
    public (int Low, int High) HeightRange(int x, int z, int width, int depth)
    {
        var (west, east) = (Math.Clamp(x, 0, Columns * CellSize), Math.Clamp(x + width, 0, Columns * CellSize));
        var (north, south) = (Math.Clamp(z, 0, Rows * CellSize), Math.Clamp(z + depth, 0, Rows * CellSize));
        var low = int.MaxValue;
        var high = int.MinValue;
        void See(int atX, int atZ)
        {
            var height = HeightAt(atX, atZ);
            low = Math.Min(low, height);
            high = Math.Max(high, height);
        }

        // The surface is flat in each triangle, so its ends are at corners of the triangles that the area cuts.
        var across = Cuts(west, east);
        var down = Cuts(north, south);
        foreach (var atX in across)
        {
            foreach (var atZ in down)
            {
                See(atX, atZ);
            }
        }
        // And where a diagonal crosses the edge of the area.
        for (var line = (west + north) / CellSize * CellSize; line <= east + south; line += CellSize)
        {
            foreach (var atX in (ReadOnlySpan<int>)[west, east, line - north, line - south])
            {
                var atZ = line - atX;
                if (atX >= west && atX <= east && atZ >= north && atZ <= south)
                {
                    See(atX, atZ);
                }
            }
        }
        return (low, high);
    }

    // Both ends, and each grid line between them.
    private static List<int> Cuts(int from, int to)
    {
        List<int> cuts = [from];
        for (var line = ((from / CellSize) + 1) * CellSize; line < to; line += CellSize)
        {
            cuts.Add(line);
        }
        cuts.Add(to);
        return cuts;
    }

    private int NearestCorner(int x, int z) =>
        Corner(
            (Math.Clamp(x, 0, Columns * CellSize) + (CellSize / 2)) / CellSize,
            (Math.Clamp(z, 0, Rows * CellSize) + (CellSize / 2)) / CellSize);

    private int SlopeAtCorner(int c, int r) =>
        SlopePercent(
            CornerHeight(c + 1, r) - CornerHeight(c - 1, r),
            CornerHeight(c, r + 1) - CornerHeight(c, r - 1),
            2 * CellSize);

    private static int SlopePercent(long east, long south, int run) =>
        (int)(WholeMath.Root((east * east) + (south * south)) * 100 / run);
}

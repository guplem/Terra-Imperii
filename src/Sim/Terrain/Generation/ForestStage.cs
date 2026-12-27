using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>Trees in groups, with some alone, and open ground around the start.</summary>
internal static class ForestStage
{
    private const int One = WholeMath.One;
    private const int Slot = 4_000;
    private const int Jitter = 1_500;
    private const int Clear = 40_000;

    /// <summary>The forest of a map from a number. A real place has its own, see <see cref="Maps.Plants"/>.</summary>
    private const int Usual = 650;

    public static IEnumerable<(Position At, Tree Tree)> Grow(LandDraft draft, FixedNoise noise, Position start)
    {
        for (var row = 0; row < draft.Depth / Slot; row++)
        {
            for (var column = 0; column < draft.Width / Slot; column++)
            {
                var x = (column * Slot) + (Slot / 2) + noise.Below((2 * Jitter) + 1, 40, column, row) - Jitter;
                var z = (row * Slot) + (Slot / 2) + noise.Below((2 * Jitter) + 1, 41, column, row) - Jitter;
                var index = draft.Nearest(x, z);
                var plants = draft.Real?.PlantsAt(index % (draft.Columns + 1), index / (draft.Columns + 1));
                if (noise.Below(1000, 42, column, row) >= Chance(noise, x, z, start, plants?.Forest ?? UsualAt(draft, noise, x, z, start)) || !Fits(draft, x, z, index))
                {
                    continue;
                }
                var isPine = plants is { } wanted
                    ? noise.Below(1000, 48, column, row) < PinesNear(noise, x, z, wanted.Pines)
                    : draft.Height[index] > 18_000;
                var kind = isPine ? TreeKind.Pine : TreeKind.Broadleaf;
                var size = 750 + noise.Below(501, 43, column, row);
                yield return (new(x, z), new(kind, size, noise.Below(360, 44, column, row)));
            }
        }
    }

    /// <summary>How many of the places for a tree get one around here, in thousandths. The stages before the trees can ask it.</summary>
    public static int Thickness(LandDraft draft, FixedNoise noise, Position at, int around, Position start)
    {
        var sum = 0L;
        for (var i = 0; i < 9; i++)
        {
            var (x, z) = (at.X + (((i % 3) - 1) * around), at.Z + (((i / 3) - 1) * around));
            var index = draft.Nearest(x, z);
            sum += Chance(noise, x, z, start, draft.Real?.PlantsAt(index % (draft.Columns + 1), index / (draft.Columns + 1)).Forest ?? UsualAt(draft, noise, x, z, start));
        }
        return (int)(sum / 9);
    }

    // A larger land has parts with deep woods and parts with open country. The land around the start is as on a small one,
    // so that each village has firewood for its first winters.
    private static int UsualAt(LandDraft draft, FixedNoise noise, int x, int z, Position start)
    {
        if (draft.Scale == LandScale.Small)
        {
            return Usual;
        }
        long across = x - start.X;
        long down = z - start.Z;
        var away = WholeMath.Smooth(WholeMath.Root((across * across) + (down * down)), 200_000, 400_000);
        return Usual + (int)(((220L * noise.At(49, x, z, 400_000) / One) - 80) * away / One);
    }

    // Pines like the company of pines. A place with none, or with nothing else, stays so.
    private static long PinesNear(FixedNoise noise, int x, int z, int share) =>
        share + ((long)noise.At(47, x, z, 60_000) * share * (1000 - share) / (1000L * One));

    // In thousandths.
    private static long Chance(FixedNoise noise, int x, int z, Position start, int wanted)
    {
        long across = x - start.X;
        long down = z - start.Z;
        var distance = WholeMath.Root((across * across) + (down * down));
        if (distance < Clear)
        {
            return 0;
        }
        var shape = noise.At(45, x, z, 112_000) + (noise.At(46, x, z, 40_000) / 2);
        // More of the ground is under the trees when a lower part of the noise counts.
        var open = 100 + ((Usual - wanted) * 5);
        var forest = WholeMath.Smooth(shape, open, open + 1_200) * 850L / One;
        // Fields around the start: the forest thickens with the distance.
        return 7 + (forest * WholeMath.Smooth(distance, Clear, 130_000) / One);
    }

    // Not on sand, stone or in water, not on a low or a steep place, and not within 4 m of water.
    private static bool Fits(LandDraft draft, int x, int z, int index)
    {
        if (draft.Ground[index] != Ground.Grass || draft.Height[index] < 2_000 || draft.Fresh[index] < 4_000)
        {
            return false;
        }
        var (c, r) = (index % (draft.Columns + 1), index / (draft.Columns + 1));
        if (draft.Slope(c, r) > 45)
        {
            return false;
        }
        for (var i = 0; i < 9; i++)
        {
            var next = draft.Nearest(x + (((i % 3) - 1) * Land.CellSize), z + (((i / 3) - 1) * Land.CellSize));
            if (draft.Ground[next] is Ground.Stone or Ground.Sea or Ground.River)
            {
                return false;
            }
        }
        return true;
    }
}

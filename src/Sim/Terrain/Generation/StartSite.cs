using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>The flat ground near the river where the first settlers begin.</summary>
internal static class StartSite
{
    private const int Spacing = 8_000;
    private const int Side = 40_000;

    // The wished distance to the river first, then easier ones.
    private static readonly (int Near, int Far, int Margin)[] Limits =
        [(40_000, 120_000, 120_000), (30_000, 200_000, 60_000), (10_000, int.MaxValue, 20_000)];

    // A larger land has more flat ground, so there the first fields can be on the wet soil beside the river.
    private static readonly (int Near, int Far, int Margin) Wide = (40_000, 75_000, 240_000);

    public static Position Find(LandDraft draft)
    {
        // A real city has its own place, so there a metre of the way counts ten times more against flat ground.
        var pull = draft.Real is null ? 150 : 15;
        foreach (var limit in draft.Scale == LandScale.Small ? Limits : [Wide, .. Limits])
        {
            var best = long.MaxValue;
            var site = new Position(0, 0);
            for (var z = limit.Margin; z <= draft.Depth - limit.Margin; z += Spacing)
            {
                for (var x = limit.Margin; x <= draft.Width - limit.Margin; x += Spacing)
                {
                    var river = draft.Fresh[draft.Nearest(x, z)];
                    if (river < limit.Near || river > limit.Far || Range(draft, x, z) is not { } range)
                    {
                        continue;
                    }
                    // Flat first. Of two flat places, the one near the wished middle.
                    long across = x - draft.Middle.X;
                    long down = z - draft.Middle.Z;
                    var score = range + (WholeMath.Root((across * across) + (down * down)) / pull);
                    if (score < best)
                    {
                        (best, site) = (score, new(x, z));
                    }
                }
            }
            if (best != long.MaxValue)
            {
                return site;
            }
        }
        return draft.Middle;
    }

    // The height between the lowest and the highest corner of the square, or nothing if it is not all grass.
    private static int? Range(LandDraft draft, int x, int z)
    {
        var low = int.MaxValue;
        var high = int.MinValue;
        for (var atZ = z - (Side / 2); atZ <= z + (Side / 2); atZ += Land.CellSize)
        {
            for (var atX = x - (Side / 2); atX <= x + (Side / 2); atX += Land.CellSize)
            {
                var index = draft.Nearest(atX, atZ);
                if (draft.Ground[index] != Ground.Grass)
                {
                    return null;
                }
                low = Math.Min(low, draft.Height[index]);
                high = Math.Max(high, draft.Height[index]);
            }
        }
        return high - low;
    }
}

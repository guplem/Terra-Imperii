using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>The coast and the hills of a map from a number. <see cref="Maps.RealStage"/> makes those of a real place.</summary>
internal static class HeightStage
{
    private const int One = WholeMath.One;

    public static void Run(LandDraft draft, FixedNoise noise)
    {
        for (var r = 0; r <= draft.Rows; r++)
        {
            var z = r * Land.CellSize;
            var shore = Shore(noise, z);
            for (var c = 0; c <= draft.Columns; c++)
            {
                var x = c * Land.CellSize;
                var inland = x - shore;
                var index = draft.At(c, r);
                draft.Inland[index] = inland;
                draft.Height[index] = Base(inland) + Hills(noise, x, z, inland, draft.Scale);
            }
        }
    }

    // A wide bay, small coves, and the rough line of rocks and sand.
    private static int Shore(FixedNoise noise, int z) =>
        150_000
        + (int)(90_000L * noise.At(1, 128_000, z, 256_000) / One)
        + (int)(26_000L * noise.At(2, 32_000, z, 64_000) / One)
        + (int)(5_000L * noise.At(3, 9_000, z, 18_000) / One);

    /// <summary>The floor of the sea and the coast, by the distance to the shore.</summary>
    public static int Base(int inland) =>
        inland < 0 ? Math.Max(-12_000, inland / 12)
        : inland < 30_000 ? inland / 20
        : 1_500 + ((inland - 30_000) / 60);

    private static int Hills(FixedNoise noise, int x, int z, int inland, LandScale scale)
    {
        var fade = WholeMath.Smooth(inland, 40_000, 220_000);
        if (fade == 0)
        {
            return 0;
        }
        var shape = noise.At(4, x, z, 224_000) + (noise.At(7, x, z, 96_000) / 5);
        long share = WholeMath.Smooth(shape, -200, 2_800);
        long tall = 30_000 + (8_000L * noise.At(5, x, z, 96_000) / One);
        var hill = share * tall / One;
        if (scale != LandScale.Small)
        {
            // A larger land has parts with high hills and parts with wide plains.
            hill = hill * (One + (6L * noise.At(8, x, z, 480_000) / 10)) / One;
        }
        // Small bumps, so that the open ground is not a table.
        hill += 700L * noise.At(6, x, z, 32_000) / One;
        return (int)(hill * fade / One);
    }
}

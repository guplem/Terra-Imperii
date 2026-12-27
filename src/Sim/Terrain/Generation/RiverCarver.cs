using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>The way of one river.</summary>
/// <param name="Line">Places along it, about one metre apart, from the source into the sea.</param>
/// <param name="Fords">The number of low places where people cross on foot. The ways between them are equally long.</param>
internal readonly record struct RiverCourse(IReadOnlyList<(int X, int Z)> Line, int Fords);

/// <summary>Digs the bed and the banks of the river, and puts its water.</summary>
internal static class RiverCarver
{
    private const int Depth = 1_500;
    private const int FordDepth = 300;
    private const int FordReach = 6_000;
    private const int BankHeight = 400;
    // Water is also given this far outside the bed: more than the diagonal of a cell.
    private const int Margin = 3_000;
    // The banks spread over 30 m, plus 3 m for each metre of the cut, up to this cut.
    private const int BankReach = 30_000;
    private const int DeepestCut = 20_000;
    // The water falls at most this much, in percent. A steeper river would look like a slide.
    private const int Fall = 3;

    private readonly record struct Sample(int Level, int Width, int Depth);

    public static void Run(LandDraft draft, RiverCourse river)
    {
        var line = river.Line;
        var samples = Samples(draft, river);
        var nearest = new int[draft.Count];
        var distance = new long[draft.Count];
        Array.Fill(distance, long.MaxValue);
        for (var i = 0; i < line.Count; i++)
        {
            var (x, z) = line[i];
            // The reach is the same for each cut, so that no edge shows where one place of the line takes over.
            Stamp(draft, distance, nearest, i, x, z, samples[i].Width + BankReach + (3 * DeepestCut));
        }
        for (var index = 0; index < draft.Count; index++)
        {
            if (distance[index] != long.MaxValue)
            {
                Shape(draft, index, samples[nearest[index]], (int)WholeMath.Root(distance[index]));
            }
        }
    }

    // The level follows the ground down and never rises. It is 0 at the sea.
    private static Sample[] Samples(LandDraft draft, RiverCourse river)
    {
        var (line, fords) = river;
        var along = new long[line.Count];
        var inland = 0L;
        for (var i = 1; i < line.Count; i++)
        {
            long x = line[i].X - line[i - 1].X;
            long z = line[i].Z - line[i - 1].Z;
            along[i] = along[i - 1] + WholeMath.Root((x * x) + (z * z));
            if (draft.Inland[draft.Nearest(line[i].X, line[i].Z)] > 0)
            {
                inland = along[i];
            }
        }
        var levels = new int[line.Count];
        var level = int.MaxValue;
        for (var i = 0; i < line.Count; i++)
        {
            var ground = draft.Height[draft.Nearest(line[i].X, line[i].Z)];
            level = Math.Max(0, Math.Min(level, ground - 1_000));
            levels[i] = level;
        }
        // From the mouth up: where the water would fall too fast, the river digs deeper instead.
        for (var i = line.Count - 2; i >= 0; i--)
        {
            levels[i] = (int)Math.Min(levels[i], levels[i + 1] + ((along[i + 1] - along[i]) * Fall / 100));
        }
        var samples = new Sample[line.Count];
        for (var i = 0; i < line.Count; i++)
        {
            var width = 4_000 + (int)(4_000 * Math.Min(along[i], inland) / Math.Max(1, inland));
            var ford = Enumerable.Range(1, fords).Any(number => Math.Abs(along[i] - (inland * number / (fords + 1))) <= FordReach);
            samples[i] = new(levels[i], width, ford ? FordDepth : Depth);
        }
        return samples;
    }

    // Each corner keeps the nearest place of the line.
    private static void Stamp(LandDraft draft, long[] distance, int[] nearest, int sample, int x, int z, int reach)
    {
        var west = Math.Max(0, (x - reach) / Land.CellSize);
        var east = Math.Min(draft.Columns, (x + reach) / Land.CellSize);
        var north = Math.Max(0, (z - reach) / Land.CellSize);
        var south = Math.Min(draft.Rows, (z + reach) / Land.CellSize);
        for (var r = north; r <= south; r++)
        {
            long down = (r * Land.CellSize) - z;
            for (var c = west; c <= east; c++)
            {
                long across = (c * Land.CellSize) - x;
                var squared = (across * across) + (down * down);
                var index = draft.At(c, r);
                if (squared <= (long)reach * reach && squared < distance[index])
                {
                    distance[index] = squared;
                    nearest[index] = sample;
                }
            }
        }
    }

    private static void Shape(LandDraft draft, int index, Sample at, int distance)
    {
        var ground = draft.Height[index];
        var inland = draft.Inland[index] >= 0;
        if (distance < at.Width)
        {
            var bed = at.Level - at.Depth + (int)((long)at.Depth * distance * distance / ((long)at.Width * at.Width));
            draft.Height[index] = Math.Min(ground, bed);
            // The sea floor keeps its own water.
            if (inland)
            {
                draft.Height[index] = bed;
                draft.Channel[index] = true;
                draft.Water[index] = at.Level;
                draft.Ground[index] = bed < at.Level ? Ground.River : Ground.Sand;
            }
            return;
        }
        if (!inland)
        {
            return;
        }
        var outside = distance - at.Width;
        var cut = Math.Max(0, ground - at.Level);
        var blend = BankReach + (3 * Math.Min(cut, DeepestCut));
        var bank = at.Level + (BankHeight * Math.Min(outside, Land.CellSize) / Land.CellSize);
        var shaped = bank + (int)((long)(ground - bank) * WholeMath.Smooth(outside, 0, blend) / WholeMath.One);
        // Low ground next to the water is raised, and falls back to its own height further out.
        var raised = bank - (int)((long)(bank - ground) * WholeMath.Smooth(outside, 4_000, 14_000) / WholeMath.One);
        draft.Height[index] = ground < bank ? raised : shaped;
        if (distance < at.Width + Margin)
        {
            draft.Water[index] = at.Level;
        }
    }
}

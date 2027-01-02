using System.Numerics;

namespace Terra.Play.Roads;

/// <summary>One road with no crossing. It is a string that somebody pulls tight, and each cell holds it near its place. All lengths are in cells.</summary>
internal static class RoadRun
{
    // The string first looks far along the road, and then nearer. Else a long road at an angle has slow waves.
    private static readonly int[] Strides = [64, 32, 16, 8, 4, 2, 1];
    private const int Turns = 5;

    // At the end, each place goes toward the middle between its neighbors, so a corner is a curve.
    private const int SoftTurns = 6;
    private const float Keeps = 0.4f;

    // Beside a corner, so many cells leave the straight row. The rest of a long row stays at its place.
    private const int Corner = 6;

    /// <param name="places">The middles of the cells.</param>
    /// <param name="first">Where the first cell is now. It does not move.</param>
    /// <param name="last">The same for the last cell.</param>
    /// <param name="isRing">The road has no ends, and the last cell touches the first one.</param>
    /// <param name="within">The nearest allowed way of a cell from its middle.</param>
    public static Vector2[] Tighten(Vector2[] places, Vector2 first, Vector2 last, bool isRing, Func<int, Vector2, Vector2> within)
    {
        var count = places.Length;
        var at = (Vector2[])places.Clone();
        if (!isRing)
        {
            (at[0], at[^1]) = (first, last);
        }
        var most = Room(places);
        var (from, to) = isRing ? (0, count) : (1, count - 1);
        int Index(int i) => isRing ? ((i % count) + count) % count : Math.Clamp(i, 0, count - 1);
        void Turn(Func<Vector2[], int, Vector2> wish)
        {
            var next = (Vector2[])at.Clone();
            for (var i = from; i < to; i++)
            {
                var aside = wish(at, i) - places[i];
                var far = aside.Length();
                next[i] = places[i] + within(i, far > most[i] ? aside * (most[i] / far) : aside);
            }
            at = next;
        }
        foreach (var stride in Strides.Where(stride => stride < count))
        {
            for (var turn = 0; turn < Turns; turn++)
            {
                Turn((now, i) => Nearest(now[i], now[Index(i - stride)], now[Index(i + stride)]));
            }
        }
        for (var turn = 0; turn < SoftTurns; turn++)
        {
            Turn((now, i) => (now[i] * Keeps) + ((now[Index(i - 1)] + now[Index(i + 1)]) * ((1 - Keeps) / 2)));
        }
        return at;
    }

    // Only the way across the road counts, so the cells do not slide along it.
    private static Vector2 Nearest(Vector2 place, Vector2 from, Vector2 to)
    {
        var way = to - from;
        var length = way.LengthSquared();
        return length == 0 ? place : from + (way * (Vector2.Dot(place - from, way) / length));
    }

    // How far each cell can go. In a long straight row, only the cells near its ends need to move.
    private static float[] Room(Vector2[] places)
    {
        var most = Enumerable.Repeat(RoadShape.Farthest, places.Length).ToArray();
        var start = 0;
        for (var i = 1; i < places.Length; i++)
        {
            if (i + 1 < places.Length && places[i + 1] - places[i] == places[i] - places[i - 1])
            {
                continue;
            }
            var reach = Math.Min(Corner, (i - start) / 2f);
            for (var j = start + 1; j < i && i - start >= Corner; j++)
            {
                // At both ends of a ring, the row can go on, and then this is only a little too careful.
                most[j] = RoadShape.Farthest * Math.Min(1, Math.Max(0, 1 - (Math.Min(j - start, i - j) / reach)) + (i - start < 2 * Corner ? 0.3f : 0));
            }
            start = i;
        }
        return most;
    }
}

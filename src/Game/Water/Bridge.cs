using Godot;
using Terra.Game.Land;

namespace Terra.Game.Water;

/// <summary>A small bridge of stone, where a road goes over a canal. The road itself lies on it.</summary>
internal static class Bridge
{
    private const float HalfWidth = 1.28f;
    private const float HalfLength = 1.45f;
    private const float Top = 0.03f;
    private const float Thick = 0.26f;
    private const float Wall = 0.24f;
    private const float WallTop = 0.32f;

    private static readonly Color Stone = new("c9b796");
    private static readonly Color Light = new("d9c9a9");
    private static readonly Color Side = new("a8967a");

    /// <param name="ground">The height of the ground at a place.</param>
    /// <param name="middle">The middle of the cell.</param>
    /// <param name="way">The way of the road, with the length 1.</param>
    public static ArrayMesh Make(Func<float, float, float> ground, Vector2 middle, Vector2 way)
    {
        var sculpt = new Sculpt();
        var across = way.Orthogonal();
        Vector3 At(float along, float side, float high)
        {
            // The bridge lies on both banks, so it goes from the one height to the other one.
            var (from, to) = (middle - (way * HalfLength), middle + (way * HalfLength));
            var place = middle + (way * along) + (across * side);
            return new(place.X, Mathf.Lerp(ground(from.X, from.Y), ground(to.X, to.Y), (along + HalfLength) / (2 * HalfLength)) + high, place.Y);
        }
        void Block(float from, float to, float low, float high, Color top)
        {
            var end = low < 0 ? HalfLength : HalfLength - 0.1f;
            Vector3[] corners =
            [
                At(-end, from, low), At(end, from, low), At(end, to, low), At(-end, to, low),
                At(-end, from, high), At(end, from, high), At(end, to, high), At(-end, to, high),
            ];
            void Face(int a, int b, int c, int d, Color color)
            {
                var normal = (corners[c] - corners[a]).Cross(corners[d] - corners[b]);
                normal *= normal.Dot(corners[a] + corners[c] - ((corners[0] + corners[6]) * 1)) < 0 ? -1 : 1;
                var (one, two, three, four) = (sculpt.Add(corners[a], normal, color), sculpt.Add(corners[b], normal, color), sculpt.Add(corners[c], normal, color), sculpt.Add(corners[d], normal, color));
                sculpt.Face(one, two, three);
                sculpt.Face(one, three, four);
            }
            var side = new Color(Side);
            Face(4, 5, 6, 7, top);
            Face(0, 1, 2, 3, side);
            Face(0, 1, 5, 4, side);
            Face(3, 2, 6, 7, side);
            Face(0, 3, 7, 4, side);
            Face(1, 2, 6, 5, side);
        }
        Block(-HalfWidth, HalfWidth, Top - Thick, Top, Stone);
        Block(-HalfWidth, -HalfWidth + Wall, Top, WallTop, Light);
        Block(HalfWidth - Wall, HalfWidth, Top, WallTop, Light);
        return sculpt.Build();
    }
}

using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>What the kiln gives, from code: flat bricks that lie crosswise, and beside them the round tiles of a roof.</summary>
internal static class BrickMeshes
{
    private const float Thick = 0.062f;
    private static readonly Color[] Fired = [new("b9633f"), new("c8754d"), new("a85436"), new("d08760")];
    private static readonly Color[] Tiles = [new("c96a45"), new("d67b50"), new("bc5c3c")];

    public static void Pile(Sculpt sculpt)
    {
        // Each layer lies across the last one, so the pile holds itself.
        for (var layer = 0; layer < 4; layer++)
        {
            for (var i = 0; i < 2; i++)
            {
                var (low, wide) = (layer * Thick, new Vector2(0.135f, 0.27f));
                var middle = layer % 2 == 0 ? new Vector2(-0.16f + (i * 0.14f), 0) : new Vector2(-0.09f, -0.07f + (i * 0.14f));
                var half = (layer % 2 == 0 ? wide : new Vector2(wide.Y, wide.X)) / 2;
                Masonry.BoxOf(sculpt, new(middle.X - half.X, low, middle.Y - half.Y), new(middle.X + half.X, low + Thick - 0.006f, middle.Y + half.Y), Fired[((layer * 2) + i) % Fired.Length]);
            }
        }
        for (var i = 0; i < 4; i++)
        {
            Tile(sculpt, new(0.145f, i * 0.045f, 0), new(0.075f, 0.085f, 0.155f), 6, Tiles[i % Tiles.Length]);
        }
    }

    /// <summary>For a small button: three large bricks, and a tile that leans on them.</summary>
    public static void Sign(Sculpt sculpt)
    {
        Masonry.BoxOf(sculpt, new(-0.5f, 0, -0.18f), new(-0.02f, 0.2f, 0.18f), Fired[0]);
        Masonry.BoxOf(sculpt, new(0.02f, 0, -0.18f), new(0.5f, 0.2f, 0.18f), Fired[1]);
        Masonry.BoxOf(sculpt, new(-0.25f, 0.22f, -0.18f), new(0.24f, 0.42f, 0.18f), Fired[3]);
        Tile(sculpt, new(0, 0.44f, 0), new(0.3f, 0.3f, 0.24f), 14, Tiles[0]);
    }

    // Half of a pipe, open at the bottom, so the next one lies over it.
    private static void Tile(Sculpt sculpt, Vector3 foot, Vector3 half, int sides, Color color)
    {
        const float inner = 0.78f;
        Vector3 At(int step, float share, float z) => foot + new Vector3(Mathf.Cos(Mathf.Pi * step / sides) * half.X * share, Mathf.Sin(Mathf.Pi * step / sides) * half.Y * share, z);
        void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color paint)
        {
            var way = (b - a).Cross(d - a).Normalized();
            var (p, q, r, s) = (sculpt.Add(a, way, paint), sculpt.Add(b, way, paint), sculpt.Add(c, way, paint), sculpt.Add(d, way, paint));
            sculpt.Face(p, q, r);
            sculpt.Face(p, r, s);
        }
        for (var i = 0; i < sides; i++)
        {
            Side(At(i, 1, -half.Z), At(i + 1, 1, -half.Z), At(i + 1, 1, half.Z), At(i, 1, half.Z), color.Lightened(0.05f));
            Side(At(i + 1, inner, -half.Z), At(i, inner, -half.Z), At(i, inner, half.Z), At(i + 1, inner, half.Z), color.Darkened(0.35f));
            foreach (var end in (float[])[-1, 1])
            {
                var (first, last) = end > 0 ? (i, i + 1) : (i + 1, i);
                Side(At(first, 1, half.Z * end), At(last, 1, half.Z * end), At(last, inner, half.Z * end), At(first, inner, half.Z * end), color.Lightened(0.15f));
            }
        }
    }
}

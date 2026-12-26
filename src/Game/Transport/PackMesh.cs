using Godot;
using Terra.Game.Goods;
using Terra.Game.Land;

namespace Terra.Game.Transport;

/// <summary>The pack saddle of a donkey, from code: a thick cloth, a frame of wood, and a basket on each side.</summary>
internal static class PackMesh
{
    // The back of the donkey, from `art/animals/kinds/donkey.py`: its top, and half of its width.
    private const float Top = 1.02f;
    private const float Side = 0.225f;
    private const float Low = 0.46f;
    private const float High = 0.80f;

    public static readonly Bed[] Beds = [new(0.56f, 0.24f, 0.56f, 0, 0.58f, new(1, 1, 3), 0.40f), new(0.56f, 0.24f, 0.56f, 0, 0.58f, new(1, 1, 3), -0.40f)];

    private static readonly Color Cloth = new("a8472f");
    private static readonly Color Hem = new("d9b469");
    private static readonly Color Wood = new("8a5f3a");
    private static readonly Color Wicker = new("b98d52");
    private static readonly Color Rope = new("d8c59a");

    public static ArrayMesh Build()
    {
        var sculpt = new Sculpt();
        Blanket(sculpt);
        foreach (var z in (float[])[-0.2f, 0.2f])
        {
            // Two bars that cross over the back.
            foreach (var side in (float[])[-1, 1])
            {
                sculpt.Tube(new(side * (Side + 0.055f), 0.78f, z), new(side * -0.06f, Top + 0.13f, z), 0.024f, 0.022f, 5, Wood, Wood);
            }
        }
        foreach (var side in (float[])[-1, 1])
        {
            sculpt.Tube(new(side * (Side + 0.05f), 0.8f, -0.29f), new(side * (Side + 0.05f), 0.8f, 0.29f), 0.024f, 0.024f, 5, Wood, Wood);
            Basket(sculpt, side);
        }
        return sculpt.Build();
    }

    // It lies around the back, and its edges have another color.
    private static void Blanket(Sculpt sculpt)
    {
        const int steps = 10;
        static (Vector3 Out, Vector3 Way) At(int i)
        {
            var angle = Mathf.Pi * (-0.62f + (1.24f * i / steps));
            var way = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0);
            return (new(way.X * (Side + 0.025f), Top - 0.235f + (way.Y * 0.262f), 0), way);
        }
        for (var i = 0; i < steps; i++)
        {
            var ((a, m), (b, n)) = (At(i), At(i + 1));
            foreach (var (from, to, color) in ((float, float, Color)[])[(-0.36f, -0.31f, Hem), (-0.31f, 0.31f, Cloth), (0.31f, 0.36f, Hem)])
            {
                var shade = i is 0 or steps - 1 ? Hem : color;
                var (p, q, r, s) = (sculpt.Add(a with { Z = from }, m, shade), sculpt.Add(b with { Z = from }, n, shade), sculpt.Add(b with { Z = to }, n, shade), sculpt.Add(a with { Z = to }, m, shade));
                sculpt.Face(p, q, r);
                sculpt.Face(p, r, s);
            }
        }
    }

    private static void Basket(Sculpt sculpt, float side)
    {
        // Round corners: a long eight-sided ring that is wider at the top.
        (float X, float Z)[] corners = [(0.13f, -0.18f), (0.13f, 0.18f), (0.07f, 0.29f), (-0.07f, 0.29f), (-0.13f, 0.18f), (-0.13f, -0.18f), (-0.07f, -0.29f), (0.07f, -0.29f)];
        Vector3[] Ring(float y, float grow) => [.. corners.Select(at => new Vector3((side * 0.40f) + (at.X * grow), y, at.Z * grow))];
        var rows = ((float Y, float Grow, Color Color)[])[(Low, 0.86f, Wicker.Darkened(0.12f)), (0.57f, 0.95f, Wicker), (0.69f, 1.0f, Wicker.Darkened(0.08f)), (High - 0.035f, 1.03f, Wicker), (High, 1.10f, Wicker.Lightened(0.12f))];
        var middle = new Vector3(side * 0.40f, 0, 0);
        void Wall(Vector3[] low, Vector3[] high, Color color, float turn)
        {
            for (var i = 0; i < 8; i++)
            {
                var j = (i + 1) % 8;
                Vector3 Out(Vector3 at) => ((at - middle) with { Y = 0 }).Normalized() * turn;
                var (a, b, c, d) = (sculpt.Add(low[i], Out(low[i]), color), sculpt.Add(low[j], Out(low[j]), color), sculpt.Add(high[j], Out(high[j]), color), sculpt.Add(high[i], Out(high[i]), color));
                sculpt.Face(a, b, c);
                sculpt.Face(a, c, d);
            }
        }
        void Lid(Vector3[] ring, Vector3 way, Color color)
        {
            var heart = sculpt.Add(ring.Aggregate((a, b) => a + b) / 8, way, color);
            var edge = ring.Select(at => sculpt.Add(at, way, color)).ToArray();
            for (var i = 0; i < 8; i++)
            {
                sculpt.Face(heart, edge[i], edge[(i + 1) % 8]);
            }
        }
        for (var i = 0; i + 1 < rows.Length; i++)
        {
            Wall(Ring(rows[i].Y, rows[i].Grow), Ring(rows[i + 1].Y, rows[i + 1].Grow), rows[i].Color, 1);
        }
        Lid(Ring(Low, 0.86f), Vector3.Down, Wicker.Darkened(0.3f));
        Wall(Ring(0.56f, 0.88f), Ring(High, 1.0f), Wicker.Darkened(0.28f), -1);
        Lid(Ring(0.56f, 0.9f), Vector3.Up, Wicker.Darkened(0.35f));
        foreach (var z in (float[])[-0.13f, 0.13f])
        {
            sculpt.Tube(new(side * (Side + 0.05f), 0.82f, z), new(side * 0.29f, 0.70f, z), 0.014f, 0.014f, 4, Rope, Rope);
        }
    }
}

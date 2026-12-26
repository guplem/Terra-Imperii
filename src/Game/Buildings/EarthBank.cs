using Godot;
using Terra.Game.Land;

namespace Terra.Game.Buildings;

/// <summary>
/// The ground below a building of mud, straw or clay on a slope: earth that people heaped up and trod down. It is round and wide
/// at its foot, and no stone is cut for it. Later buildings stand on the stones of <see cref="Masonry"/>.
/// </summary>
internal static class EarthBank
{
    private const int Corners = 40;

    /// <summary>1 is an ellipse, and near 0 is a rectangle. The posts at the corners must stand on it.</summary>
    private const float Round = 0.32f;

    /// <summary>The bank goes so far out for each metre that it goes down.</summary>
    private const float Lean = 0.75f;

    // The tones of the trodden earth around it, so no edge shows.
    private static readonly Color Top = new("b98f62");
    private static readonly Color Foot = new("a07a4e");

    /// <summary>The bank in the space of the site, whose height is the floor.</summary>
    public static ArrayMesh Of(LandView land, Transform3D site, Rect2 ground)
    {
        var sculpt = new Sculpt();
        var (middle, half) = (ground.GetCenter(), ground.Size / 2);
        var rings = Enumerable.Range(0, Corners).Select(i =>
        {
            var turn = Mathf.Tau * i / Corners;
            var way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
            var rim = middle + (new Vector2(Mathf.Sign(way.X) * Mathf.Pow(Mathf.Abs(way.X), Round), Mathf.Sign(way.Y) * Mathf.Pow(Mathf.Abs(way.Y), Round)) * half);
            var uneven = 0.1f + (SoftNoise.Hash(i, 5, 431) * 0.14f);

            // A longer bank ends on other ground, so it looks two times.
            var foot = rim;
            for (var look = 0; look < 2; look++)
            {
                foot = rim + (way * (uneven + (Lean * Mathf.Max(0, -Under(foot)))));
            }
            var low = Mathf.Min(Under(foot) - 0.06f, -0.08f);
            return (Rim: At(rim, -0.012f), Bend: At(rim.Lerp(foot, 0.3f), low * 0.16f), Foot: At(foot, low), Way: new Vector3(way.X, 0, way.Y));
        }).ToArray();
        var top = sculpt.Add(At(middle, -0.012f), Vector3.Up, Top);
        for (var i = 0; i < Corners; i++)
        {
            var (a, b) = (rings[i], rings[(i + 1) % Corners]);
            sculpt.Face(top, Flat(a.Rim), Flat(b.Rim));
            Side(a.Rim, b.Rim, b.Bend, a.Bend, a.Way + (Vector3.Up * 2), Top, i);
            Side(a.Bend, b.Bend, b.Foot, a.Foot, a.Way + (Vector3.Up * 0.8f), Foot, i + Corners);
        }
        return sculpt.Build();

        float Under(Vector2 at)
        {
            var place = site * new Vector3(at.X, 0, at.Y);
            return land.HeightAt(place.X, place.Z) - site.Origin.Y;
        }

        static Vector3 At(Vector2 at, float height) => new(at.X, height, at.Y);

        int Flat(Vector3 at) => sculpt.Add(at, Vector3.Up, Top);

        void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 way, Color color, int number)
        {
            var shade = color.Darkened(SoftNoise.Hash(number, 2, 432) * 0.07f);
            var (p, q, r, s) = (sculpt.Add(a, way, shade), sculpt.Add(b, way, shade), sculpt.Add(c, way, shade), sculpt.Add(d, way, shade));
            sculpt.Face(p, q, r);
            sculpt.Face(p, r, s);
        }
    }
}

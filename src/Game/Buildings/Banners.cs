using Godot;
using Terra.Game.Land;
using Terra.Game.World;
using Terra.Play.Cities;

namespace Terra.Game.Buildings;

/// <summary>
/// The banners of a building: small cloths in the color of its city, that hang from a short bar and move a little in the
/// wind. The script of the model says where they hang (`Banner1`), so a building without such a place has none.
/// </summary>
internal sealed partial class Banners : Node3D
{
    /// <summary>The name of their places in a model.</summary>
    public const string Place = "Banner";

    private const float Wide = 0.58f;
    private const float Long = 1.08f;
    private const float Bar = 0.36f;

    // From the bar back to the wall.
    private const float Peg = 0.14f;
    private const int Folds = 6;

    private static readonly Color Light = new("f2ead6");
    private static readonly Color Wood = new("7a5836");
    private static readonly Color Bronze = new("d9a748");

    // The cities have few flags, and each one is the same in each city.
    private static readonly Dictionary<string, ArrayMesh> Cloths = [];

    private readonly List<MeshInstance3D> _cloths = [];
    private float _shown = -1;

    public Banners()
    {
    }

    public Banners(CityFlag flag, ModelPlaces places, Paints paints)
    {
        for (var i = 1; i <= places.Count(Place); i++)
        {
            var cloth = new MeshInstance3D
            {
                Mesh = ClothOf(flag),
                MaterialOverride = paints.Banner,
                Transform = places[$"{Place}{i}"].Orthonormalized(),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            _cloths.Add(cloth);
            AddChild(cloth);
        }

        // On a new site, they wait for the whole building, also in the first picture.
        Show(0);
    }

    /// <summary>How much of the points of the cloth show, from 0 to 1.</summary>
    public void Show(float shown)
    {
        // The first pictures of a city prepare the paint. Else the first banner stops the game for a moment.
        Visible = shown > 0 || WarmUp.IsOn;
        if (_shown == shown)
        {
            return;
        }
        _shown = shown;
        foreach (var cloth in _cloths)
        {
            cloth.SetInstanceShaderParameter("shown", shown);
        }
    }

    private static ArrayMesh ClothOf(CityFlag flag) => Cloths.TryGetValue(flag.Cloth, out var known) ? known : Cloths[flag.Cloth] = Sew(flag);

    // The flag turned down: its pole is the bar, so its form is at the low end.
    private static ArrayMesh Sew(CityFlag flag)
    {
        var sculpt = new Sculpt();
        sculpt.Tube(new(-Bar, 0, 0), new(Bar, 0, 0), 0.022f, 0.022f, 6, Wood, Wood);
        sculpt.Tube(new(0, 0, 0), new(0, 0, -Peg), 0.018f, 0.018f, 5, Wood, Wood);
        foreach (var side in (float[])[-1, 1])
        {
            sculpt.Tube(new(side * Bar, 0, 0), new(side * (Bar + 0.06f), 0, 0), 0.036f, 0.012f, 6, Bronze, Bronze);
        }
        double[] parts = [.. Enumerable.Range(0, Folds + 1).Select(i => (double)i / Folds).Concat(flag.Columns).Distinct().Order()];
        foreach (var side in (float[])[1, -1])
        {
            foreach (var (left, right) in flag.Rows.Zip(flag.Rows.Skip(1)))
            {
                foreach (var (high, low) in parts.Zip(parts.Skip(1)))
                {
                    // Each piece has its own points, so the edge of the figure is sharp.
                    var color = flag.IsLight((left + right) / 2, (high + low) / 2) ? Light : new Color(flag.Cloth);
                    int Add(double row, double along)
                    {
                        var down = (float)(along * flag.Length(row));
                        var fold = Mathf.Sin((float)row * 11f);
                        return sculpt.Add(
                            new(((float)row - 0.5f) * Wide, -down * Long, (fold * 0.02f * down) + (side * 0.006f)),
                            new Vector3(-Mathf.Cos((float)row * 11f) * 0.3f, 0.1f, 1) * side,
                            color.Darkened(0.05f * (1 - fold)),
                            down);
                    }
                    var (a, b, c, d) = (Add(left, high), Add(right, high), Add(left, low), Add(right, low));
                    sculpt.Face(a, b, c);
                    sculpt.Face(b, d, c);
                }
            }
        }
        return sculpt.Build();
    }
}

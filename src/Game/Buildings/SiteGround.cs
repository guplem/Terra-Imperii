using Godot;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Buildings;

/// <summary>
/// The ground of one building. The land is never flat, and the things of a yard need one floor. So trodden earth rises
/// softly from the land to the floor. On a slope, this is a bank for a hut of mud and straw, and a base of stones for all
/// later buildings. Feet, goods and animals stand on this ground too: see <see cref="HeightAt"/>.
/// </summary>
internal sealed class SiteGround
{
    // The bare earth that lies on the land is 25 mm high, and the lowest floors of the models are 20 mm over the ground.
    private const float OverLand = 0.05f;
    private const float Under = 0.005f;

    // Lower than this, earth is enough.
    private const float LeastStone = 0.45f;

    // How far the earth goes out: at least, and for each metre that it goes down.
    private const float Least = 0.3f;
    private const float Lean = 0.75f;
    private const float Bend = 0.4f;
    private const float Fall = 0.22f;

    // After its foot, the earth goes on over the land and ends in the grass.
    private const float End = 0.55f;

    // The land is made of flat pieces of two metres.
    private const float Look = 0.5f;

    private readonly Func<float, float, float> _land;
    private readonly YardForm _form;
    private readonly Transform3D _toSite;
    private readonly (Vector2 Bend, Vector2 Foot, float High, Vector2 Way)[] _earth;
    private readonly IReadOnlyList<(float Near, float High, float Ground, int Number)> _steps;
    private readonly float _door;

    /// <param name="land">The height of the land.</param>
    /// <param name="turned">The middle and the turn of the site. Its height does not count.</param>
    /// <param name="form">The form of the ground.</param>
    /// <param name="door">The place of the door on the site.</param>
    /// <param name="isOfEarth">Nobody cuts stones for it.</param>
    public SiteGround(Func<float, float, float> land, Transform3D turned, YardForm form, Vector3 door, bool isOfEarth)
    {
        (_land, _form, _door) = (land, form, door.X);
        var flat = turned with { Origin = turned.Origin with { Y = 0 } };
        float At(Vector2 place) => HighAt(flat, place);
        var all = Places(form.Square).Concat(Corners(flat, form.Square)).ToList();
        var own = all.Where(form.Holds).Concat(form.Rim).Select(At).ToList();
        (Floor, Drop) = (own.Max() + OverLand, own.Max() - own.Min());
        IsStone = !isOfEarth && Drop > LeastStone;
        if (IsStone)
        {
            Floor = Mathf.Max(Floor, all.Max(At) + OverLand);
        }
        Place = flat with { Origin = flat.Origin with { Y = Floor } };
        _toSite = Place.AffineInverse();
        _steps = IsStone ? Masonry.Steps(new(door.X, 0, form.Square.End.Y), Below) : [];
        _earth = IsStone ? [] : [.. form.Rim.Select(rim =>
        {
            var way = form.Middle.DirectionTo(rim);
            var foot = rim;
            for (var look = 0; look < 3; look++)
            {
                foot = rim + (way * (Least + (Lean * Mathf.Max(0, Floor - At(foot)))));
            }
            return (rim.Lerp(foot, Bend), foot, At(foot) - Floor + 0.03f, way);
        })];
    }

    /// <summary>The height of the floor.</summary>
    public float Floor { get; }

    /// <summary>How much higher the land is at one side than at the other one.</summary>
    public float Drop { get; }

    /// <summary>It is a base of stones, and not of earth.</summary>
    public bool IsStone { get; }

    /// <summary>The site, with the height of its floor.</summary>
    public Transform3D Place { get; }

    /// <summary>The cells of the land that a part of this ground can cover.</summary>
    public IEnumerable<Cell> Cells
    {
        get
        {
            var reach = IsStone ? _form.Square : _earth.Aggregate(_form.Square, (all, side) => all.Expand(side.Foot));
            reach = _steps.Count > 0 ? reach.Expand(new(_form.Middle.X, _steps[^1].Near + 1)) : reach;
            const float cell = SimLand.CellSize / 1000f;
            return Places(reach.Grow(Look)).Select(place => Place * new Vector3(place.X, 0, place.Y))
                .Select(place => new Cell(Mathf.FloorToInt(place.X / cell), Mathf.FloorToInt(place.Z / cell))).Distinct();
        }
    }

    /// <summary>The height below a foot in the world, or null where the land has nothing of this ground.</summary>
    public float? HeightAt(float x, float z)
    {
        var place = _toSite * new Vector3(x, 0, z);
        var at = new Vector2(place.X, place.Z);
        if (IsStone)
        {
            return _form.Square.HasPoint(at) ? Floor : StepAt(at);
        }
        var outside = _form.Outside(at, out var near, out var share);
        if (outside <= 0)
        {
            return Floor;
        }
        var (one, other) = (_earth[near], _earth[(near + 1) % _earth.Length]);
        var (from, to) = (_form.Rim[near], _form.Rim[(near + 1) % _earth.Length]);
        var part = outside / Mathf.Lerp(from.DistanceTo(one.Foot), to.DistanceTo(other.Foot), share);
        var low = Mathf.Lerp(one.High, other.High, share);
        return part >= 1 ? null : Floor + (low * (part < Bend ? part / Bend * Fall : Mathf.Lerp(Fall, 1, (part - Bend) / (1 - Bend))));
    }

    /// <summary>
    /// The place for the goods of people who build, on the site. A stack cannot lie half on the floor and half on the land,
    /// so it goes before the ground and beside the steps.
    /// </summary>
    /// <param name="stack">The usual place on the site.</param>
    /// <param name="half">Half of the ground below the stack.</param>
    public Transform3D Beside(Transform3D stack, Vector2 half)
    {
        const float air = 0.1f;
        const float farthest = 1.8f;
        var at = stack.Origin;
        if (_steps.Count > 0 && Mathf.Abs(at.X - _door) < Masonry.HalfStair + half.X + air)
        {
            at.X = _door + ((Masonry.HalfStair + half.X + air) * (at.X < _door ? -1 : 1));
        }
        while (at.Z < stack.Origin.Z + farthest && IsHigh(at.X - half.X, at.Z - half.Y, at.X + half.X))
        {
            at.Z += air;
        }
        return stack with { Origin = at };
    }

    // The ground is much higher than the land at one of these places before the building.
    private bool IsHigh(float left, float z, float right)
    {
        for (var i = 0; i <= 4; i++)
        {
            var place = Place * new Vector3(Mathf.Lerp(left, right, i / 4f), 0, z);
            if (HeightAt(place.X, place.Z) - _land(place.X, place.Z) > 0.2f)
            {
                return true;
            }
        }
        return false;
    }

    // Each foot asks in each picture, so it makes no garbage.
    private float? StepAt(Vector2 at)
    {
        if (Mathf.Abs(at.X - _door) < Masonry.HalfStair)
        {
            for (var i = 0; i < _steps.Count; i++)
            {
                if (at.Y >= _steps[i].Near && at.Y < _steps[i].Near + Masonry.Tread)
                {
                    return Floor + _steps[i].High;
                }
            }
        }
        return null;
    }

    /// <summary>The trodden earth in the space of the site. The alpha of a color says how far a point is inside, as in `Patch`.</summary>
    public (List<Vector3> Places, List<Color> Colors, List<int> Faces) Earth()
    {
        List<Vector3> places = [new(_form.Middle.X, -Under, _form.Middle.Y)];
        List<Color> colors = [Colors.White];
        List<int> faces = [];
        void Add(Vector2 at, float high, float inside)
        {
            places.Add(new(at.X, high, at.Y));
            colors.Add(new Color(1, 1, 1, inside));
        }
        for (var i = 0; i < _earth.Length; i++)
        {
            var (bend, foot, high, way) = _earth[i];
            var end = foot + (way * End);
            Add(_form.Rim[i], -Under, 1);

            // Low earth has a rough edge over the grass or over a field. A high bank has no holes.
            var bank = Mathf.SmoothStep(0.12f, 0.35f, -high);
            Add(bend, high * Fall, Mathf.Lerp(0.74f, 1, bank));
            Add(foot, high, Mathf.Lerp(0.5f, 0.8f, bank));
            Add(end, HighAt(Place, end) - Floor + 0.02f, 0.1f);
        }
        const int rings = 4;
        for (var i = 0; i < _earth.Length; i++)
        {
            var (a, b) = (1 + (i * rings), 1 + ((i + 1) % _earth.Length * rings));
            faces.AddRange([0, a, b]);
            for (var ring = 0; ring < rings - 1; ring++)
            {
                faces.AddRange([a + ring, a + ring + 1, b + ring, b + ring, a + ring + 1, b + ring + 1]);
            }
        }
        return (places, colors, faces);
    }

    /// <summary>The base of stones in the space of the site.</summary>
    public Land.Sculpt Stones() => Masonry.Base(_form.Square, _door, Below);

    // The stones go into the land.
    private float Below(float x, float z) => HighAt(Place, new(x, z)) - Floor - 0.35f;

    private float HighAt(Transform3D site, Vector2 at)
    {
        var place = site * new Vector3(at.X, 0, at.Y);
        return _land(place.X, place.Z);
    }

    // The highest points of the land are at the corners of its flat pieces.
    private static IEnumerable<Vector2> Corners(Transform3D site, Rect2 ground)
    {
        const float cell = SimLand.CellSize / 1000f;
        var reach = ground.Size.Length();
        var (middle, back) = (site * new Vector3(ground.GetCenter().X, 0, ground.GetCenter().Y), site.AffineInverse());
        for (var x = Mathf.Ceil((middle.X - reach) / cell) * cell; x < middle.X + reach; x += cell)
        {
            for (var z = Mathf.Ceil((middle.Z - reach) / cell) * cell; z < middle.Z + reach; z += cell)
            {
                var place = back * new Vector3(x, 0, z);
                if (ground.HasPoint(new(place.X, place.Z)))
                {
                    yield return new(place.X, place.Z);
                }
            }
        }
    }

    private static IEnumerable<Vector2> Places(Rect2 ground)
    {
        var (columns, rows) = (Mathf.CeilToInt(ground.Size.X / Look), Mathf.CeilToInt(ground.Size.Y / Look));
        for (var i = 0; i < (columns + 1) * (rows + 1); i++)
        {
            yield return ground.Position + (ground.Size * new Vector2((float)(i % (columns + 1)) / columns, (float)(i / (columns + 1)) / rows));
        }
    }
}

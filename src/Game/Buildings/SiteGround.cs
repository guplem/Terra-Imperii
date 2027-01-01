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
    private const float LeastStone = 0.8f;

    // How far the earth goes out: at least, and for each metre that it goes down.
    private const float Least = 0.3f;
    private const float Lean = 0.75f;
    private const float Bend = 0.4f;
    private const float Fall = 0.22f;

    // A house can stand wall to wall, so its earth goes only a little over its own cells. Nobody builds before the door.
    private const float Aside = 0.35f;
    private const float Before = 1.4f;
    private const float Steepest = 0.15f;

    // After its foot, the earth goes on over the land and ends in the grass.
    private const float End = 0.55f;

    private const float Air = 0.1f;
    private const float Farthest = 1.8f;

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
    /// <param name="cells">The size of the cells of the building, in metres.</param>
    public SiteGround(Func<float, float, float> land, Transform3D turned, YardForm form, Vector3 door, bool isOfEarth, Vector2 cells)
    {
        (_land, _form, _door) = (land, form, door.X);
        var flat = turned with { Origin = turned.Origin with { Y = 0 } };
        float At(Vector2 place) => HighAt(flat, place);
        var all = Places(form.Square).Concat(Corners(flat, form.Square)).ToList();
        var heights = all.Where(form.Holds).Concat(form.Rim).Select(At).ToList();
        (Floor, Drop) = (heights.Max() + OverLand, heights.Max() - heights.Min());
        IsStone = !isOfEarth && Drop > LeastStone;
        if (IsStone)
        {
            Floor = Mathf.Max(Floor, all.Max(At) + OverLand);
        }
        Place = flat with { Origin = flat.Origin with { Y = Floor } };
        _toSite = Place.AffineInverse();
        _steps = IsStone ? Masonry.Steps(new(door.X, 0, form.Square.End.Y), Below) : [];
        var own = new Rect2(-cells / 2, cells).GrowIndividual(Aside, Aside, Aside, Before);
        _earth = IsStone ? [] : [.. form.Rim.Select(rim =>
        {
            var way = form.Middle.DirectionTo(rim);
            var most = Mathf.Max(Steepest, Reach(own, rim, way));
            var foot = rim;
            for (var look = 0; look < 3; look++)
            {
                foot = rim + (way * Mathf.Min(most, Least + (Lean * Mathf.Max(0, Floor - At(foot)))));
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

    /// <summary>The edge of its floor and its foot on the land, as two rings in the world.</summary>
    public IReadOnlyList<Vector3[]> Rings
    {
        get
        {
            if (!IsStone)
            {
                return [[.. _form.Rim.Select(at => Place * new Vector3(at.X, 0, at.Y))], [.. _earth.Select(side => Place * new Vector3(side.Foot.X, side.High, side.Foot.Y))]];
            }
            var (low, high) = (_form.Square.Position, _form.Square.End);
            Vector3[] top = [.. new Vector2[] { low, new(high.X, low.Y), high, new(low.X, high.Y) }.Select(at => Place * new Vector3(at.X, 0, at.Y))];
            return [top, [.. top.Select(at => at with { Y = _land(at.X, at.Z) })]];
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
        if (_form.Outside(at, out var near, out _) <= 0)
        {
            return Floor;
        }

        // The same flat pieces as in `Earth`, else a foot would sink into a steep side.
        var (one, other) = (_earth[near], _earth[(near + 1) % _earth.Length]);
        var (from, to) = (High(_form.Rim[near], 0), High(_form.Rim[(near + 1) % _earth.Length], 0));
        var (bend, bendOf) = (High(one.Bend, one.High * Fall), High(other.Bend, other.High * Fall));
        var (foot, footOf) = (High(one.Foot, one.High), High(other.Foot, other.High));
        return Floor + (On(from, bend, to, at) ?? On(to, bend, bendOf, at) ?? On(bend, foot, bendOf, at) ?? On(bendOf, foot, footOf, at));

        static Vector3 High(Vector2 place, float high) => new(place.X, high, place.Y);
    }

    // The height of a flat piece at a place, or null beside it.
    private static float? On(Vector3 a, Vector3 b, Vector3 c, Vector2 at)
    {
        const float little = -1e-4f;
        var (toB, toC, to) = (new Vector2(b.X - a.X, b.Z - a.Z), new Vector2(c.X - a.X, c.Z - a.Z), new Vector2(at.X - a.X, at.Y - a.Z));
        var whole = toB.Cross(toC);
        if (Mathf.Abs(whole) < 1e-7f)
        {
            return null;
        }
        var (second, third) = (to.Cross(toC) / whole, toB.Cross(to) / whole);
        return second < little || third < little || second + third > 1 - little ? null : a.Y + (second * (b.Y - a.Y)) + (third * (c.Y - a.Y));
    }

    /// <summary>
    /// The places for the goods of people who build, on the site. A stack cannot lie half on the floor and half on the
    /// land, so it goes before the ground and beside the steps, and never into another stack.
    /// </summary>
    /// <param name="stacks">The usual places on the site, and half of the ground below each one.</param>
    public Vector3[] Beside(IReadOnlyList<(Vector3 At, Vector2 Half)> stacks)
    {
        var places = stacks.Select(stack => stack.At).ToArray();
        if (_steps.Count > 0 && stacks.Any(stack => Mathf.Abs(stack.At.X - _door) < Masonry.HalfStair + stack.Half.X + Air))
        {
            // The first one takes its nearer side. Each next one goes on where there is more room.
            var free = (Left: _door - Masonry.HalfStair, Right: _door + Masonry.HalfStair);
            foreach (var i in Enumerable.Range(0, places.Length).OrderBy(i => Mathf.Abs(places[i].X - _door)))
            {
                var wide = stacks[i].Half.X;
                var (left, right) = (Mathf.Min(places[i].X, free.Left - Air - wide), Mathf.Max(places[i].X, free.Right + Air + wide));
                var (over, beyond) = (_form.Square.Position.X - (left - wide), right + wide - _form.Square.End.X);
                var goesLeft = Mathf.Max(over, 0) + (places[i].X - left) < Mathf.Max(beyond, 0) + (right - places[i].X);
                places[i].X = goesLeft ? left : right;
                free = goesLeft ? (left - wide, free.Right) : (free.Left, right + wide);
            }
        }

        // All of them go forward together, so they stay beside each other.
        var ahead = 0f;
        while (ahead < Farthest && places.Where((at, i) => IsHigh(at.X - stacks[i].Half.X, at.Z + ahead - stacks[i].Half.Y, at.X + stacks[i].Half.X)).Any())
        {
            ahead += Air;
        }
        return [.. places.Select(at => at with { Z = at.Z + ahead })];
    }

    // How far a way goes from a place in a rectangle to its edge.
    private static float Reach(Rect2 inside, Vector2 from, Vector2 way) => Mathf.Min(
        Mathf.Abs(way.X) < 1e-4f ? float.MaxValue : ((way.X > 0 ? inside.End.X : inside.Position.X) - from.X) / way.X,
        Mathf.Abs(way.Y) < 1e-4f ? float.MaxValue : ((way.Y > 0 ? inside.End.Y : inside.Position.Y) - from.Y) / way.Y);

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
            Add(_form.Rim[i], -Under, 1);

            // Low earth has a rough edge over the grass or over a field. A high bank has no holes.
            var bank = Mathf.SmoothStep(0.12f, 0.35f, -high);
            var end = foot + (way * Mathf.Lerp(End, End / 2, bank));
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
    public Land.Sculpt Stones() => Masonry.Base(_form.Square, _door, Below, _form.Tone);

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

using Godot;

namespace Terra.Game.Land;

/// <summary>
/// Collects points and faces, and makes a low poly mesh of them. The alpha of a color says how much the point is a
/// leaf (1) or hard (0). The first UV value says how much the wind moves the point.
/// </summary>
internal sealed class Sculpt
{
    private static readonly (Vector3[] Points, int[] Faces)[] Balls = [Ball(0), Ball(1), Ball(2)];

    private readonly List<Vector3> _points = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _colors = [];
    private readonly List<Vector2> _sway = [];
    private readonly List<int> _faces = [];

    // The points of flat shapes that always look at the camera: see `Flat`.
    private readonly Dictionary<int, Vector4> _flat = [];

    /// <summary>The mark of a leaf with no other mark. The shader of the plants says what each mark means.</summary>
    public float LeafMark { get; set; }

    public IReadOnlyList<Vector3> Points => _points;

    public IReadOnlyList<Vector3> Normals => _normals;

    public IReadOnlyList<Color> Colors => _colors;

    /// <summary>Three numbers of points for each face.</summary>
    public IReadOnlyList<int> Faces => _faces;

    /// <summary>How much the wind moves a point.</summary>
    public float SwayOf(int point) => _sway[point].X;

    public int Add(Vector3 point, Vector3 normal, Color color, float sway = 0, float mark = 0)
    {
        _points.Add(point);
        _normals.Add(normal.Normalized());
        _colors.Add(color);
        _sway.Add(new(sway, mark == 0 && color.A > 0 ? LeafMark : mark));
        return _points.Count - 1;
    }

    /// <summary>
    /// A shape with few triangles for a thing that is some pixels high: the outline of a round body, seen from each side. The
    /// shader of the plants puts each point on the outline that the camera sees, so it never looks flat.
    /// </summary>
    /// <param name="corners">
    /// The middle of the body at each corner, and the way from there to the outline: right and up, with a length of 1.
    /// </param>
    /// <param name="wide">Half of the width of the body.</param>
    /// <param name="high">Half of its height. With 0, a corner goes only to the side, so the shape is a board.</param>
    /// <param name="paint">The color and the sway of a corner.</param>
    public void Flat(IReadOnlyList<(Vector3 Middle, Vector2 Way)> corners, float wide, float high, Func<Vector2, (Color Color, float Sway)> paint)
    {
        var first = _points.Count;
        foreach (var (middle, way) in corners)
        {
            var (color, sway) = paint(way);
            _flat[Add(middle, Vector3.Back, color, sway)] = new(way.X, way.Y, wide, high);
        }
        for (var i = 2; i < corners.Count; i++)
        {
            _faces.AddRange([first, first + i, first + i - 1]);
        }
    }

    /// <summary>Adds a face. It turns the face to the side of its normals.</summary>
    public void Face(int a, int b, int c)
    {
        var side = (_points[b] - _points[a]).Cross(_points[c] - _points[a]);
        var away = side.Dot(_normals[a] + _normals[b] + _normals[c]) > 0;
        _faces.AddRange(away ? [a, c, b] : [a, b, c]);
    }

    /// <summary>
    /// A round shape with bumps. <paramref name="paint"/> gives the color, normal and sway of a point. A face is
    /// left out when <paramref name="hidden"/> is true for its three points.
    /// </summary>
    public void Lump(
        Vector3 center,
        Vector3 radius,
        int detail,
        float bumps,
        int seed,
        Func<Vector3, Vector3, (Color Color, Vector3 Normal, float Sway)> paint,
        Func<Vector3, bool>? hidden = null)
    {
        var (points, faces) = Balls[detail];
        var turn = new Basis(Vector3.Up, seed * 1.7f) * new Basis(Vector3.Right, seed * 0.9f);
        var first = _points.Count;
        var inside = new bool[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            var way = turn * points[i];
            var bump = 1 + ((SoftNoise.Hash(i, seed, 100) - 0.5f) * 2 * bumps);
            var point = center + (way * radius * bump);
            var (color, normal, sway) = paint(point, (way / radius).Normalized());
            Add(point, normal, color, sway);
            inside[i] = hidden?.Invoke(point) ?? false;
        }
        for (var i = 0; i < faces.Length; i += 3)
        {
            if (!(inside[faces[i]] && inside[faces[i + 1]] && inside[faces[i + 2]]))
            {
                Face(first + faces[i], first + faces[i + 1], first + faces[i + 2]);
            }
        }
    }

    /// <summary>A branch or a trunk with open ends.</summary>
    public void Tube(Vector3 from, Vector3 to, float bottom, float top, int sides, Color low, Color high, float sway = 0)
    {
        var along = (to - from).Normalized();
        var side = along.Cross(Mathf.Abs(along.X) > 0.8f ? Vector3.Forward : Vector3.Right).Normalized();
        var first = _points.Count;
        for (var i = 0; i <= sides; i++)
        {
            var way = side.Rotated(along, Mathf.Tau * i / sides);
            Add(from + (way * bottom), way, low);
            Add(to + (way * top), way, high, sway);
        }
        for (var i = first; i < first + (sides * 2); i += 2)
        {
            Face(i, i + 1, i + 2);
            Face(i + 1, i + 3, i + 2);
        }
    }

    /// <summary>Gives each point that is there now another color.</summary>
    public void Tone(Func<Color, Color> paint)
    {
        for (var i = 0; i < _colors.Count; i++)
        {
            _colors[i] = paint(_colors[i]);
        }
    }

    /// <summary>Moves each point, then paints it again from its new place.</summary>
    public Sculpt Moved(Func<Vector3, Vector3> move, Func<Vector3, Color> paint)
    {
        for (var i = 0; i < _points.Count; i++)
        {
            _points[i] = move(_points[i]);
            _colors[i] = paint(_points[i]);
        }
        return this;
    }

    /// <summary>The hard part of the shape up to a height: the foot of a tree, for example. The faces end exactly there.</summary>
    public Sculpt Below(float height)
    {
        const float hard = 0.04f;
        var foot = new Sculpt();
        for (var i = 0; i < _faces.Count; i += 3)
        {
            int[] face = [_faces[i], _faces[i + 1], _faces[i + 2]];
            if (face.Any(point => _colors[point].A >= hard))
            {
                continue;
            }
            List<int> kept = [];
            for (var j = 0; j < 3; j++)
            {
                var (a, b) = (face[j], face[(j + 1) % 3]);
                var (isIn, isNextIn) = (_points[a].Y <= height, _points[b].Y <= height);
                if (isIn)
                {
                    kept.Add(foot.Add(_points[a], _normals[a], _colors[a]));
                }
                if (isIn != isNextIn)
                {
                    var part = (height - _points[a].Y) / (_points[b].Y - _points[a].Y);
                    kept.Add(foot.Add(_points[a].Lerp(_points[b], part), _normals[a].Lerp(_normals[b], part), _colors[a].Lerp(_colors[b], part)));
                }
            }
            for (var j = 2; j < kept.Count; j++)
            {
                foot.Face(kept[0], kept[j - 1], kept[j]);
            }
        }
        return foot;
    }

    public ArrayMesh Build()
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = _sway.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = _faces.ToArray();
        var mesh = new ArrayMesh();
        Mesh.ArrayFormat more = 0;
        if (_flat.Count > 0)
        {
            arrays[(int)Mesh.ArrayType.Custom0] = Enumerable.Range(0, _points.Count)
                .Select(point => _flat.GetValueOrDefault(point)).SelectMany(flat => (float[])[flat.X, flat.Y, flat.Z, flat.W]).ToArray();
            more = (Mesh.ArrayFormat)((int)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        }
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: more);
        return mesh;
    }

    // A ball of 20 equal triangles. Each level of detail cuts a triangle into four.
    private static (Vector3[] Points, int[] Faces) Ball(int detail)
    {
        const float gold = 1.618034f;
        List<Vector3> points =
        [
            new(-1, gold, 0), new(1, gold, 0), new(-1, -gold, 0), new(1, -gold, 0),
            new(0, -1, gold), new(0, 1, gold), new(0, -1, -gold), new(0, 1, -gold),
            new(gold, 0, -1), new(gold, 0, 1), new(-gold, 0, -1), new(-gold, 0, 1),
        ];
        List<int> faces =
        [
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        ];
        for (var level = 0; level < detail; level++)
        {
            var middles = new Dictionary<(int, int), int>();
            int Middle(int a, int b)
            {
                var key = (Math.Min(a, b), Math.Max(a, b));
                if (!middles.TryGetValue(key, out var middle))
                {
                    middles[key] = middle = points.Count;
                    points.Add((points[a].Normalized() + points[b].Normalized()) / 2);
                }
                return middle;
            }
            List<int> smaller = [];
            for (var i = 0; i < faces.Count; i += 3)
            {
                var (a, b, c) = (faces[i], faces[i + 1], faces[i + 2]);
                var (ab, bc, ca) = (Middle(a, b), Middle(b, c), Middle(c, a));
                smaller.AddRange([a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca]);
            }
            faces = smaller;
        }
        return ([.. points.Select(point => point.Normalized())], [.. faces]);
    }
}

using Godot;

namespace Terra.Game.Life;

/// <summary>One cross section of a round body, at `Z`. `Wide`, `Up` and `Down` go from its middle at the height `Y`.</summary>
internal readonly record struct Ring(float Z, float Y, float Wide, float Up, float Down);

/// <summary>
/// The smooth body of a small animal, in one mesh. It looks to -Z. Each point has two places, and the shader moves it
/// from the first to the second: a wing opens, and a leg comes out. The first UV value says how far a point of a wing
/// is from the shoulder, and the second one is the mark of its part.
/// </summary>
internal sealed class Shape
{
    private readonly List<Vector3> _points = [];
    private readonly List<Vector3> _others = [];
    private readonly List<Color> _colors = [];
    private readonly List<Vector2> _marks = [];
    private readonly List<int> _faces = [];

    /// <summary>The mark of the points that come next.</summary>
    public float Mark { get; set; }

    public int Add(Vector3 point, Color color, Vector3? other = null, float reach = 0)
    {
        _points.Add(point);
        _others.Add(other ?? point);
        _colors.Add(color);
        _marks.Add(new(reach, Mark));
        return _points.Count - 1;
    }

    /// <summary>Adds a face whose front looks along `front`.</summary>
    public void Face(int a, int b, int c, Vector3 front) =>
        _faces.AddRange((_points[b] - _points[a]).Cross(_points[c] - _points[a]).Dot(front) > 0 ? [a, c, b] : [a, b, c]);

    public void Quad(int a, int b, int c, int d, Vector3 front)
    {
        Face(a, b, c, front);
        Face(a, c, d, front);
    }

    /// <summary>A round body along Z. The rings are its measures, and between them it is smooth.</summary>
    /// <param name="rings">From the nose to the tail.</param>
    /// <param name="sides">The points of one cross section.</param>
    /// <param name="steps">The cross sections between two rings.</param>
    /// <param name="paint">The color of a point: its place, and how much it looks up (from -1 to 1).</param>
    public void Body(Ring[] rings, int sides, int steps, Func<Vector3, float, Color> paint)
    {
        var first = _points.Count;
        var count = ((rings.Length - 1) * steps) + 1;
        for (var i = 0; i < count; i++)
        {
            var ring = Between(rings, (float)i / steps);
            for (var j = 0; j < sides; j++)
            {
                var turn = Mathf.Tau * j / sides;
                var (side, up) = (Mathf.Sin(turn), Mathf.Cos(turn));
                var point = new Vector3(side * ring.Wide, ring.Y + (up * (up > 0 ? ring.Up : ring.Down)), ring.Z);
                Add(point, paint(point, up));
            }
        }
        for (var i = 0; i < count - 1; i++)
        {
            for (var j = 0; j < sides; j++)
            {
                var (a, b) = (first + (i * sides) + j, first + (i * sides) + ((j + 1) % sides));
                var turn = Mathf.Tau * (j + 0.5f) / sides;
                Quad(a, b, b + sides, a + sides, new(Mathf.Sin(turn), Mathf.Cos(turn), 0));
            }
        }
    }

    /// <summary>A fin: thick in the middle and sharp at both edges.</summary>
    /// <param name="stations">From the body to the end: the front edge, the back edge, and half of the thickness.</param>
    /// <param name="side">The direction of the thickness.</param>
    /// <param name="color">The color.</param>
    public void Fin((Vector3 Front, Vector3 Back, float Thick)[] stations, Vector3 side, Color color)
    {
        var first = _points.Count;
        foreach (var (front, back, thick) in stations)
        {
            var middle = front.Lerp(back, 0.4f);
            foreach (var point in (Vector3[])[front, middle + (side * thick), back, middle - (side * thick)])
            {
                Add(point, color);
            }
        }
        for (var i = 0; i < stations.Length - 1; i++)
        {
            for (var j = 0; j < 4; j++)
            {
                var (a, b) = (first + (i * 4) + j, first + (i * 4) + ((j + 1) % 4));
                Quad(a, b, b + 4, a + 4, j < 2 ? side : -side);
            }
        }
    }

    public ArrayMesh Build()
    {
        var (normals, otherNormals) = (Normals(_points), Normals(_others));
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = _marks.ToArray();
        arrays[(int)Mesh.ArrayType.Custom0] = _others.SelectMany(at => (float[])[at.X, at.Y, at.Z]).ToArray();
        arrays[(int)Mesh.ArrayType.Custom1] = otherNormals.SelectMany(at => (float[])[at.X, at.Y, at.Z]).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = _faces.ToArray();
        var mesh = new ArrayMesh();
        const Mesh.ArrayFormat three = (Mesh.ArrayFormat)(int)Mesh.ArrayCustomFormat.RgbFloat;
        mesh.AddSurfaceFromArrays(
            Mesh.PrimitiveType.Triangles, arrays,
            flags: (Mesh.ArrayFormat)(((int)three << (int)Mesh.ArrayFormat.FormatCustom0Shift) | ((int)three << (int)Mesh.ArrayFormat.FormatCustom1Shift)));
        return mesh;
    }

    /// <summary>The measures of a body between two rings. The line through all rings has no corner.</summary>
    public static Ring Between(Ring[] rings, float at)
    {
        var i = Math.Clamp((int)at, 0, rings.Length - 2);
        var part = at - i;
        var (a, b, c, d) = (rings[Math.Max(i - 1, 0)], rings[i], rings[i + 1], rings[Math.Min(i + 2, rings.Length - 1)]);
        float Of(Func<Ring, float> value) => Mathf.CubicInterpolate(value(b), value(c), value(a), value(d), part);
        return new(Of(ring => ring.Z), Of(ring => ring.Y), Mathf.Max(Of(ring => ring.Wide), 0), Mathf.Max(Of(ring => ring.Up), 0), Mathf.Max(Of(ring => ring.Down), 0));
    }

    private Vector3[] Normals(List<Vector3> points)
    {
        var normals = new Vector3[points.Count];
        for (var i = 0; i < _faces.Count; i += 3)
        {
            var (a, b, c) = (_faces[i], _faces[i + 1], _faces[i + 2]);
            var front = (points[c] - points[a]).Cross(points[b] - points[a]);
            normals[a] += front;
            normals[b] += front;
            normals[c] += front;
        }
        return [.. normals.Select(normal => normal.LengthSquared() > 0 ? normal.Normalized() : Vector3.Up)];
    }
}

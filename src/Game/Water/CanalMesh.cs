using Godot;
using Terra.Game.Land;
using Terra.Play.Water;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Game.Water;

/// <summary>The ditch with its banks, and the water in it, for some cells.</summary>
internal static class CanalMesh
{
    /// <summary>The small squares on each side of a cell.</summary>
    private const int Steps = 8;
    private const float Cell = Relief.Cell;

    // In the picture of a button, the water is so far below the ground, in millimetres.
    private const int Bank = 200;

    /// <param name="shape">All canals.</param>
    /// <param name="cells">The cells to cover, also the ones beside the ditch.</param>
    /// <param name="ground">The height of the ground at a place.</param>
    /// <param name="roads">The cells of the roads. No bank stands on them.</param>
    /// <param name="sites">Where people still dig. The strip of earth there lies over the bank.</param>
    /// <param name="now">The clock of <see cref="ChannelTimes"/>.</param>
    public static (ArrayMesh Banks, ArrayMesh Water) Make(ChannelShape shape, IEnumerable<Cell> cells, Func<float, float, float> ground, HashSet<Cell> roads, HashSet<Cell> sites, float now = 0)
    {
        var (banks, water) = (new Sheet(), new Sheet());
        // Up to four squares share a corner, and the search of its line is the slow part.
        var known = new Dictionary<(int, int), ChannelPoint?>();
        Span<int> bank = stackalloc int[4];
        Span<int> wave = stackalloc int[4];
        foreach (var cell in cells)
        {
            for (var i = 0; i < Steps * Steps; i++)
            {
                var (column, row) = ((cell.C * Steps) + (i % Steps), (cell.R * Steps) + (i / Steps));
                ReadOnlySpan<(int, int)> corners = [(column, row), (column + 1, row), (column, row + 1), (column + 1, row + 1)];
                var (nearest, isWet) = (double.MaxValue, true);
                for (var corner = 0; corner < 4; corner++)
                {
                    var (x, z) = (corners[corner].Item1 * Cell / Steps, corners[corner].Item2 * Cell / Steps);
                    if (!known.TryGetValue(corners[corner], out var found))
                    {
                        known[corners[corner]] = found = shape.At(x, z);
                    }
                    if (found is not { } point)
                    {
                        (nearest, isWet) = (double.MaxValue, false);
                        break;
                    }
                    var high = ground(x, z);
                    nearest = Math.Min(nearest, point.Side);
                    isWet &= point.HasWater;
                    var height = (float)ChannelShape.HeightOf(point, high);
                    if (IsOn(roads, corners[corner]))
                    {
                        height = Math.Min(height, high - 0.04f);
                    }
                    if (IsOn(sites, corners[corner]))
                    {
                        height = Math.Min(height, high);
                    }
                    // An old moment beside a new one would be a jump, so each one that is over counts as just over.
                    var (dug, wet) = ((float)Math.Max(point.DugSince, now - ChannelClock.DigSeconds), (float)Math.Max(point.WetSince, now - ChannelClock.FillSeconds));
                    var level = (float)point.Level;
                    bank[corner] = banks.Point(corners[corner], new(x, height, z), new((float)point.Side, height - level), new(dug, high - height, wet, point.HasWater ? 1 : 0));
                    wave[corner] = water.Point(corners[corner], new(x, level, z), new((float)point.FlowX, (float)point.FlowZ), new(wet, level - height, (float)point.Side, (float)point.Own));
                }
                if (nearest < ChannelShape.Edge)
                {
                    banks.Square(bank);
                }
                // The water goes a little into the wall, so nobody sees its edge.
                if (isWet && nearest < ChannelShape.Cut)
                {
                    water.Square(wave);
                }
            }
        }
        return (banks.Build(), water.Build());
    }

    // Also a corner on the border of one of the cells.
    private static bool IsOn(HashSet<Cell> cells, (int Column, int Row) corner)
    {
        static int At(int step) => Mathf.FloorToInt(step / (float)Steps);
        var (column, row) = corner;
        return cells.Count > 0
            && (cells.Contains(new(At(column), At(row))) || cells.Contains(new(At(column - 1), At(row)))
                || cells.Contains(new(At(column), At(row - 1))) || cells.Contains(new(At(column - 1), At(row - 1))));
    }

    /// <summary>A short ditch for the picture of a button.</summary>
    public static Node3D Photo(ShaderMaterial[] materials)
    {
        Cell[] cells = [.. Enumerable.Range(-1, 3).Select(r => new Cell(0, r))];
        var shape = new ChannelShape(null, cells.ToDictionary(cell => cell, _ => new Channel(-Bank, true)));
        var around = cells.SelectMany(cell => new[] { cell with { C = -1 }, cell, cell with { C = 1 } });
        var (banks, water) = Make(shape, around, (_, _) => 0, [], []);
        var node = new Node3D();
        node.AddChild(new MeshInstance3D { Mesh = banks, MaterialOverride = materials[0] });
        node.AddChild(new MeshInstance3D { Mesh = water, MaterialOverride = materials[1] });
        return node;
    }

    // Points that squares share, so that the light goes softly over them.
    private sealed class Sheet
    {
        private readonly Dictionary<(int, int), int> _known = [];
        private readonly List<Vector3> _points = [];
        private readonly List<Vector2> _values = [];
        private readonly List<float> _more = [];
        private readonly List<int> _faces = [];

        public int Point((int, int) at, Vector3 place, Vector2 value, Vector4 more)
        {
            if (!_known.TryGetValue(at, out var number))
            {
                _known[at] = number = _points.Count;
                _points.Add(place);
                _values.Add(value);
                _more.AddRange([more.X, more.Y, more.Z, more.W]);
            }
            return number;
        }

        // The same diagonal as the ground, else the ground comes through.
        public void Square(ReadOnlySpan<int> corners) =>
            _faces.AddRange([corners[0], corners[1], corners[2], corners[1], corners[3], corners[2]]);

        public ArrayMesh Build()
        {
            var mesh = new ArrayMesh();
            if (_faces.Count == 0)
            {
                return mesh;
            }
            var normals = new Vector3[_points.Count];
            for (var i = 0; i < _faces.Count; i += 3)
            {
                var (a, b, c) = (_points[_faces[i]], _points[_faces[i + 1]], _points[_faces[i + 2]]);
                var way = (c - a).Cross(b - a);
                for (var j = 0; j < 3; j++)
                {
                    normals[_faces[i + j]] += way;
                }
            }
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = normals.Select(way => way == Vector3.Zero ? Vector3.Up : way.Normalized()).ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = _values.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _faces.ToArray();
            arrays[(int)Mesh.ArrayType.Custom0] = _more.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
            return mesh;
        }
    }
}

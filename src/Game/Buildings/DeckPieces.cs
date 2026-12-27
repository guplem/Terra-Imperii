using Godot;
using Terra.Play.Build;

namespace Terra.Game.Buildings;

/// <summary>Where a point of a bridge is in the world.</summary>
/// <param name="lateral">Metres from the middle line. The right side of a person who walks to the other end is negative.</param>
/// <param name="along">Metres from the front end.</param>
/// <param name="high">Metres over the floor.</param>
internal delegate Vector3 DeckPlace(float lateral, float along, float high);

/// <summary>
/// The pieces of the model of a bridge. A piece goes from z = 0 to its length, with the floor at y = 0. A bridge
/// stretches them and bends them, so one model fits each river.
/// </summary>
internal sealed class DeckPieces
{
    private static readonly Dictionary<string, DeckPieces> Known = [];

    private readonly Dictionary<string, (Vector3[] Points, Vector3[] Normals, Color[] Colors, int[] Faces)> _pieces = [];

    // The triangles of each stone, for the pieces of a bridge of stone.
    private readonly Dictionary<(string Name, DeckPart Part), Dictionary<int, int[]>> _stones = [];

    private DeckPieces(string name)
    {
        var scene = GD.Load<PackedScene>($"res://Buildings/Models/{name}.glb").Instantiate<Node3D>();
        foreach (var piece in scene.GetChildren().OfType<MeshInstance3D>())
        {
            var arrays = piece.Mesh.SurfaceGetArrays(0);
            _pieces[piece.Name] = (
                arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array(), arrays[(int)Mesh.ArrayType.Normal].AsVector3Array(),
                arrays[(int)Mesh.ArrayType.Color].AsColorArray(), arrays[(int)Mesh.ArrayType.Index].AsInt32Array());
        }
        scene.Free();
    }

    public static DeckPieces Of(string name) => Known.TryGetValue(name, out var pieces) ? pieces : Known[name] = new(name);

    public bool Has(string name) => _pieces.ContainsKey(name);

    // The corners of one stone, or of nothing when the piece has no such stone.
    private int[] FacesOf(string name, DeckPart part, int number)
    {
        if (!_stones.TryGetValue((name, part), out var stones))
        {
            var (points, _, _, faces) = _pieces[name];
            var middles = Stones.MiddleOfEach([.. faces.Select(face => points[face])]);
            _stones[(name, part)] = stones = Enumerable.Range(0, middles.Length)
                .GroupBy(i => ArchStones.NumberAt(part, new(middles[i].X, middles[i].Y, middles[i].Z)))
                .ToDictionary(group => group.Key, group => group.SelectMany(i => faces.AsSpan(i * 3, 3).ToArray()).ToArray());
        }
        return stones.GetValueOrDefault(number, []);
    }

    /// <summary>The names of the variants, such as "Floor1" to "Floor3" for "Floor".</summary>
    public string Pick(string name, int number)
    {
        var count = 0;
        while (_pieces.ContainsKey($"{name}{count + 1}"))
        {
            count++;
        }
        return count == 0 ? name : $"{name}{Mathf.PosMod(number, count) + 1}";
    }

    /// <summary>Collects pieces for one mesh.</summary>
    public sealed class Weld(DeckPieces pieces, DeckPlace place)
    {
        private readonly List<Vector3> _points = [];
        private readonly List<Vector3> _normals = [];
        private readonly List<Color> _colors = [];
        private readonly List<int> _faces = [];

        /// <summary>Says if a face belongs to the mesh, from its place: to the side, and along the bridge. Null takes all.</summary>
        public Func<float, float, bool>? IsPart { get; init; }

        /// <summary>The mesh has only this stone or log of each piece. Null takes all.</summary>
        public (DeckPart Part, int Number)? Only { get; init; }

        /// <summary>Lays a piece along the bridge. With an end before the start, the piece turns around.</summary>
        /// <param name="name">The piece.</param>
        /// <param name="from">Where its start is, in metres from the front end.</param>
        /// <param name="to">Where its end is.</param>
        /// <param name="length">The length of the piece in the model.</param>
        public void Lay(string name, float from, float to, float length)
        {
            var turn = Mathf.Sign(to - from);
            var stretch = (to - from) / length;
            Add(name, point => place(point.X * turn, from + (point.Z * stretch), point.Y), turn, true, at => (at.X * turn, from + (at.Z * stretch)));
        }

        /// <summary>Puts a piece that stands upright, such as a post. It keeps its form.</summary>
        public void Stand(string name, float along, int turn)
        {
            var foot = place(0, along, 0);
            var (side, ahead) = (place(1, along, 0) - foot, place(0, along + 0.1f, 0) - foot);
            (side, ahead) = ((side with { Y = 0 }).Normalized() * turn, (ahead with { Y = 0 }).Normalized() * turn);
            Add(name, point => foot + (side * point.X) + (ahead * point.Z) + (Vector3.Up * point.Y), turn, false, at => (at.X * turn, along + (at.Z * turn)));
        }

        public ArrayMesh Build()
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _faces.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }

        private void Add(string name, Func<Vector3, Vector3> move, int turn, bool isBent, Func<Vector3, (float Lateral, float Along)> onBridge)
        {
            var (points, normals, colors, all) = pieces._pieces[name];
            var faces = Only is { } only ? pieces.FacesOf(name, only.Part, only.Number) : all;
            var zero = place(0, 0, 0);
            var side = (place(1, 0, 0) - zero) with { Y = 0 };
            var ahead = side.Cross(Vector3.Up);
            var known = new int[points.Length];
            int Corner(int i)
            {
                if (known[i] > 0)
                {
                    return known[i] - 1;
                }
                _points.Add(move(points[i]));
                var normal = (side * normals[i].X * turn) + (Vector3.Up * normals[i].Y) + (ahead * normals[i].Z * turn);
                if (isBent)
                {
                    // A floor that rises leans its surfaces back.
                    var rise = (move(points[i] + new Vector3(0, 0, 0.05f)).Y - move(points[i] - new Vector3(0, 0, 0.05f)).Y) / 0.1f * turn;
                    normal -= ahead * normals[i].Y * rise;
                }
                _normals.Add(normal.Normalized());
                _colors.Add(colors[i]);
                return (known[i] = _points.Count) - 1;
            }
            for (var i = 0; i < faces.Length; i += 3)
            {
                var (lateral, along) = onBridge((points[faces[i]] + points[faces[i + 1]] + points[faces[i + 2]]) / 3);
                if (IsPart?.Invoke(lateral, along) ?? true)
                {
                    _faces.AddRange([Corner(faces[i]), Corner(faces[i + 1]), Corner(faces[i + 2])]);
                }
            }
        }
    }
}

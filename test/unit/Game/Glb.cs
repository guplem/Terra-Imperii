using System.Text.Json;
using Godot;

namespace Terra.Game.Tests;

/// <summary>Reads the triangles of a model file without the engine.</summary>
internal sealed class Glb
{
    private readonly byte[] _bytes;
    private readonly JsonElement _root;
    private readonly int _data;

    public Glb(string name, string of = "Buildings")
    {
        _bytes = File.ReadAllBytes(Path.Combine(FolderOf(of), $"{name}.glb"));
        var length = BitConverter.ToInt32(_bytes, 12);
        _root = JsonDocument.Parse(_bytes.AsMemory(20, length)).RootElement;
        _data = 28 + length;
    }

    /// <summary>The names of all model files, such as "egypt/house".</summary>
    public static IEnumerable<string> Names =>
        Directory.EnumerateFiles(FolderOf("Buildings"), "*.glb", SearchOption.AllDirectories).Select(file => Path.ChangeExtension(Path.GetRelativePath(FolderOf("Buildings"), file), null).Replace('\\', '/')).Order();

    /// <summary>The markers with their turns, such as "Store".</summary>
    public Dictionary<string, Transform3D> Markers => _root.GetProperty("nodes").EnumerateArray().Where(node => !node.TryGetProperty("mesh", out _)).ToDictionary(
        node => node.GetProperty("name").GetString()!,
        node => new Transform3D(
            node.TryGetProperty("rotation", out var turn) ? new Basis(new Quaternion(turn[0].GetSingle(), turn[1].GetSingle(), turn[2].GetSingle(), turn[3].GetSingle())) : Basis.Identity,
            node.TryGetProperty("translation", out var at) ? new Vector3(at[0].GetSingle(), at[1].GetSingle(), at[2].GetSingle()) : Vector3.Zero));

    /// <summary>A text that the art scripts wrote into the file.</summary>
    public static string FactOf(string of, string name, string fact) => new Glb(name, of)._root.GetProperty("nodes").EnumerateArray()
        .Select(node => node.TryGetProperty("extras", out var extras) && extras.TryGetProperty(fact, out var text) ? text.GetString() : null).First(text => text is not null)!;

    public Aabb Box(string part) => Triangles(part).SelectMany(triangle => triangle).Aggregate((Aabb?)null, (box, point) => box?.Expand(point) ?? new(point, Vector3.Zero))!.Value;

    /// <summary>The box of the walls, the things around them and the yard. The game puts it on the site.</summary>
    public Aabb Whole => Box("Body").Merge(Box("Yard"));

    /// <summary>The corners of each triangle. A part that the model does not have gives none.</summary>
    public IEnumerable<Vector3[]> Triangles(string part)
    {
        foreach (var primitive in Nodes(part).SelectMany(node => _root.GetProperty("meshes")[node.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray()))
        {
            var points = Start(primitive.GetProperty("attributes").GetProperty("POSITION").GetInt32(), out _);
            var indices = Start(primitive.GetProperty("indices").GetInt32(), out var list);
            var isLong = list.GetProperty("componentType").GetInt32() == 5125;
            Vector3 Corner(int i)
            {
                var vertex = isLong ? BitConverter.ToInt32(_bytes, indices + (i * 4)) : BitConverter.ToUInt16(_bytes, indices + (i * 2));
                float Axis(int axis) => BitConverter.ToSingle(_bytes, points + (vertex * 12) + (axis * 4));
                return new(Axis(0), Axis(1), Axis(2));
            }
            for (var i = 0; i < list.GetProperty("count").GetInt32(); i += 3)
            {
                yield return [Corner(i), Corner(i + 1), Corner(i + 2)];
            }
        }
    }

    private static string FolderOf(string of)
    {
        var models = Path.Combine("src", "Game", of, "Models");
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(folder.FullName, models)))
        {
            folder = folder.Parent ?? throw new DirectoryNotFoundException("The models are not above the test.");
        }
        return Path.Combine(folder.FullName, models);
    }

    private IEnumerable<JsonElement> Nodes(string name) =>
        _root.GetProperty("nodes").EnumerateArray().Where(node => node.GetProperty("name").GetString() == name);

    private int Start(int index, out JsonElement accessor)
    {
        accessor = _root.GetProperty("accessors")[index];
        var view = _root.GetProperty("bufferViews")[accessor.GetProperty("bufferView").GetInt32()];
        static int Offset(JsonElement item) => item.TryGetProperty("byteOffset", out var offset) ? offset.GetInt32() : 0;
        return _data + Offset(accessor) + Offset(view);
    }
}

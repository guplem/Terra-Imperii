using Godot;
using Terra.Game.Goods;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Buildings;

/// <summary>The meshes and the places of one kind of building. Each building of the kind uses the same ones.</summary>
internal sealed class BuildingModel
{
    // The part of a roof before the wall, in metres.
    private const float Eave = 0.45f;

    // A model can be a little smaller or larger than its site.
    private const float Smallest = 0.8f;
    private const float Largest = 1.12f;
    private const float ThinWall = 0.3f;

    // A place for work that is lower stands on the ground. A person needs so much room around the middle.
    private const float LowestStep = 0.25f;
    private const float Body = 0.3f;

    private static readonly Dictionary<(BuildingType, Civilization), BuildingModel> Known = [];

    private readonly Dictionary<string, Mesh> _parts = [];
    private Faces? _faces;
    private Faces? _walls;

    private BuildingModel(BuildingType type, Civilization builders)
    {
        Name = ModelNames.Of(type, builders);
        var markers = new Dictionary<string, Transform3D>();
        var scene = GD.Load<PackedScene>(FileOf(Name)).Instantiate<Node3D>();
        foreach (var node in scene.GetChildren().OfType<Node3D>())
        {
            if (node is MeshInstance3D part)
            {
                _parts[node.Name] = part.Mesh;
            }
            else
            {
                markers[node.Name] = node.Transform;
            }
        }
        scene.Free();
        var body = _parts["Body"].GetAabb().Merge(_parts["Yard"].GetAabb());
        Fit = Fitted(type, builders, body, _parts["Roof"].GetAabb(), markers);
        Places = new(markers, Fit);
        var below = Fit * body;
        Ground = new Rect2(below.Position.X, below.Position.Z, below.Size.X, below.Size.Z);
        var roof = Fit * _parts["Roof"].GetAabb();
        Height = roof.End.Y;
        Room = new Rect2(roof.Position.X, roof.Position.Z, roof.Size.X, roof.Size.Z).Grow(-Eave);
        Stock = new(Places, Ground, builders);
        Yard = YardOf(_parts["Yard"].GetFaces().Select(corner => Fit * corner), Places, Stock, builders, ToneOf(_parts["Yard"]));
    }

    /// <summary>The name of the file, such as "egypt/house".</summary>
    public string Name { get; }

    /// <summary>From the model to its site.</summary>
    public Transform3D Fit { get; }

    /// <summary>The size and the place of a model on its site.</summary>
    /// <param name="type">The type of the building.</param>
    /// <param name="builders">Who built it. Their site can have another size.</param>
    /// <param name="body">The box of the walls, the things around them and the yard.</param>
    /// <param name="roof">The box of the roof. It counts too, else it goes into the roof of a neighbor.</param>
    /// <param name="markers">
    /// The markers of the model. `Corner1` and `Corner2` are two opposite corners of the site, for a model that needs a
    /// free strip beside its walls. Without them, the model fills the site.
    /// </param>
    public static Transform3D Fitted(BuildingType type, Civilization builders, Aabb body, Aabb roof, IReadOnlyDictionary<string, Transform3D> markers)
    {
        var kind = BuildingKinds.Of(type, builders);
        var whole = body.Merge(roof);
        var (width, depth) = (kind.Width * SimLand.CellSize / 1000f, kind.Depth * SimLand.CellSize / 1000f);
        var hasCorners = markers.TryGetValue("Corner1", out var one) & markers.TryGetValue("Corner2", out var two);
        var size = hasCorners
            ? width / Mathf.Abs(two.Origin.X - one.Origin.X)
            : Mathf.Clamp(Mathf.Min(width / whole.Size.X, depth / whole.Size.Z), Smallest, Largest);
        var middle = hasCorners ? (one.Origin + two.Origin) / 2 : whole.GetCenter();

        // The middle of the model goes to the middle of the site.
        return new(Basis.FromScale(Vector3.One * size), new Vector3(-middle.X, 0, -middle.Z) * size);
    }

    /// <summary>The ground around the yard of the model, the goods and the people who work outside.</summary>
    public static YardForm YardOf(IEnumerable<Vector3> yard, ModelPlaces places, StockPlaces stock, Civilization builders, Color? tone = null) =>
        new([
            .. yard.Select(Flat),
            .. stock.Corners(builders).Select(Flat),
            .. places.All.Where(item => item.Key.StartsWith("Work", StringComparison.Ordinal) && item.Value.Origin.Y < LowestStep)
                .SelectMany(item => ((Vector2[])[new(-Body, -Body), new(Body, -Body), new(-Body, Body), new(Body, Body)]).Select(corner => Flat(item.Value.Origin) + corner)),
        ])
        {
            Tone = tone,
        };

    // The file says with the alpha that the color of the yard counts: see `Model.yard` in `art/buildings/kit/model.py`.
    private static Color? ToneOf(Mesh yard) =>
        yard.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Color].AsColorArray() is [{ A: < 0.9f } tone, ..] ? tone with { A = 1 } : null;

    /// <summary>The ground that belongs to the building.</summary>
    public YardForm Yard { get; }

    /// <summary>The markers of the model on its site.</summary>
    public ModelPlaces Places { get; }

    /// <summary>Where its goods lie.</summary>
    public StockPlaces Stock { get; }

    /// <summary>The ground that the building covers, around the middle of the site. Y is south.</summary>
    public Rect2 Ground { get; }

    public float Height { get; }

    /// <summary>The ground under the roof, without the edge that hangs over the walls. Y is south.</summary>
    public Rect2 Room { get; }

    public static BuildingModel Of(BuildingType type, Civilization builders) =>
        Known.TryGetValue((type, builders), out var model) ? model : Known[(type, builders)] = new(type, builders);

    /// <summary>
    /// False while the file comes from the disk in the background. The first call starts that. So a caller that can wait
    /// does not stop the game.
    /// </summary>
    public static bool IsReady(BuildingType type, Civilization builders)
    {
        var file = FileOf(ModelNames.Of(type, builders));
        if (Known.ContainsKey((type, builders)))
        {
            return true;
        }
        switch (ResourceLoader.LoadThreadedGetStatus(file))
        {
            case ResourceLoader.ThreadLoadStatus.InProgress:
                return false;
            case ResourceLoader.ThreadLoadStatus.InvalidResource:
                return ResourceLoader.HasCached(file) || ResourceLoader.LoadThreadedRequest(file) != Error.Ok;
            case ResourceLoader.ThreadLoadStatus.Loaded:
                var loaded = ResourceLoader.LoadThreadedGet(file);
                Of(type, builders);
                GC.KeepAlive(loaded);
                return true;
            default:
                // The caller of `Of` gets the error.
                return true;
        }
    }

    private static string FileOf(string name) => $"res://Buildings/Models/{name}.glb";

    /// <summary>The part, or null when the model has none. A well has no interior.</summary>
    public Mesh? Part(string name) => _parts.GetValueOrDefault(name);

    /// <summary>How far the walls or the rock are from a place on the site, or null. It looks at each triangle.</summary>
    /// <param name="from">A place on the site.</param>
    /// <param name="way">The direction, 1 long.</param>
    public float? FarTo(Vector3 from, Vector3 way) => (_faces ??= FacesOf("Body")).FarTo(from, way);

    /// <summary>All triangles of the walls or the rock.</summary>
    public Faces Solid => _faces ??= FacesOf("Body");

    /// <summary>The parts of the walls or the rock that a camera must not go through. A rope or a pole is no wall.</summary>
    public Faces Walls => _walls ??= (_faces ??= FacesOf("Body")).Thick(ThinWall);

    /// <summary>The place of a worker. With more workers than places, two share one.</summary>
    public Transform3D Work(int number) => Places[$"Work{(number % Math.Max(1, Places.Count("Work"))) + 1}"];

    private static Vector2 Flat(Vector3 place) => new(place.X, place.Z);

    private Faces FacesOf(string part) => new([.. _parts[part].GetFaces().Select(corner => Fit * corner)]);

    /// <summary>The turn around the vertical axis, for the angle of a building: 0 looks to the south, and 90 to the west.</summary>
    public static float Angle(int degrees) => degrees switch
    {
        90 => -Mathf.Pi / 2,
        180 => Mathf.Pi,
        270 => Mathf.Pi / 2,
        _ => Mathf.DegToRad(-degrees),
    };
}

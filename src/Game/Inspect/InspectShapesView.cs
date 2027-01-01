using System.Diagnostics;
using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.Play;
using Terra.Play.Inspect;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Inspect;

/// <summary>
/// Draws the shapes of F3 through the walls: see <see cref="InspectShapes"/>. Only the places of work and of goods and the
/// raised ground come from the models, because the rules have none of them. It exists only while F3 shows the shapes.
/// </summary>
internal sealed partial class InspectShapesView(SimWorld world, LandView land, CityView city, PeopleView people, Func<Vector2> middle) : Node3D
{
    private const float Lift = 0.08f;
    private const float Half = 0.2f; // metres, of a small square or cross
    private const int Letter = 18;
    private const float Row = 24; // pixels between two lines of words
    private const float OverHead = 2.3f;
    private const float Solid = 0.55f;

    // A line has about one pixel at each distance, times its width.
    private const float Thin = 0.0009f;

    private readonly Ways _ways = new();
    private readonly ImmediateMesh _mesh = new();
    private readonly Dictionary<int, Label3D> _words = [];
    private Vector3 _eye;
    private bool _isEmpty;

    public InspectShapesView()
        : this(null!, null!, null!, null!, null!)
    {
    }

    /// <summary>The lines below the text of F3.</summary>
    public IReadOnlyList<string> Legend { get; private set; } = [];

    public override void _Ready() => AddChild(new MeshInstance3D
    {
        Mesh = _mesh,
        MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
            NoDepthTest = true,
            DisableFog = true,
        },
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    });

    /// <summary>Asks the rules again.</summary>
    public void Draw()
    {
        var watch = Stopwatch.StartNew();
        _eye = GetViewport().GetCamera3D().GlobalPosition;
        var at = middle();
        var here = new Position((int)(at.X * 1000), (int)(at.Y * 1000));
        _mesh.ClearSurfaces();
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        _isEmpty = true;
        var near = new HashSet<int>();
        foreach (var shape in InspectShapes.Of(world, _ways, here))
        {
            if (shape.Building != 0)
            {
                near.Add(shape.Building);
            }
            Draw(shape);
        }
        foreach (var id in near)
        {
            if (city.Views.TryGetValue(id, out var view))
            {
                DrawPlaces(view, new(id));
            }
        }
        if (_isEmpty)
        {
            // A surface with no corner is an error.
            Corner(Vector3.Zero, Colors.Transparent);
            Corner(Vector3.Zero, Colors.Transparent);
            Corner(Vector3.Zero, Colors.Transparent);
        }
        _mesh.SurfaceEnd();
        var (words, all) = InspectShapes.Words(world, here);
        Write(words);
        Legend = InspectShapes.Legend(words.Count, all, watch.Elapsed.TotalMilliseconds);
    }

    // The words go with the bodies of each picture.
    public override void _Process(double delta) => Follow();

    private void Follow()
    {
        foreach (var figure in people.Figures)
        {
            if (_words.TryGetValue(figure.Id, out var words))
            {
                words.Position = figure.Place + (Vector3.Up * OverHead);
            }
        }
    }

    private void Draw(InspectShape shape)
    {
        var floor = shape.Building != 0 && city.Views.TryGetValue(shape.Building, out var view) ? view.Position.Y : (float?)null;
        Vector3[] line = [.. shape.Line.Select(at => (X: at.X / 1000f, Z: at.Z / 1000f)).Select(at => new Vector3(at.X, (floor ?? land.FloorAt(at.X, at.Z)) + Lift, at.Z))];
        var color = ColorOf(shape.Mark);
        switch (shape.Mark)
        {
            case InspectMark.Solid:
                for (var i = 2; i < line.Length; i++)
                {
                    Triangle(line[0], line[i - 1], line[i], color with { A = Solid });
                }
                break;
            case InspectMark.Cells:
                Lines(line, color with { A = 0.6f }, 1, true);
                break;
            case InspectMark.Door:
                Lines(line, color, 3, false);
                Square(line[0], color);
                break;
            default:
                Lines(line, color, 2, false);
                Square(line[^1], color);
                break;
        }
    }

    private void DrawPlaces(BuildingView view, Entity building)
    {
        foreach (var ring in view.Ground.Rings)
        {
            Lines([.. ring.Select(at => at + (Vector3.Up * Lift))], ColorOf(InspectMark.Raised), 1.5f, true);
        }
        void Goods(Transform3D place) => Square((view.Transform * place.Origin) + (Vector3.Up * Lift), ColorOf(InspectMark.Goods));
        if (world.Has<Site>(building))
        {
            // Nobody has a place in a building that is not there yet, but the goods of the builders lie beside it.
            foreach (var good in GoodKinds.All.Where(good => world.TryGet<Stock>(building, out var stock) && stock.Held[good] > 0))
            {
                Goods(view.SitePlace(good));
            }
            return;
        }
        for (var i = 0; i < view.Model.Places.Count("Work"); i++)
        {
            var at = (view.Transform * view.Model.Work(i).Origin) + (Vector3.Up * Lift);
            var color = ColorOf(InspectMark.Work);
            Lines([at + new Vector3(-Half, 0, -Half), at + new Vector3(Half, 0, Half)], color, 2, false);
            Lines([at + new Vector3(-Half, 0, Half), at + new Vector3(Half, 0, -Half)], color, 2, false);
        }
        foreach (var good in GoodKinds.All.Where(view.Model.Stock.Has))
        {
            Goods(view.Model.Stock.Of(good, false).Place);
        }
    }

    private void Write(IReadOnlyList<(int Person, string Words)> lines)
    {
        foreach (var gone in _words.Keys.Except(lines.Select(line => line.Person)).ToList())
        {
            _words[gone].Free();
            _words.Remove(gone);
        }
        foreach (var (person, text) in lines)
        {
            if (!_words.TryGetValue(person, out var words))
            {
                _words[person] = words = new Label3D
                {
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                    FixedSize = true,
                    NoDepthTest = true,
                    PixelSize = 0.0009f,
                    FontSize = Letter,
                    OutlineSize = 6,
                    RenderPriority = 2,
                    OutlineRenderPriority = 1,
                };
                AddChild(words);
            }
            words.Text = text;
        }
        Follow();
        Spread();
    }

    // Two lines over people who stand together would hide each other, so the later one goes up.
    private void Spread()
    {
        var camera = GetViewport().GetCamera3D();
        var used = new List<Rect2>();
        foreach (var words in _words.Values.Where(words => !camera.IsPositionBehind(words.Position)).OrderBy(words => words.Position.DistanceTo(_eye)))
        {
            var wide = words.Text.Length * Letter * 0.6f;
            var at = new Rect2(camera.UnprojectPosition(words.Position) - new Vector2(wide / 2, Row / 2), new(wide, Row));
            var up = 0f;
            while (used.Any(other => other.Intersects(at with { Position = at.Position + (Vector2.Up * up) })))
            {
                up += Row / 2;
            }
            used.Add(at with { Position = at.Position + (Vector2.Up * up) });
            words.Offset = new(0, up);
        }
    }

    private static Color ColorOf(InspectMark mark) => new(InspectMarks.Of(mark).Hex);

    private void Square(Vector3 at, Color color) =>
        Lines([at + new Vector3(-Half, 0, -Half), at + new Vector3(Half, 0, -Half), at + new Vector3(Half, 0, Half), at + new Vector3(-Half, 0, Half)], color, 2, true);

    private void Lines(Vector3[] line, Color color, float wide, bool isRing)
    {
        for (var i = isRing ? 0 : 1; i < line.Length; i++)
        {
            var (from, to) = (line[i == 0 ? line.Length - 1 : i - 1], line[i]);
            var side = (to - from).Cross((from + to) / 2 - _eye).Normalized();
            var (one, other) = (side * (_eye.DistanceTo(from) * Thin * wide / 2), side * (_eye.DistanceTo(to) * Thin * wide / 2));
            Triangle(from - one, from + one, to + other, color);
            Triangle(from - one, to + other, to - other, color);
        }
    }

    private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        _isEmpty = false;
        Corner(a, color);
        Corner(b, color);
        Corner(c, color);
    }

    private void Corner(Vector3 at, Color color)
    {
        _mesh.SurfaceSetColor(color);
        _mesh.SurfaceAddVertex(at);
    }
}

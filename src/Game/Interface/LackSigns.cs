using Godot;
using Terra.Game.Play;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// Over a place that stands still for want of a good, a small plate with the good and one line through it. The picture shows
/// only the worst few, and no two on top of each other.
/// </summary>
internal sealed partial class LackSigns(PlayState play, IconStudio studio, Func<Vector2, float> height) : Control
{
    private const int Most = 5;
    private const float FadeFrom = 190;
    private const float FadeTo = 250;

    // In metres over the ground, above a usual roof.
    private const float Over = 6;
    private const float OverSite = 2.5f;
    private const float SecondsToShow = 0.6f;
    private const double SecondsBetweenLooks = 0.5;

    private readonly Dictionary<(int Place, Good Good), Plate> _plates = [];
    private IReadOnlyList<LackSign> _signs = [];
    private double _sinceLook = SecondsBetweenLooks;

    public LackSigns()
        : this(null!, null!, _ => 0)
    {
    }

    public override void _Ready()
    {
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta)
    {
        _sinceLook += delta;
        if (_sinceLook >= SecondsBetweenLooks)
        {
            _sinceLook = 0;
            _signs = LackWords.Signs(play.World, play.Texts);
        }
        var camera = GetViewport().GetCamera3D();
        var target = play.Camera.Target;
        var strength = play.Mode == Mode.Leading ? 0
            : 1 - Mathf.SmoothStep(FadeFrom, FadeTo, camera.GlobalPosition.DistanceTo(new(target.X, height(target), target.Y)));
        foreach (var plate in _plates.Values)
        {
            plate.Wanted = false;
        }
        List<Rect2> taken = [];
        var screen = new Rect2(Vector2.Zero, Size);
        foreach (var sign in _signs)
        {
            if (strength <= 0.01f || taken.Count == Most)
            {
                break;
            }
            var ground = new Vector2(sign.At.X / 1000f, sign.At.Z / 1000f);
            var at = new Vector3(ground.X, height(ground) + (sign.IsSite ? OverSite : Over), ground.Y);
            if (camera.IsPositionBehind(at))
            {
                continue;
            }
            var box = new Rect2((camera.UnprojectPosition(at) - new Vector2(Plate.Wide / 2, Plate.High)).Round(), new(Plate.Wide, Plate.High));
            if (!screen.Intersects(box) || taken.Exists(other => other.Intersects(box)))
            {
                continue;
            }
            taken.Add(box);
            var key = (sign.Place, sign.Good);
            if (!_plates.TryGetValue(key, out var plate))
            {
                _plates[key] = plate = Add(sign);
            }
            (plate.Sign, plate.Wanted, plate.Position) = (sign, true, box.Position);
        }

        // A building in the hand, and an order for the chosen people, must go through to the ground.
        var filter = play.Mode == Mode.Normal && !play.Selection.Items.Any(id => play.World.Has<Citizen>(new(id))) ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        foreach (var (key, plate) in _plates.ToArray())
        {
            plate.Shown = Mathf.MoveToward(plate.Shown, plate.Wanted ? 1 : 0, (float)delta / SecondsToShow);
            plate.Modulate = new(1, 1, 1, plate.Shown * strength);
            plate.Visible = plate.Shown * strength > 0.01f;
            plate.MouseFilter = filter;
            if (!plate.Wanted && plate.Shown <= 0)
            {
                _plates.Remove(key);
                plate.QueueFree();
            }
        }
    }

    private Plate Add(LackSign sign)
    {
        var plate = new Plate { Name = "LackSign", Picture = studio.Of(sign.Good), Size = new(Plate.Wide, Plate.High) };
        TipLayer.For(plate, () => new(plate.Sign!.Tip));
        plate.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                play.Selection.Set([plate.Sign!.Place]);
                plate.AcceptEvent();
            }
        };
        AddChild(plate);
        return plate;
    }

    private sealed partial class Plate : Control
    {
        public const float Wide = 42;
        public const float High = 50;
        private const float Side = 42;

        public Texture2D? Picture { get; init; }

        public LackSign? Sign { get; set; }

        public bool Wanted { get; set; }

        public float Shown { get; set; }

        public override void _Ready() => FocusMode = FocusModeEnum.None;

        // The photo can come later than the plate.
        public override void _Process(double delta) => QueueRedraw();

        public override void _Draw()
        {
            var box = Style.Box(new Color(Style.Marble, 0.94f), new Color(Style.BronzeDark, 0.6f), 9);
            DrawColoredPolygon([new(Side / 2 - 6, Side - 1), new(Side / 2 + 6, Side - 1), new(Side / 2, High)], new Color(Style.Marble, 0.94f));
            DrawStyleBox(box, new(0, 0, Side, Side));
            DrawTextureRect(Picture!, new(3, 3, Side - 6, Side - 6), false);

            // One thin line, in ink and not in red, so it does not read as "forbidden".
            var (from, to) = (new Vector2(7, Side - 7), new Vector2(Side - 7, 7));
            DrawLine(from, to, Style.Marble, 4.5f, true);
            DrawLine(from, to, Style.Ink, 2, true);
        }
    }
}

using Godot;
using Terra.Game.Land;
using Terra.Game.Play;
using Terra.Play.Diplomacy;

namespace Terra.Game.Interface;

/// <summary>
/// From far, a small plate with the flag and the name over each other city that we know. Near the houses it goes away,
/// because there the mark below the pointer says whose they are.
/// </summary>
internal sealed partial class CityPlates(PlayState play, Func<Vector2, float> height) : Control
{
    private const float From = 105;
    private const float Full = 145;
    private const float Over = 12;

    // So many pixels higher, so the plate stands over the roofs and not on them.
    private const float Lift = 60;
    private const double SecondsBetweenLooks = 0.5;

    // A new house moves the middle of a city. The plate follows slowly, in metres in a second.
    private const float Pace = 12;

    private readonly Dictionary<int, Plate> _plates = [];
    private double _sinceLook = SecondsBetweenLooks;

    public CityPlates()
        : this(null!, _ => 0)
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
            Look();
        }
        var camera = GetViewport().GetCamera3D();
        var target = play.Camera.Target;
        var strength = play.Mode == Mode.Leading ? 0 : Mathf.SmoothStep(From, Full, camera.GlobalPosition.DistanceTo(new(target.X, height(target), target.Y)));
        foreach (var plate in _plates.Values)
        {
            plate.Now = plate.Now.MoveToward(plate.Goal, Pace * (float)delta);
            var at = new Vector3(plate.Now.X, height(plate.Now) + Over, plate.Now.Y);
            plate.Box.Visible = strength > 0.01f && !camera.IsPositionBehind(at);
            if (plate.Box.Visible)
            {
                plate.Box.Modulate = new(1, 1, 1, strength);
                plate.Box.Position = (camera.UnprojectPosition(at) - new Vector2(plate.Box.Size.X / 2, plate.Box.Size.Y + Lift)).Round();
            }
        }
    }

    // Only what our people know: a city that nobody of us found has no plate.
    private void Look()
    {
        foreach (var city in NeighborNews.Known(play.Whole))
        {
            if (NeighborNews.Place(play.Whole, city) is not { } place)
            {
                if (_plates.Remove(city, out var gone))
                {
                    gone.Box.QueueFree();
                }
                continue;
            }
            var middle = new Vector2(place.X / 1000f, place.Z / 1000f);
            if (!_plates.TryGetValue(city, out var plate))
            {
                _plates[city] = plate = new() { Now = middle };
                AddChild(plate.Box);
            }
            plate.Goal = middle;
            plate.Owner.Show(NeighborNews.FlagOf(play.Whole, city), NeighborNews.Name(play.Whole, play.Texts, city));
        }
    }

    private sealed class Plate
    {
        public Plate()
        {
            var box = Style.Box(new Color(Style.Marble, 0.92f), new Color(Style.BronzeDark, 0.55f));
            box.SetContentMarginAll(3);
            box.ContentMarginLeft = box.ContentMarginRight = 9;
            Box.AddThemeStyleboxOverride("panel", box);
            Box.AddChild(Owner);
        }

        public PanelContainer Box { get; } = Style.Quiet(new PanelContainer { Name = "CityPlate" });

        public OwnerSign Owner { get; } = new();

        public Vector2 Goal { get; set; }

        public Vector2 Now { get; set; }
    }
}

using Godot;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Game.Play;
using Terra.Play.Build;
using Terra.Play.Keys;
using Terra.Sim.Buildings;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Game.Interface;

/// <summary>
/// The help for a player who holds a quarry or a clay pit: the zones get a color, green where they are rich, and a small plate shows
/// the direction and the distance of the nearest place. A click on the plate, or its key, moves the camera there.
/// </summary>
internal sealed partial class StoneGuide : Node3D
{
    // The words of a pause come first.
    private const float UnderWords = 32;

    // In metres.
    private const float Near = 25;

    private static readonly (int Least, string Color, float Weight)[] Bands = [(70, "2f9a1e", 2.2f), (45, "a2c21c", 1.9f), (0, "e0a81c", 1.7f)];

    private readonly PlayState _play;
    private readonly LandView _land;
    private readonly MarblePlate _plate = new(10) { Visible = false };
    private readonly WayArrow _arrow = new();
    private readonly Label _words = Style.Text("", Style.Body);
    private readonly SlotButton _go;
    private HashSet<Cell> _shining = [];
    private Node3D? _ground;
    private bool _wasOn;

    public StoneGuide(PlayState play, LandView land)
    {
        (_play, _land) = (play, land);
        _go = new SlotButton(34, "", play.GoToStone, sign: Sign.Center) { Tip = () => new(play.Texts["stone.go", play.Texts[$"good.{play.Ground.Good}"]], Key: play.Texts.KeyOf(KeyActions.GoToStone)) };
        _plate.AddChild(Style.Row(10, _arrow, _words, _go));
        var layer = new CanvasLayer();
        layer.AddChild(_plate);
        AddChild(layer);
    }

    public StoneGuide()
        : this(null!, null!)
    {
    }

    public override void _Process(double delta)
    {
        var isOn = _play is { Mode: Mode.Placing, Digs: true };
        _plate.IsOpen = isOn;
        if (_ground is not null)
        {
            _ground.Visible = isOn;
        }
        if (!isOn)
        {
            _wasOn = false;
            return;
        }
        // The last look can be old: people dug since then, and the city saw more land.
        if (!_wasOn)
        {
            Tint();
        }
        _wasOn = true;
        _go.KeyName = _play.Texts.KeyOf(KeyActions.GoToStone);
        var place = _play.Ground.Nearest;
        var good = _play.Texts[$"good.{_play.Ground.Good}"];
        _arrow.Visible = place is not null;
        _words.Text = _play.Texts[_play.Ground.IsLooking ? "stone.looking" : Vision.Of(_play.World).IsMapKnown ? "stone.none" : "stone.unknown", good];
        if (place is not null)
        {
            var middle = _play.Camera.Target;
            var way = new Vector2(place.Middle.X / 1000f, place.Middle.Z / 1000f) - middle;
            // Another zone can be nearer to the city than the one that the player looks at.
            var isHere = way.Length() < Near || Shines(middle);
            _arrow.Visible = !isHere;
            _words.Text = isHere ? _play.Texts["stone.here", good] : _play.Texts["stone.far", good, Mathf.RoundToInt(way.Length() / 10) * 10];
            var right = GetViewport().GetCamera3D().GlobalBasis.X;
            _arrow.Turn = way.Angle() - new Vector2(right.X, right.Z).Angle();
        }
        _plate.ResetSize();
        _plate.Position = new((_plate.GetViewportRect().Size.X - _plate.Size.X) / 2, Mathf.Max(62, TopBar.End + 8) + UnderWords);
    }

    // A steep strip in the middle of a zone does not shine, so it looks around a little.
    private bool Shines(Vector2 middle)
    {
        var cell = Cell.Of(new((int)(middle.X * 1000), (int)(middle.Y * 1000)));
        for (var c = -8; c <= 8; c += 4)
        {
            for (var r = -8; r <= 8; r += 4)
            {
                if (_shining.Contains(new(cell.C + c, cell.R + r)))
                {
                    return true;
                }
            }
        }
        return false;
    }

    // Rich ground is green and strong, and poor ground is yellow and weak.
    private void Tint()
    {
        _ground?.QueueFree();
        _ground = new Node3D();
        AddChild(_ground);
        var cells = _play.Ground.Shining();
        _shining = [.. cells.Select(cell => cell.Cell)];
        for (var i = 0; i < Bands.Length; i++)
        {
            var (least, color, weight) = Bands[i];
            var most = i == 0 ? int.MaxValue : Bands[i - 1].Least;
            Cell[] band = [.. cells.Where(cell => cell.Richness >= least && cell.Richness < most).Select(cell => cell.Cell)];
            if (band.Length == 0)
            {
                continue;
            }
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://Play/area.gdshader") };
            paint.SetShaderParameter("tint", new Color(color));
            paint.SetShaderParameter("weight", weight);
            paint.SetShaderParameter("is_of_land", true);
            _ground.AddChild(new MeshInstance3D { Mesh = Patch.Over(_land, band, 2, 1.12f, 0.2f), MaterialOverride = paint });
        }
    }
}

/// <summary>An arrow that turns to a place.</summary>
internal sealed partial class WayArrow : Control
{
    private float _turn;

    public WayArrow()
    {
        CustomMinimumSize = new(26, 26);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public float Turn
    {
        get => _turn;
        set
        {
            _turn = value;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawSetTransform(Size / 2, _turn, Vector2.One);
        DrawColoredPolygon([new(12, 0), new(-8, -9), new(-3, 0), new(-8, 9)], Style.Terracotta);
    }
}

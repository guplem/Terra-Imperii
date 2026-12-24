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
/// The help for a player who holds a quarry: the stone ground gets a color, and a small plate shows the direction and
/// the distance of the nearest place. A click on the plate, or its key, moves the camera there.
/// </summary>
internal sealed partial class StoneGuide : Node3D
{
    // The words of a pause come first.
    private const float UnderWords = 32;

    private readonly PlayState _play;
    private readonly LandView _land;
    private readonly MarblePlate _plate = new(10) { Visible = false };
    private readonly WayArrow _arrow = new();
    private readonly Label _words = Style.Text("", Style.Body);
    private readonly SlotButton _go;
    private MeshInstance3D? _ground;

    public StoneGuide(PlayState play, LandView land)
    {
        (_play, _land) = (play, land);
        _go = new SlotButton(34, "", play.GoToStone, sign: Sign.Center) { Tip = () => new(play.Texts["stone.go"], Key: play.Texts.KeyOf(KeyActions.GoToStone)) };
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
        var isOn = _play is { Mode: Mode.Placing, Type: BuildingType.Quarry };
        _plate.IsOpen = isOn;
        if (_ground is not null)
        {
            _ground.Visible = isOn;
        }
        if (!isOn)
        {
            return;
        }
        if (_ground is null)
        {
            Tint();
        }
        _go.KeyName = _play.Texts.KeyOf(KeyActions.GoToStone);
        var place = _play.Stone.Nearest;
        _arrow.Visible = place is not null;
        _words.Text = _play.Texts[_play.Stone.IsLooking ? "stone.looking" : Vision.Of(_play.World).IsMapKnown ? "stone.none" : "stone.unknown"];
        if (place is not null)
        {
            var way = new Vector2(place.Middle.X / 1000f, place.Middle.Z / 1000f) - _play.Camera.Target;
            _arrow.Visible = way.Length() >= 25;
            _words.Text = way.Length() < 25 ? _play.Texts["stone.here"] : _play.Texts["stone.far", Mathf.RoundToInt(way.Length() / 10) * 10];
            var right = GetViewport().GetCamera3D().GlobalBasis.X;
            _arrow.Turn = way.Angle() - new Vector2(right.X, right.Z).Angle();
        }
        _plate.ResetSize();
        _plate.Position = new((_plate.GetViewportRect().Size.X - _plate.Size.X) / 2, Mathf.Max(62, TopBar.End + 8) + UnderWords);
    }

    private void Tint()
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://Play/area.gdshader") };
        paint.SetShaderParameter("tint", new Color("4f9a1e"));
        paint.SetShaderParameter("weight", 1.7f);
        paint.SetShaderParameter("is_of_land", true);
        Cell[] cells = [.. Enumerable.Range(0, 4).SelectMany(_play.Stone.Places).SelectMany(place => place.Cells()).Distinct()];
        _ground = new MeshInstance3D { Mesh = Patch.Over(_land, cells, 2, 1.12f, 0.2f), MaterialOverride = paint };
        AddChild(_ground);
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

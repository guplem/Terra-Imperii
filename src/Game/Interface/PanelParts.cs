using Godot;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>A name with a thin bar below it, for a skill or the progress of a work.</summary>
internal sealed partial class SkillLine : VBoxContainer
{
    private readonly Label _name = Style.Text("", Style.Small, Style.SoftInk);
    private readonly SeasonBar _bar = new();

    public SkillLine()
    {
        AddThemeConstantOverride("separation", 2);
        Style.Quiet(this);
        AddChild(_name);
        AddChild(_bar);
    }

    public void Set(string name, float? share)
    {
        _name.Text = share is { } part ? $"{name}  {part * 100:F0} %" : name;
        _bar.Visible = share is not null;
        _bar.Share = share ?? 0;
    }
}

/// <summary>
/// A thin bronze line between two parts of a plate. The line is soft at its edges, so it also stays when a small screen
/// makes the page smaller. A plain line of one pixel can vanish then.
/// </summary>
internal sealed partial class PartLine : Control
{
    private readonly bool _isUpright;

    public PartLine()
        : this(false)
    {
    }

    public PartLine(bool isUpright)
    {
        _isUpright = isUpright;
        CustomMinimumSize = new(4, 4);
        Style.Quiet(this);
    }

    public override void _Draw() =>
        DrawPolyline(
            _isUpright ? [new(Size.X / 2, 0), new(Size.X / 2, Size.Y)] : [new(0, Size.Y / 2), new(Size.X, Size.Y / 2)],
            Style.Line, 1.2f, true);
}

/// <summary>An open job.</summary>
internal sealed partial class EmptyPlace : Control
{
    public EmptyPlace()
    {
        CustomMinimumSize = new(38, 38);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        DrawStyleBox(Style.Box(new Color(Style.MarbleShade, 0.45f), new Color(Style.Bronze, 0.3f)), new Rect2(Vector2.One, Size - (Vector2.One * 2)));
        DrawCircle(new(19, 15), 4.5f, new Color(Style.SoftInk, 0.25f), true, -1, true);
        DrawArc(new(19, 32), 8.5f, Mathf.Pi, Mathf.Tau, 16, new Color(Style.SoftInk, 0.25f), 3, true);
    }
}

/// <summary>One place for a thing in the hands of a person. It stays when it is empty.</summary>
internal sealed partial class HandSlot : Control
{
    private readonly Texture2D? _picture;

    public HandSlot()
        : this(null)
    {
    }

    public HandSlot(Texture2D? picture)
    {
        _picture = picture;
        CustomMinimumSize = new(42, 42);
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public override void _Draw()
    {
        var isEmpty = _picture is null;
        DrawStyleBox(Style.Box(new Color(isEmpty ? Style.MarbleShade : Style.Niche, isEmpty ? 0.35f : 0.6f), isEmpty ? new Color(Style.Bronze, 0.3f) : Style.Line), new Rect2(Vector2.One, Size - (Vector2.One * 2)));
        if (_picture is not null)
        {
            DrawTextureRect(_picture, new Rect2(Vector2.One * 3, Size - (Vector2.One * 6)), false);
        }
    }
}

/// <summary>The sign of a need with its bar. The color says if it is good, low or bad.</summary>
internal sealed partial class NeedLine : Control
{
    private const float Wide = 64;
    private const float High = 18;
    private readonly Glyph _sign;
    private float _share;
    private Color _color;

    public NeedLine()
        : this(Sign.Food)
    {
    }

    public NeedLine(Sign sign)
    {
        CustomMinimumSize = new(Wide, High);
        _sign = new Glyph(sign, High) { Size = new(High, High) };
        AddChild(_sign);
    }

    public void Set(float share, Level level)
    {
        var color = Style.BarOf(level);
        if (Mathf.Abs(share - _share) < 0.004f && color == _color)
        {
            return;
        }
        (_share, _color) = (share, color);
        _sign.Color = level == Level.Good ? Style.SoftInk : Style.Of(level);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var bar = new Rect2(High + 6, 6, Size.X - High - 6, 7);
        DrawStyleBox(Style.Box(Style.Hollow, Style.Hollow, 3, 0), bar);
        DrawStyleBox(Style.Box(_color, _color, 3, 0), new Rect2(bar.Position, Mathf.Max(5, bar.Size.X * _share), bar.Size.Y));
    }
}

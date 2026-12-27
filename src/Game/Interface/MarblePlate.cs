using Godot;

namespace Terra.Game.Interface;

/// <summary>
/// The ground of each panel and of each page: a calm sheet with a soft edge. Code draws it, so it is sharp on each
/// screen.
/// </summary>
internal partial class MarblePlate : PanelContainer
{
    private readonly StyleBoxFlat _box;
    private readonly Fade _fade;

    public MarblePlate()
        : this(10)
    {
    }

    public MarblePlate(int margin)
    {
        _fade = new(this);
        var plate = _box = Style.Box(Style.Marble, new Color(Style.BronzeDark, 0.55f));
        plate.ShadowColor = new Color(Style.Shadow, 0.35f);
        plate.ShadowSize = 9;
        plate.ShadowOffset = new(0, 3);
        plate.SetContentMarginAll(margin);
        AddThemeStyleboxOverride("panel", plate);
        FocusMode = FocusModeEnum.None;
        ClipContents = false;
    }

    /// <summary>
    /// Opens or closes the plate with a short fade. A plate that begins closed is not visible, so it asks this and not
    /// `Visible`: a plate that closes is still on the screen for a moment, but it takes no click.
    /// </summary>
    public bool IsOpen
    {
        get => _fade.IsOpen;
        set => _fade.IsOpen = value;
    }

    /// <summary>How many times more slowly it fades than a panel that the player asked for.</summary>
    public float Slowness
    {
        set => _fade.Slowness = value;
    }

    /// <summary>The room between the frame and what stands at the left and the right end.</summary>
    public float Sides
    {
        set => (_box.ContentMarginLeft, _box.ContentMarginRight) = (value, value);
    }

    /// <summary>It is a list, so the words about a line stand beside the whole plate and hide no other line.</summary>
    public bool HasTipsBeside { get; init; }

    /// <summary>It is the menu of buildings, so the words about a button stand right above it and are as wide as it is.</summary>
    public bool HasWideTips { get; set; }

    /// <summary>Its place on the screen with all that stands out at its side.</summary>
    public virtual Rect2 Whole => GetRect();

    /// <summary>A page of a menu lies higher over the world than a panel, and it has more room at its edge.</summary>
    public bool IsPage
    {
        get;
        init
        {
            field = value;
            (_box.ShadowSize, _box.ShadowOffset) = value ? (28, new(0, 12)) : (_box.ShadowSize, _box.ShadowOffset);
        }
    }

    // A calm sheet with quiet light from above. Only a page has a fine line inside: on a small panel, it would be a frame
    // in a frame.
    public override void _Draw()
    {
        var inner = new Rect2(Vector2.Zero, Size).Grow(-1.5f);
        var (light, shade) = (new Color(Style.Paper, 0.75f), new Color(Style.MarbleShade, 0.55f));
        var middle = inner.Position.Y + (inner.Size.Y * 0.4f);
        DrawPolygon([inner.Position, new(inner.End.X, inner.Position.Y), new(inner.End.X, middle), new(inner.Position.X, middle)], [light, light, new Color(light, 0), new Color(light, 0)]);
        DrawPolygon([new(inner.Position.X, middle), new(inner.End.X, middle), inner.End, new(inner.Position.X, inner.End.Y)], [new Color(shade, 0), new Color(shade, 0), shade, shade]);
        if (IsPage)
        {
            var line = Style.Box(Colors.Transparent, Style.Line, 2);
            line.DrawCenter = false;
            DrawStyleBox(line, new Rect2(Vector2.Zero, Size).Grow(-11));
        }
    }
}

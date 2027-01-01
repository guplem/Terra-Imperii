using Godot;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>
/// The logo of the studio. A click opens its web page. In the corner of the start menu only the symbol shows, and under the
/// mouse the name comes out from behind it.
/// </summary>
internal sealed partial class StudioMark : Button
{
    private const float HeightInCorner = 36;
    private const float HeightOnPage = 64;
    private const float Edge = 14;
    private const float SecondsToOpen = 0.4f;
    private const float Quiet = 0.85f;

    // The name begins a little farther left, so it comes out from behind the symbol and does not only get longer.
    private const float Way = 0.12f;

    private readonly bool _isInCorner;
    private readonly float _high;
    private readonly TextureRect _symbol;
    private readonly TextureRect _name;
    private readonly Control _room = Style.Quiet(new Control { ClipContents = true });
    private Tween? _tween;
    private float _open;

    public StudioMark()
        : this("", new("", ""))
    {
    }

    /// <param name="key">The name for a robot.</param>
    /// <param name="link">The studio and its web page.</param>
    /// <param name="isInCorner">It lies over the world, and shows its name only under the mouse.</param>
    public StudioMark(string key, CreditLink link, bool isInCorner = false)
    {
        (Name, AccessibilityName, _isInCorner) = (key.Replace('.', '_'), link.Name, isInCorner);
        (_high, Key) = (isInCorner ? HeightInCorner : HeightOnPage, key);
        (_symbol, _name) = (Part("symbol"), Part("name"));
        MouseDefaultCursorShape = CursorShape.PointingHand;
        FocusMode = isInCorner ? FocusModeEnum.None : FocusModeEnum.All;
        (TooltipText, Theme) = (isInCorner ? "" : link.Tip, WebLink.TipLook);
        _room.AddChild(_name);
        AddChild(_room);
        AddChild(_symbol);
        foreach (var look in (string[])["normal", "hover", "pressed"])
        {
            AddThemeStyleboxOverride(look, new StyleBoxEmpty());
        }
        AddThemeStyleboxOverride("focus", isInCorner ? new StyleBoxEmpty() : Style.Box(new Color(Style.Marble, 0), Style.BronzeLight, 4, 2));
        Pressed += () => WebLink.Open(key, link.Address);
        MouseEntered += () => Look(true);
        MouseExited += () => Look(false);
        Modulate = new(1, 1, 1, isInCorner ? Quiet : 1);
        Open(isInCorner ? 0 : 1);
    }

    public string Key { get; }

    /// <summary>Puts it at the lower right corner of the screen. It grows to the left.</summary>
    public StudioMark InCorner()
    {
        SetAnchorsPreset(LayoutPreset.BottomRight);
        (GrowHorizontal, GrowVertical) = (GrowDirection.Begin, GrowDirection.Begin);
        Open(_open);
        return this;
    }

    private void Look(bool isNear)
    {
        _tween?.Kill();
        _tween = CreateTween().SetParallel();
        if (!_isInCorner)
        {
            _tween.TweenProperty(this, "modulate", new Color(1, 1, 1, isNear ? 0.75f : 1), 0.15);
            return;
        }
        _tween.TweenProperty(this, "modulate", new Color(1, 1, 1, isNear ? 1 : Quiet), SecondsToOpen);
        _tween.TweenMethod(Callable.From<float>(Open), _open, isNear ? 1f : 0f, SecondsToOpen).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    /// <param name="open">How much of the name shows, from 0 to 1.</param>
    private void Open(float open)
    {
        _open = open;
        const int edge = 4;
        var (symbol, name) = (_symbol.Size.X, _name.Size.X);
        _symbol.Position = new(edge, edge);
        (_room.Position, _room.Size) = (new(edge + symbol, edge), new(name * open, _high + 3));
        _name.Position = new(-name * Way * (1 - open), 0);
        _name.Modulate = new(1, 1, 1, Mathf.SmoothStep(0.15f, 0.9f, open));
        var size = new Vector2((2 * edge) + symbol + (name * open), _high + (2 * edge));
        CustomMinimumSize = size;
        if (_isInCorner)
        {
            (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-Edge - size.X, -Edge, -Edge - size.Y, -Edge);
        }
    }

    // The person wants only the logo over the world, with no plate. A soft shadow keeps it clear over pale flowers.
    private TextureRect Part(string file)
    {
        var picture = GD.Load<Texture2D>($"res://Interface/Studio/{file}.svg");
        TextureRect Draw(Color color, float away) => Style.Quiet(new TextureRect
        {
            Texture = picture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            Size = new(_high * picture.GetWidth() / picture.GetHeight(), _high),
            Position = new(0, away),
            SelfModulate = color,
        });
        var part = Draw(_isInCorner ? Style.Marble : Style.Ink, 0);
        foreach (var away in _isInCorner ? (float[])[1, 2] : [])
        {
            var shadow = Draw(new Color(Style.Shadow, 0.3f), away);
            shadow.ShowBehindParent = true;
            part.AddChild(shadow);
        }
        return part;
    }
}

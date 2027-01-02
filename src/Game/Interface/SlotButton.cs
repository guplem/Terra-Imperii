using Godot;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Play.Panels;

namespace Terra.Game.Interface;

/// <summary>What a tooltip says: a name, what it does, what it costs, what is missing, and its key.</summary>
internal sealed record Tip(string Title, string Body = "", string Price = "", string Missing = "", string Key = "")
{
    /// <summary>Conditions with their signs, below the body.</summary>
    public TipList Conditions { get; init; } = new([]);

    /// <summary>How far something is on its way, below the title, or null.</summary>
    public TipProgress? Progress { get; init; }

    /// <summary>What it makes and costs, as signs.</summary>
    public TipGoods Goods { get; init; } = new([]);

    /// <summary>The whole card of a building of the menu, in place of the other words.</summary>
    public BuildingCard? Card { get; init; }
}

/// <summary>How many people there are and how many something needs, with their bar.</summary>
/// <param name="Number">Both numbers in words, such as "14 of 20".</param>
/// <param name="Unit">The word after them.</param>
/// <param name="Bar">The same as a bar.</param>
internal sealed record TipProgress(string Number, string Unit, MeterState Bar);

/// <summary>One line of a list in a tooltip: a title, a condition with its sign, or a remark.</summary>
internal sealed record TipLine(string Text, bool? IsMet = null, bool IsTitle = false);

/// <summary>Two lists with the same lines are equal, so the tooltip is made again only after a change.</summary>
internal sealed record TipList(IReadOnlyList<TipLine> Lines)
{
    public bool Equals(TipList? other) => other is not null && Lines.SequenceEqual(other.Lines);

    public override int GetHashCode() => Lines.Count;
}

/// <summary>The lines of goods in a tooltip. They are equal when they show the same.</summary>
internal sealed record TipGoods(IReadOnlyList<GoodLine> Lines)
{
    public bool Equals(TipGoods? other) => other is not null && Lines.SequenceEqual(other.Lines);

    public override int GetHashCode() => Lines.Count;
}

/// <summary>
/// A square button with a picture and the letter of its key. It is quiet: a soft ground and a fine line. Only the button
/// whose mode is on has a strong color.
/// </summary>
internal sealed partial class SlotButton : Control, IKeyButton
{
    private static readonly Lazy<ShaderMaterial> Gray = new(() => new() { Shader = GD.Load<Shader>("res://Interface/gray.gdshader") });

    private const float PictureEdge = 4;

    // On a small button, a wide line would be heavy.
    private const float WideLine = 60;
    private readonly TextureRect? _picture;
    private readonly Control _mark = Style.Quiet(new Control());
    private string _key;
    private readonly Action _press;
    private bool _isHovered;
    private bool _isDown;
    private bool _isActive;

    public SlotButton()
        : this(48, "", () => { })
    {
    }

    public SlotButton(float size, string key, Action press, Texture2D? picture = null, Sign sign = Sign.None, CityFlag? flag = null)
    {
        (_key, _press) = (key, press);
        CustomMinimumSize = new(size, size);
        FocusMode = FocusModeEnum.None;
        if (picture is not null)
        {
            _picture = TopBar.Picture(picture, 0);
            _picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, (int)PictureEdge);
            AddChild(_picture);
        }

        // The key stands over the picture.
        _mark.SetAnchorsPreset(LayoutPreset.FullRect);
        _mark.Draw += DrawKey;
        AddChild(_mark);
        if (sign != Sign.None)
        {
            var inner = Vector2.One * size * (key.Length > 0 ? 0.5f : 0.62f);
            AddChild(new Glyph(sign, inner.X) { Size = inner, Position = ((Vector2.One * size) - inner) / 2 });
        }
        if (flag is not null)
        {
            var inner = Vector2.One * size * 0.7f;
            AddChild(new FlagSign(flag, inner.X) { Size = inner, Position = ((Vector2.One * size) - inner) / 2 });
        }
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
    }

    public Func<Tip>? Tip { get; init; }

    /// <summary>It has no ground of its own until the mouse comes, because it shares one with the buttons beside it.</summary>
    public bool IsBare { get; init; }

    /// <summary>It stands on the world with no plate below it, so nothing shows through it.</summary>
    public bool IsAlone { get; init; }

    /// <summary>The words of its key. The player can change the key while the button is there.</summary>
    public string KeyName
    {
        get => _key;
        set
        {
            if (_key != value)
            {
                _key = value;
                _mark.QueueRedraw();
            }
        }
    }

    /// <summary>The mouse is over it.</summary>
    public bool IsHovered => _isHovered;

    /// <summary>The mode of this button is on, such as the chosen speed.</summary>
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive != value)
            {
                _isActive = value;
                QueueRedraw();
            }
        }
    }

    /// <summary>The city cannot build it yet. The picture is gray, but a click still tells the way.</summary>
    public bool IsGray
    {
        get;
        set
        {
            field = value;
            if (_picture is not null)
            {
                _picture.Material = value ? Gray.Value : null;
            }
        }
    }

    /// <summary>Somebody waits for the player there. A small person stands on the corner.</summary>
    public bool HasGuest
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                if (value)
                {
                    var side = Size.X * 0.42f;
                    AddChild(Style.Quiet(new Glyph(Sign.Person, side, Style.Terracotta) { Name = "Guest", Position = new(Size.X - side - 1, Size.Y - side - 2) }));
                }
                else
                {
                    GetNodeOrNull("Guest")?.QueueFree();
                }
            }
        }
    }

    /// <summary>The key of the button was pressed, so the button moves too.</summary>
    public void Flash()
    {
        _isDown = true;
        QueueRedraw();
        CreateTween().TweenCallback(Callable.From(() =>
        {
            _isDown = false;
            QueueRedraw();
        })).SetDelay(0.12);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            var isClick = _isDown && !click.Pressed && _isHovered;
            _isDown = click.Pressed;
            QueueRedraw();
            AcceptEvent();
            if (isClick)
            {
                _press();
            }
        }
    }

    public override void _Draw()
    {
        var at = new Rect2(Vector2.Zero, Size).Grow(-1);
        if (_isDown || _isActive || _isHovered || !IsBare)
        {
            var fill = _isDown ? Style.StoneDown : _isActive ? Style.StoneActive : new Color(Style.StoneLight, _isHovered ? 1 : IsAlone ? 0.95f : 0.45f);
            DrawStyleBox(Style.Box(fill, _isActive || _isHovered ? Style.Terracotta : Style.Line, Style.Round, _isHovered && !IsBare && Size.X > WideLine ? 2 : 1), at);
        }
        if (_picture is not null)
        {
            var shift = _isDown ? 1.5f : 0;
            (_picture.OffsetTop, _picture.OffsetBottom) = (PictureEdge + shift, shift - PictureEdge);
        }
    }

    // The key lies in the corner, and it grows with the button.
    private void DrawKey()
    {
        if (_key.Length == 0)
        {
            return;
        }
        var high = Mathf.Clamp(Mathf.Round(Size.Y * 0.32f), 18, 30);
        var size = high > 21 ? Style.Lead : Style.Small;

        // A long name gets smaller letters, so it never leaves the button.
        var font = GetThemeDefaultFont();
        float Wide(int letters) => Mathf.Max(high, font.GetStringSize(_key, HorizontalAlignment.Left, -1, letters).X + 8);
        while (size > 7 && Wide(size) > Size.X - 2)
        {
            size--;
        }
        var place = new Rect2(Size - new Vector2(Mathf.Min(Wide(size), Size.X - 2) + 1, high + 1), Mathf.Min(Wide(size), Size.X - 2), high);
        _mark.DrawStyleBox(Style.Box(Style.StoneLight, new Color(Style.BronzeDark, 0.5f)), place);
        _mark.DrawString(font, new(place.Position.X, place.GetCenter().Y + (font.GetAscent(size) / 2) - (font.GetDescent(size) / 2)), _key, HorizontalAlignment.Center, place.Size.X, size, Style.SoftInk);
    }

    private void Hover(bool on)
    {
        _isHovered = on;
        _isDown &= on;
        QueueRedraw();
        TipLayer.Show(on ? Tip : null, this);
    }
}

/// <summary>One soft ground for a few buttons that belong together, such as the speeds.</summary>
internal sealed partial class SlotStrip : PanelContainer
{
    public SlotStrip()
        : this([])
    {
    }

    public SlotStrip(IReadOnlyList<Control> buttons)
    {
        AddThemeStyleboxOverride("panel", Style.Box(new Color(Style.StoneLight, 0.45f), Style.Line, Style.Round));
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Style.Quiet(this);
        AddChild(Style.Row(0, [.. buttons]));
    }
}

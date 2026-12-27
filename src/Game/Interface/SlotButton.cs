using Godot;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Goods;

namespace Terra.Game.Interface;

/// <summary>What a tooltip says: a name, what it does, what it costs, what is missing, and its key.</summary>
internal sealed record Tip(string Title, string Body = "", string Price = "", string Missing = "", string Key = "")
{
    /// <summary>Conditions with their signs, below the body.</summary>
    public TipList Conditions { get; init; } = new([]);

    /// <summary>What it makes and costs, as signs.</summary>
    public TipGoods Goods { get; init; } = new([]);

    /// <summary>The whole card of a building of the menu, in place of the other words.</summary>
    public BuildingCard? Card { get; init; }
}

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
    private readonly Texture2D? _picture;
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
        (_key, _press, _picture) = (key, press, picture);
        CustomMinimumSize = new(size, size);
        FocusMode = FocusModeEnum.None;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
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
                QueueRedraw();
            }
        }
    }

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

    /// <summary>The city does not know this yet. The picture is pale and has a scroll, but a click still tells the way.</summary>
    public bool IsUnknown
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                if (value)
                {
                    var scroll = Style.Quiet(new Glyph(Sign.Knowledge, Size.X * 0.34f, Style.TerracottaDark) { Name = "Scroll", Position = new(5, 5) });
                    AddChild(scroll);
                }
                else
                {
                    GetNodeOrNull("Scroll")?.QueueFree();
                }
                QueueRedraw();
            }
        }
    }

    /// <summary>The material that the city never had, or null. The picture is pale and has this material on its corner.</summary>
    public Texture2D? Lacks
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                GetNodeOrNull("Lacks")?.Free();
                if (value is not null)
                {
                    AddChild(Style.Quiet(new TextureRect
                    {
                        Name = "Lacks",
                        Texture = value,
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        Position = new(3, 3),
                        Size = Vector2.One * Size.X * 0.42f,
                    }));
                }
                QueueRedraw();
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
            DrawStyleBox(Style.Box(fill, _isActive || _isHovered ? Style.Terracotta : Style.Line, Style.Round), at);
        }
        if (_picture != null)
        {
            var shift = _isDown ? 1.5f : 0;
            DrawTextureRect(_picture, new Rect2(3, 2 + shift, Size.X - 6, Size.Y - 6), false, new Color(1, 1, 1, IsUnknown || Lacks is not null ? 0.38f : 1));
        }
        if (_key.Length > 0)
        {
            // A long name gets smaller letters, so it never leaves the button.
            var font = GetThemeDefaultFont();
            float Wide(int letters) => Mathf.Max(17, font.GetStringSize(_key, HorizontalAlignment.Left, -1, letters).X + 8);
            var size = Style.Small;
            while (size > 7 && Wide(size) > Size.X - 4)
            {
                size--;
            }
            var width = Mathf.Min(Wide(size), Size.X - 4);
            DrawStyleBox(Style.Box(new Color(Style.StoneLight, 0.94f), new Color(Style.BronzeDark, 0.45f), 3), new Rect2(Size.X - width - 3, Size.Y - 21, width, 18));
            DrawString(font, new(Size.X - width - 3, Size.Y - 7), _key, HorizontalAlignment.Center, width, size, Style.SoftInk);
        }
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

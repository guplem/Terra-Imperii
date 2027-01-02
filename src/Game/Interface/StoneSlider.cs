using Godot;

namespace Terra.Game.Interface;

/// <summary>A thin line with a round knob, from 0 up to a highest number. The arrows of the keyboard move it too.</summary>
internal sealed partial class StoneSlider : HSlider
{
    private const float High = 30;
    private const float Knob = 10;

    // The mouse hits the mark when it is so near, in pixels. With few numbers, each one has more room than this.
    private const float Near = 4;

    public StoneSlider()
        : this("", 0)
    {
    }

    /// <param name="key">The name for a robot.</param>
    /// <param name="value">The value at the start.</param>
    /// <param name="most">The number at the end.</param>
    /// <param name="step">The knob moves by so much.</param>
    /// <param name="wide">The least room.</param>
    public StoneSlider(string key, int value, int most = 100, int step = 5, float wide = 240)
    {
        Key = key;
        (MinValue, MaxValue, Step, Value) = (0, most, step, value);
        CustomMinimumSize = new(wide, High);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseDefaultCursorShape = CursorShape.PointingHand;

        // The wheel would change it by accident.
        Scrollable = false;
        var nothing = new StyleBoxEmpty();
        foreach (var box in (string[])["slider", "grabber_area", "grabber_area_highlight", "focus"])
        {
            AddThemeStyleboxOverride(box, nothing);
        }

        // The mouse counts from the middle of the picture, so an empty one with the size of the knob keeps the place.
        var empty = ImageTexture.CreateFromImage(Image.CreateEmpty((int)Knob * 2, (int)Knob * 2, false, Image.Format.Rgba8));
        foreach (var icon in (string[])["grabber", "grabber_highlight", "grabber_disabled"])
        {
            AddThemeIconOverride(icon, empty);
        }
        ValueChanged += _ => QueueRedraw();
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
    }

    public string Key { get; }

    /// <summary>A number with a mark below the line, such as the usual price.</summary>
    public int? Mark { get; init; }

    /// <summary>The color shows this number and not the one of the knob. So the knob is a goal, and the color what is there.</summary>
    public int? Filled
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                QueueRedraw();
            }
        }
    }

    /// <summary>A knob beside the mark goes to it. The answer is the number of now.</summary>
    public double Snap()
    {
        if (Mark is { } mark && Mathf.Abs(Value - mark) * (Size.X - (Knob * 2)) / MaxValue <= Near)
        {
            SetValueNoSignal(mark);
            QueueRedraw();
        }
        return Value;
    }

    public override void _Draw()
    {
        var middle = Size.Y / 2;
        var at = Knob + ((Size.X - (Knob * 2)) * (float)(Value / MaxValue));
        DrawStyleBox(Style.Box(Style.HollowDark, Style.HollowDark, 2, 0), new Rect2(0, middle - 2, Size.X, 4));
        var full = Filled is { } filled ? Size.X * (float)Mathf.Clamp(filled / MaxValue, 0, 1) : Mathf.Max(at, 4);
        if (full > 0)
        {
            DrawStyleBox(Style.Box(Style.Terracotta, Style.Terracotta, 2, 0), new Rect2(0, middle - 2, full, 4));
        }
        if (Mark is { } mark)
        {
            var there = Knob + ((Size.X - (Knob * 2)) * (float)(mark / MaxValue));
            DrawColoredPolygon([new(there, middle + 4), new(there + 4, middle + Knob + 4), new(there - 4, middle + Knob + 4)], Style.SoftInk);
        }
        DrawCircle(new(at, middle + 1.5f), Knob, new Color(Style.Shadow, 0.25f), true, -1, true);
        DrawCircle(new(at, middle), Knob, HasFocus(true) ? Style.BronzeDark : Style.Terracotta, true, -1, true);
        DrawCircle(new(at, middle), Knob - (HasFocus(true) ? 3 : 2), Style.StoneLight, true, -1, true);
    }
}

using Godot;

namespace Terra.Game.Interface;

/// <summary>A round seal of wax in the color of a city, with its flag. The map of a new game has the same colors.</summary>
internal sealed partial class Seal : Control
{
    private readonly Glyph _flag;

    public Seal()
        : this(44)
    {
    }

    public Seal(float size)
    {
        Style.Quiet(this);
        CustomMinimumSize = new(size, size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _flag = new Glyph(Sign.Pennant, size * 0.5f, Style.StoneLight) { Position = Vector2.One * size * 0.25f, Size = Vector2.One * size * 0.5f };
        AddChild(_flag);
    }

    public Color Color
    {
        get;
        set
        {
            field = value;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var (middle, radius) = (Size / 2, (Mathf.Min(Size.X, Size.Y) / 2) - 2);
        DrawCircle(middle + new Vector2(0, 2), radius + 0.5f, new Color(Style.Shadow, 0.22f * Color.A), true, -1, true);
        DrawCircle(middle, radius, Color, true, -1, true);
        DrawArc(middle, radius - 0.5f, 0, Mathf.Tau, 48, new Color(Color.Darkened(0.35f), Color.A), 1, true);
        DrawArc(middle, radius - 3, 0, Mathf.Tau, 48, new Color(Style.StoneLight, 0.45f * Color.A), 1, true);
    }
}

using Godot;

namespace Terra.Game.Interface;

/// <summary>The number of an order in the list of a person. The same circle stands on the ground, where it happens.</summary>
internal sealed partial class StepNumber : Control
{
    public const float Side = 24;

    private int _number;
    private bool _isNow;

    public StepNumber()
    {
        Style.Quiet(this);
        CustomMinimumSize = new(Side, Side);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    /// <param name="number">The number, or 0 for a small dot: the person chose this alone.</param>
    /// <param name="isNow">It happens now, so it is gold.</param>
    public void Set(int number, bool isNow)
    {
        if ((_number, _isNow) == (number, isNow))
        {
            return;
        }
        (_number, _isNow) = (number, isNow);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var middle = Vector2.One * Side / 2;
        if (_number == 0)
        {
            DrawCircle(middle, 3.5f, Style.Accent, antialiased: true);
            return;
        }
        DrawCircle(middle, (Side / 2) - 1, _isNow ? Style.StoneActive : Style.Marble, antialiased: true);
        DrawCircle(middle, (Side / 2) - 1, _isNow ? Style.Terracotta : Style.BronzeDark, false, 1.5f, true);
        var text = $"{_number}";
        var wide = Style.Strong.GetStringSize(text, fontSize: Style.Small).X;
        var high = Style.Strong.GetAscent(Style.Small) - Style.Strong.GetDescent(Style.Small);
        DrawString(Style.Strong, new((Side - wide) / 2, (Side + high) / 2), text, fontSize: Style.Small, modulate: Style.Ink);
    }
}

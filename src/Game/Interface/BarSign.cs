using Godot;

namespace Terra.Game.Interface;

/// <summary>A sign of the top bar with a place for "!" on its corner. The warning comes and goes, and nothing moves.</summary>
internal sealed partial class BarSign : Control
{
    private const float BadgeSide = 15;
    private readonly Glyph _sign;
    private readonly Glyph _badge = new(Sign.Warning, BadgeSide, Style.Care) { Size = Vector2.One * BadgeSide, Visible = false };

    public BarSign()
        : this(Sign.None)
    {
    }

    public BarSign(Sign sign)
    {
        Style.Quiet(this);
        const float side = TopBar.SignSide;
        CustomMinimumSize = new(side + 4, side);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddChild(_sign = new Glyph(sign, side, Style.Ink) { Size = Vector2.One * side });
        _badge.Position = new(side - BadgeSide + 5, side - BadgeSide + 3);
        AddChild(_badge);
    }

    /// <param name="color">The color of the sign, or null when all is well.</param>
    /// <param name="hasWarning">It shows the "!".</param>
    public void Show(Color? color, bool hasWarning)
    {
        _sign.Color = color ?? Style.Ink;
        (_badge.Visible, _badge.Color) = (hasWarning, color ?? Style.Care);
    }
}

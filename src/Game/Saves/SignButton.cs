using Godot;
using Terra.Game.Interface;

namespace Terra.Game.Saves;

/// <summary>Makes a small button of a page that has only a sign, such as an arrow.</summary>
internal static class SignButton
{
    /// <param name="key">The name for a robot.</param>
    /// <param name="glyph">The sign. The caller can change it later.</param>
    /// <param name="press">What it does.</param>
    /// <param name="side">The length of each side.</param>
    /// <param name="kind">How much it asks for the eye.</param>
    public static StoneButton Of(string key, Glyph glyph, Action press, float side, ButtonKind kind)
    {
        var button = new StoneButton(key, "", press, Style.Name, kind, side / 2)
        {
            CustomMinimumSize = new(side, side),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        var edge = (side - glyph.CustomMinimumSize.X) / 2;
        glyph.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        (glyph.OffsetLeft, glyph.OffsetTop, glyph.OffsetRight, glyph.OffsetBottom) = (edge, edge, -edge, -edge);
        button.AddChild(glyph);
        return button;
    }
}

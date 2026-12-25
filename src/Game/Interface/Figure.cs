using Godot;

namespace Terra.Game.Interface;

/// <summary>
/// A number that moves nothing beside it. All digits have the same width, and the room for one more digit stays when the
/// number gets shorter again.
/// </summary>
internal sealed partial class Figure : Label
{
    private readonly string _widest = "";
    private int _letters;

    public Figure()
    {
    }

    /// <param name="widest">The longest text that it has room for from the start, such as "000".</param>
    public Figure(string widest, int size = Style.Lead)
    {
        _widest = widest;
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddThemeFontSizeOverride("font_size", size);
        AddThemeColorOverride("font_color", Style.Ink);
    }

    // The letters of the theme are ready only inside the scene.
    public override void _Ready() => Reserve(_widest);

    public void Say(string text, Color? color = null)
    {
        AddThemeColorOverride("font_color", color ?? Style.Ink);
        if (Text == text)
        {
            return;
        }
        Text = text;
        if (text.Length > _letters && IsInsideTree())
        {
            Reserve(text);
        }
    }

    private void Reserve(string text)
    {
        _letters = Mathf.Max(_letters, text.Length);
        var wide = GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, GetThemeFontSize("font_size")).X;
        CustomMinimumSize = new(Mathf.Max(CustomMinimumSize.X, Mathf.Ceil(wide)), 0);
    }
}

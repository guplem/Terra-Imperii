using Godot;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>
/// What happens now, below the name: at most five words, and then the place that can help. Dark is normal, amber with "!"
/// waits, and red with a triangle is a danger. With nothing to say, there is no line.
/// </summary>
internal sealed partial class StateLine : HBoxContainer
{
    private const float SignSize = 19;
    private const float LinkPicture = 24;
    private readonly Glyph _sign = new(Sign.Warning, SignSize) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label _words = Style.Text("", Style.Lead);
    private readonly HBoxContainer _link = Style.Row(0);
    private (string, Level) _shown;

    public StateLine()
    {
        AddThemeConstantOverride("separation", 7);
        Style.Quiet(this);
        AddChild(_sign);
        AddChild(_words);
        AddChild(_link);
        Visible = false;
    }

    public void Set(string words, Level level = Level.Good)
    {
        if (_shown == (words, level))
        {
            return;
        }
        _shown = (words, level);
        Visible = words.Length > 0;
        _words.Text = words;
        var color = level == Level.Good ? Style.Ink : Style.Of(level);
        _words.AddThemeColorOverride("font_color", color);
        _sign.Visible = level != Level.Good;
        (_sign.Sign, _sign.Color) = (level == Level.Bad ? Sign.Danger : Sign.Warning, color);
    }

    /// <summary>The place or the person that can help. A click leads there. Null takes it away.</summary>
    public void LinkTo(WordButton? link)
    {
        Style.Clear(_link);
        if (link is not null)
        {
            _link.AddChild(link);
        }
    }

    /// <summary>A link to a place, with an arrow, its picture and its name.</summary>
    public static WordButton Link(Texture2D? picture, string name, Action press)
    {
        var inside = Style.Row(5, new Glyph(Sign.Right, 12, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        if (picture is not null)
        {
            inside.AddChild(TopBar.Picture(picture, LinkPicture));
        }
        inside.AddChild(Style.Text(name, Style.Small));
        return new WordButton(inside, press) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    }
}

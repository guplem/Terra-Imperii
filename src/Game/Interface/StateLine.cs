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
    private const int Gap = 7;
    private readonly Glyph _sign = new(Sign.Warning, SignSize) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label _words = Style.Text("", Style.Lead);
    private readonly HBoxContainer _counts = Style.Row(Style.Near);
    private readonly HBoxContainer _link = Style.Row(0);
    private (string, Level) _shown;

    public StateLine()
    {
        AddThemeConstantOverride("separation", Gap);
        Style.Quiet(this);
        _words.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        foreach (var part in (Control[])[_sign, _words, _counts, _link])
        {
            AddChild(part);
        }
        (_counts.Visible, _link.Visible) = (false, false);
        Visible = false;
    }

    /// <summary>The line is never wider. First the name of the link goes away, and then the words get an end with dots.</summary>
    public float Room { get; init; } = float.MaxValue;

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
        Fit();
    }

    /// <summary>The place or the person that can help. A click leads there. Null takes it away.</summary>
    public void LinkTo(WordButton? link)
    {
        Style.Clear(_link);
        _link.Visible = link is not null;
        if (link is not null)
        {
            _link.AddChild(link);
        }
        Fit();
    }

    /// <summary>Goods with their numbers behind the words.</summary>
    public void Count(IReadOnlyList<Control> counts)
    {
        Style.Clear(_counts);
        _counts.Visible = counts.Count > 0;
        foreach (var count in counts)
        {
            _counts.AddChild(count);
        }
        Fit();
    }

    /// <summary>A link to a place, with an arrow, its picture and its name.</summary>
    public static WordButton Link(Texture2D? picture, string name, Action press)
    {
        var inside = Style.Row(5, new Glyph(Sign.Right, 12, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        if (picture is not null)
        {
            inside.AddChild(TopBar.Picture(picture, LinkPicture));
        }
        var words = Style.Text(name, Style.Small);
        words.Name = LinkName;
        inside.AddChild(words);
        return TipLayer.For(new WordButton(inside, press) { Name = "Goal", IsLink = true, SizeFlagsVertical = SizeFlags.ShrinkCenter, AccessibilityName = name }, () => new(name));
    }

    private const string LinkName = "LinkName";

    private void Fit()
    {
        var wide = Mathf.Ceil(Style.WideOf(_words.Text, Style.Lead)) + 1;
        float Rest() => (_sign.Visible ? SignSize + Gap : 0) + (_counts.Visible ? _counts.GetCombinedMinimumSize().X + Gap : 0) + (_link.Visible ? _link.GetCombinedMinimumSize().X + Gap : 0);
        if (_link.FindChild(LinkName, true, false) is Label name)
        {
            name.Visible = true;
            name.Visible = wide + Rest() <= Room;
        }
        _words.CustomMinimumSize = new(Mathf.Max(0, Mathf.Min(wide, Room - Rest())), 0);
    }
}

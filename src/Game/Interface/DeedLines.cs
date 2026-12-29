using Godot;
using Terra.Game.Play;
using Terra.Play.Orders;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>What a right click does, in two lines: the deed, and what follows from it. Over bare ground, only two feet.</summary>
internal sealed partial class DeedLines : VBoxContainer
{
    private const float MostWide = 300;

    private readonly Glyph _sign = new(Sign.Feet, 19);
    private readonly Label _title = Style.Text("", Style.Lead, Style.Ink);
    private readonly Label _result = Style.Text("", Style.Body, Style.SoftInk);
    private readonly Label _more = Style.Text("", Style.Small, Style.TerracottaDark);
    private (Foretold Deed, int More, bool Teaches, string Help)? _shown;

    public DeedLines()
    {
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 1);
        _title.AutowrapMode = _result.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        AddChild(Style.Row(7, _sign, _title));
        AddChild(_result);
        AddChild(_more);
    }

    public static Sign SignOf(Answer answer, bool hasPin = false) => hasPin ? Sign.Pin : answer switch
    {
        Answer.No => Sign.Warning,
        Answer.Go => Sign.Center,
        Answer.Carry => Sign.PutDown,
        Answer.Fight => Sign.Attack,
        Answer.Guard => Sign.Hold,
        _ => Sign.Build,
    };

    /// <summary>Shows a row. It makes nothing new when the words are the same.</summary>
    /// <param name="texts">The words of the game.</param>
    /// <param name="seen">What the click does.</param>
    /// <param name="teaches">The last line explains the hold.</param>
    /// <param name="help">In a mode, how to choose and to leave. It stays below each deed.</param>
    public void Show(Texts texts, Foreseen seen, bool teaches, string help = "")
    {
        var deed = seen.Deed;
        if (_shown is { } old && old.More == seen.More && old.Teaches == teaches && old.Help == help && deed.Says(old.Deed))
        {
            return;
        }
        _shown = (deed, seen.More, teaches, help);
        var more = help.Length > 0 ? help : seen.More == 0 ? "" : texts["deed.more", seen.More] + (teaches ? $" · {texts["deed.hold"]}" : "");
        (_sign.Sign, _sign.Color) = (deed.Sign == Answer.Go ? Sign.Feet : SignOf(deed.Sign, deed.HasPin), deed.IsRefused ? Style.Bad : deed.HasPin ? Style.TerracottaDark : Style.Accent);
        _title.Visible = !deed.IsQuiet;
        Style.Say(_title, deed.Title, MostWide);
        _title.AddThemeColorOverride("font_color", deed.IsRefused ? Style.Bad : Style.Ink);
        _result.Visible = deed.Result.Length > 0 && !deed.IsQuiet;
        Style.Say(_result, deed.Result, MostWide);
        (_more.Text, _more.Visible) = (more, more.Length > 0);
        _more.AddThemeColorOverride("font_color", help.Length > 0 ? Style.SoftInk : Style.TerracottaDark);
        ResetSize();
    }
}

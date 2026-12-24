using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.History;
using Terra.Play.Words;

namespace Terra.Game.History;

/// <summary>
/// One line of the page that a click follows. It changes its words in place, because a click needs the same button for
/// the press and for the release, and the numbers of a large city change all the time.
/// </summary>
internal sealed class LifeLine
{
    private readonly Label? _value;
    private readonly Glyph? _sign;
    private readonly Label _text;
    private readonly EffortPicker? _effort;
    private LifeRow _row;

    /// <param name="row">What it shows first.</param>
    /// <param name="width">The least width of the words.</param>
    /// <param name="isProblem">A problem begins with a sign, and another line with its value.</param>
    /// <param name="follow">What a click does.</param>
    /// <param name="help">The second line of the tip.</param>
    /// <param name="play">It knows the choices of the player.</param>
    public LifeLine(LifeRow row, float width, bool isProblem, Action<LifeRow> follow, string help, PlayState play)
    {
        _row = row;
        _text = Style.Paragraph("", width, Style.Body);
        Control first = isProblem ? _sign = new Glyph(Sign.News, 18, Style.Ink) : _value = Style.Text("", Style.Body, Style.Ink);
        if (_value is not null)
        {
            _value.CustomMinimumSize = new(42, 0);
            _value.HorizontalAlignment = HorizontalAlignment.Right;
        }
        _effort = row.Work is { } work ? new EffortPicker(play, work) : null;
        Button = TipLayer.For(new WordButton(Style.Row(9, first, _text), () => follow(_row)), () => new(_row.Text, _row.IsDone ? "" : help));
        Whole = _effort is null ? Button : Style.Row(5, Button, _effort);
        Show(row);
    }

    public WordButton Button { get; }

    /// <summary>The button, and beside it the choice of the work.</summary>
    public Control Whole { get; }

    public void Show(LifeRow row)
    {
        _row = row;
        _text.Text = row.Text;
        Button.IsPlain = row.IsDone || (row.Things.Count == 0 && row.Notice is null or { Target: 0, Build: null, At: null });
        _effort?.Refresh();
        if (_value is not null)
        {
            _value.Text = row.Value;
            _value.AddThemeColorOverride("font_color", Style.Of(row.Level));
        }
        if (_sign is not null)
        {
            (_sign.Sign, _sign.Color) = row.IsDone ? (Sign.Done, Style.Good) : (row.Level switch { Level.Bad => Sign.Danger, Level.Low => Sign.Warning, _ => Sign.News }, Style.Of(row.Level));
        }
    }
}

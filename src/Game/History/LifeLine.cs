using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.History;
using Terra.Play.Words;

namespace Terra.Game.History;

/// <summary>
/// One problem with its whole sentence. A click goes to its place. It changes its words in place, because a click needs the
/// same button for the press and for the release, and the numbers of a large city change all the time.
/// </summary>
internal sealed class LifeLine
{
    private const float Words = CommandRow.Room - 48;
    private readonly Glyph _sign = new(Sign.News, 18, Style.Ink);
    private readonly Label _text = Style.Paragraph("", Words, Style.Small);
    private LifeRow? _row;

    /// <param name="play">It follows the line.</param>
    /// <param name="place">The number of the problem.</param>
    /// <param name="name">Its name for a robot game.</param>
    /// <param name="live">Where it hears of each new look.</param>
    public LifeLine(PlayState play, int place, string name, List<Action<LifeSheet>> live)
    {
        Button = TipLayer.For(new WordButton(Style.Row(9, _sign, _text), () => play.Follow(_row!)) { Name = name, IsBare = true }, () => new(_row?.Text ?? "", play.Texts["life.go"]));
        live.Add(sheet => Show(sheet.Problems.ElementAtOrDefault(place)));
    }

    public WordButton Button { get; }

    private void Show(LifeRow? row)
    {
        if (row is null)
        {
            return;
        }
        _row = row;
        _text.Text = row.Text;
        Button.IsPlain = row.Things.Count == 0 && row.Notice is null or { Target: 0, Build: null, At: null };
        (_sign.Sign, _sign.Color) = (row.Level switch { Level.Bad => Sign.Danger, Level.Low => Sign.Warning, _ => Sign.News }, Style.Of(row.Level));
    }
}

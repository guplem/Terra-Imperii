using Godot;
using Terra.Game.Interface;
using Terra.Play.History;
using Terra.Play.Keys;
using Terra.Sim.Goods;
using Terra.Sim.History;

namespace Terra.Game.History;

/// <summary>The page of the statistics: one row for each number, with its picture, its name, this year and the total.</summary>
internal sealed partial class LifePanel
{
    // Room for "1,234,567", so no number ever moves the names.
    private static readonly float NumberWide = Mathf.Ceil(Style.WideOf("1.234.567", Style.Body)) + Style.Near;

    private void Build(StatisticSheet first)
    {
        Style.Clear(this);
        _live.Clear();
        var page = Style.Column(7, Head(new Glyph(Sign.Chart, 28, Style.TerracottaDark), _play.Imperium, null, _play.ToggleLife, Texts.KeyOf(KeyActions.Life), hasMore: false), new PartLine(), Pages());
        if (first.Beginning.Length > 0)
        {
            page.AddChild(Style.Paragraph(first.Beginning, Wide, Style.Small, Style.SoftInk));
        }
        if (first.Rows.Count == 0)
        {
            var words = Style.Paragraph(first.Empty, Wide, Style.Body, Style.SoftInk);
            words.Name = "StatisticNone";
            page.AddChild(words);
            AddChild(page);
            return;
        }

        // The names of the columns stay in sight while the wheel moves the rows.
        page.AddChild(Columns(first, Style.Text(""), Heading(first.HasYears ? "statistic.year" : ""), Heading("statistic.total")));
        var rows = Style.Column(5);
        foreach (var row in first.Rows)
        {
            rows.AddChild(StatisticLine(first, row));
        }
        page.AddChild(Rest(rows));
        AddChild(page);
    }

    private HBoxContainer StatisticLine(StatisticSheet first, StatisticRow row)
    {
        var (year, total) = (Number(NumberWide, Style.SoftInk), Number(NumberWide, Style.Ink));
        var next = Style.Text("", Style.Mark, Style.TerracottaDark);
        next.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var names = Style.Column(0, Style.Text(row.Name), next);
        (names.SizeFlagsHorizontal, names.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
        var line = Columns(first, Style.Row(Style.Near, StatisticSigns.Picture(_studio, row.Statistic, PictureSize), names), year, total);
        line.Name = $"Statistic{row.Statistic}";
        _live.Add(sheet =>
        {
            if (sheet.Statistics?.Rows.FirstOrDefault(item => item.Statistic == row.Statistic) is { } now)
            {
                (next.Text, next.Visible) = (now.Next, now.Next.Length > 0);
                (year.Text, total.Text, line.AccessibilityName) = (now.InYear, now.Total, $"{now.Name}: {now.Total}");
            }
        });
        return TipLayer.For(line, () => new(row.Name, row.Help));
    }

    private static HBoxContainer Columns(StatisticSheet sheet, Control name, Label year, Label total)
    {
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        year.Visible = sheet.HasYears;
        return Style.Row(0, name, year, total);
    }

    private Label Heading(string key)
    {
        var label = Number(NumberWide, Style.TerracottaDark);
        label.AddThemeFontSizeOverride("font_size", Style.Small);
        label.Text = key.Length > 0 ? Texts[key] : "";
        return label;
    }
}

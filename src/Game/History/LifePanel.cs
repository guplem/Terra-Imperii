using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.History;
using Terra.Play.Keys;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Goods;
using Terra.Sim.History;

namespace Terra.Game.History;

/// <summary>
/// The page about the life of the city: what is wrong now, one chart, and what stands behind it. All other lines, charts
/// and sentences are behind the arrow. The time goes on, and the player still sees the city beside it.
/// </summary>
internal sealed partial class LifePanel : PageFrame
{
    private const float High = 156;
    private const float LowChart = 132;
    private const float PictureSize = 22;
    private const int MostNumbers = 5;
    private const ulong Milliseconds = 500;

    private readonly PlayState _play;
    private readonly IconStudio _studio;

    // What changes in place, so a click needs no new button and a chart below the mouse stays the same one.
    private readonly List<Action<LifeSheet>> _live = [];
    private LifeSheet? _sheet;
    private string _food = "Food";
    private string _shape = "";
    private int[] _selected = [];
    private ulong _looked;

    public LifePanel(PlayState play, IconStudio studio)
    {
        (_play, _studio) = (play, studio);
        Visible = false;
    }

    public LifePanel()
        : this(null!, null!)
    {
    }

    protected override Texts Texts => _play.Texts;

    /// <summary>Changes the words and the lines in place.</summary>
    public void Refresh()
    {
        // The panel of a new selection has the same place. Without this, a click on a house does nothing.
        int[] selected = [.. _play.Selection.Items];
        var isNewSelection = IsOpen && selected.Except(_selected).Any();
        _selected = selected;
        if (_play.IsLifeOpen && (_play.Mode == Mode.Leading || isNewSelection))
        {
            _play.ClosePages();
        }
        var isNew = _play.IsLifeOpen && !IsOpen;
        IsOpen = _play.IsLifeOpen;
        if (!IsOpen)
        {
            return;
        }
        if (isNew || !_shape.StartsWith($"{_play.LifePage}{_play.LifeTime}|", StringComparison.Ordinal) || Time.GetTicksMsec() - _looked >= Milliseconds)
        {
            Look();
        }
        Put();
    }

    protected override void Again() => Look();

    private void Look()
    {
        _looked = Time.GetTicksMsec();
        var sheet = LifeWords.Of(_play.World, Texts, _play.LifePage, _play.LifeTime);
        _sheet = sheet;
        if (sheet.Statistics is { } statistics)
        {
            Show(sheet, $"{_play.LifePage}{_play.LifeTime}|{statistics.HasYears}{statistics.Beginning}{string.Join(',', statistics.Rows.Select(row => row.Statistic))}", () => Build(statistics));
            return;
        }
        var chart = ChartOf(sheet);
        var shape = $"{_play.LifePage}{_play.LifeTime}|{HasRest}{chart.Name}|{string.Join(',', Shown(sheet).Select(row => $"{row.Brief}{row.Work}"))}|{sheet.Rows.Count}|{sheet.Problems.Count}|{sheet.Charts.Count}|{sheet.Growth?.Families.Count}{sheet.Growth?.Births.Count}|{string.Join(',', Goods(sheet).Select(item => $"{item.Name}{Number(item, Goods(sheet).Length)}"))}";
        Show(sheet, shape, () => Build(sheet, chart));
    }

    private void Show(LifeSheet sheet, string shape, Action build)
    {
        // A new page takes the button away below a finger that is still down, and the click gets lost.
        if (shape != _shape && (_shape.Length == 0 || !Input.IsMouseButtonPressed(MouseButton.Left)))
        {
            _shape = shape;
            build();
        }

        // The parts of the old page do not fit the sheet of the new one, such as the charts to the statistics. The next look builds it.
        if (shape == _shape)
        {
            _live.ForEach(change => change(sheet));
        }
    }

    // The food has some charts, and one of them is on the page. The other pages with charts have one.
    private Chart ChartOf(LifeSheet sheet) => sheet.Charts.FirstOrDefault(chart => chart.Name == _food) ?? sheet.Charts[0];

    // A good that nobody has and nobody uses says nothing.
    private static Chart[] Goods(LifeSheet sheet) => sheet.Charts.Count <= 2 ? []
        : [.. sheet.Charts.Where(chart => chart.Name == "Food" || chart.Lines[0].Points.Any(point => point.Value > 0) || chart.Bars.Any(bars => bars.Steps.Any(step => step.Value > 0)))];

    private void Build(LifeSheet sheet, Chart chart)
    {
        Style.Clear(this);
        _live.Clear();
        var now = Line(sheet.Now);
        var page = Style.Column(7, Head(new Glyph(Sign.Chart, 28, Style.TerracottaDark), _play.Imperium, null, _play.ToggleLife, Texts.KeyOf(KeyActions.Life)), new PartLine(), Pages(), now);
        TipLayer.For(now, () => new(now.AccessibilityName));
        var linked = "";
        _live.Add(sheet =>
        {
            var row = sheet.Problems is [var first, ..] ? first : null;
            var link = $"{sheet.Now}";
            if (link != linked)
            {
                linked = link;
                Tell(now, sheet.Now, row is null || (row.Things.Count == 0 && row.Notice is null or { Target: 0, Build: null, At: null }) ? null : Link());
            }
        });
        var title = Title(chart);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        page.AddChild(Style.Row(Style.Near, title, Times()));
        page.AddChild(Drawing(chart.Name, HasRest ? LowChart : High, !HasRest));
        if (Goods(sheet) is { Length: > 0 } goods)
        {
            page.AddChild(GoodChoice(goods, chart));
        }
        if (Below(sheet) is { } below)
        {
            page.AddChild(new PartLine());
            page.AddChild(below);
        }
        if (HasRest)
        {
            page.AddChild(new PartLine());
            page.AddChild(Rest(More(sheet)));
        }
        AddChild(page);
    }

    // The words of the link stay the same: the line before it says what is wrong.
    private WordButton Link()
    {
        var link = StateLine.Link(null, Texts["verb.Center"], () =>
        {
            // The people of the same problem change, so the click asks for the row of this moment.
            if (_sheet?.Problems is [var worst, ..])
            {
                _play.Follow(worst);
            }
        });
        link.Name = "LifeHelp";
        return link;
    }

    private HBoxContainer Pages()
    {
        var pages = Enum.GetValues<LifePage>();
        return Style.Row(0, new Steps([.. pages.Select(page => new Step(Texts[$"life.page.{page}"], () => _play.OpenLife(page), $"Life{page}"))], Array.IndexOf(pages, _play.LifePage)));
    }

    // The time stands at the right end of the title, because it is a choice for the charts. Beside five pages it has no room in Spanish.
    private Steps Times()
    {
        var times = Enum.GetValues<LifeTime>();
        return new([.. times.Select(time => new Step(Texts[$"life.time.{time}"], () => _play.LifeTime = time, $"Time{time}"))], Array.IndexOf(times, _play.LifeTime));
    }

    // The name of the chart, the value of now, and how it changed.
    private HBoxContainer Title(Chart chart)
    {
        var (count, arrow, change) = (Style.Text("", Style.Lead), new Glyph(Sign.None, 12) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Style.Text(""));
        var row = Style.Row(7, Style.Text(chart.Title, Style.Name, Style.Ink, true), count, arrow, change);
        var sentence = "";
        _live.Add(sheet =>
        {
            var now = ChartOf(sheet);
            row.AccessibilityName = sentence = now.Sentence;
            if (now.Head is { } head)
            {
                count.Text = head.Count;
                count.AddThemeColorOverride("font_color", head.Level == Level.Good ? Style.Ink : Style.Of(head.Level));
                (arrow.Visible, change.Text) = (head.Change != 0, head.Change == 0 ? "" : head.Amount);
                (arrow.Sign, arrow.Color) = head.Change > 0 ? (Sign.Up, Style.Good) : (Sign.Down, Style.Bad);
                change.AddThemeColorOverride("font_color", arrow.Color);
            }
        });
        return TipLayer.For(row, () => new(chart.Title, sentence));
    }

    private ChartView Drawing(string name, float high, bool isSimple)
    {
        var view = new ChartView(Texts, Wide, high) { Name = $"Chart{name}" };
        _live.Add(sheet =>
        {
            if (sheet.Charts.FirstOrDefault(chart => chart.Name == name) is { } chart)
            {
                view.Show(isSimple ? chart.Simple : chart, sheet, chart);
            }
        });
        return view;
    }

    private static string Number(Chart good, int count) => count > MostNumbers ? "" : good.Head?.Count ?? "";

    // Each good is one step. With many of them, only the picture has room, and the title has the number of the chosen one.
    private Steps GoodChoice(Chart[] goods, Chart chosen) => new(
        [.. goods.Select(item => new Step(Number(item, goods.Length), () =>
        {
            _food = item.Name;
            Callable.From(Again).CallDeferred();
        }, $"Show{item.Name}", () => new(item.Title, _sheet?.Charts.FirstOrDefault(chart => chart.Name == item.Name)?.Sentence ?? ""), item.Name == "Food" ? new Glyph(Sign.Food, PictureSize, Style.SoftInk) : TopBar.Picture(_studio.Of(Enum.Parse<Good>(item.Name)), PictureSize)))],
        Array.FindIndex(goods, item => item.Name == chosen.Name))
    { SizeFlagsHorizontal = SizeFlags.ShrinkBegin };

    // The rest: each line of the chart, the other charts, and all sentences.
    private VBoxContainer More(LifeSheet sheet)
    {
        var all = Style.Column(6);
        Label Say(Func<LifeSheet, string> text)
        {
            var words = Style.Paragraph("", Wide, Style.Small, Style.SoftInk);
            _live.Add(sheet => (words.Text, words.Visible) = (text(sheet), text(sheet).Length > 0));
            return words;
        }
        all.AddChild(Say(sheet => ChartOf(sheet).Sentence));
        all.AddChild(Say(sheet => sheet.Growth?.Outlook ?? ""));
        all.AddChild(Say(sheet => sheet.IsWell ? Texts["life.no-problems"] : ""));
        for (var i = 0; i < sheet.Problems.Count; i++)
        {
            all.AddChild(new LifeLine(_play, i, $"LifeProblem{i}", _live).Button);
        }
        if (_play.LifePage == LifePage.Work)
        {
            // The name stands once above all steps, as in the panel of the workplace.
            var title = Style.Text(Texts["importance.title"], Style.Small, Style.TerracottaDark);
            (title.SizeFlagsHorizontal, title.HorizontalAlignment) = (SizeFlags.ExpandFill, HorizontalAlignment.Right);
            all.AddChild(TipLayer.For(title, () => new(Texts["importance.title"], $"{Texts["importance.help"]} {Texts["importance.everywhere"]}")));
            for (var i = 0; i < sheet.Rows.Count; i++)
            {
                all.AddChild(Importance(sheet.Rows[i], i));
            }
        }
        if (_play.LifePage == LifePage.People)
        {
            foreach (var chart in sheet.Charts.Skip(1))
            {
                all.AddChild(Style.Text(chart.Title, Style.Body, Style.TerracottaDark));
                all.AddChild(Drawing(chart.Name, LowChart, false));
                all.AddChild(Say(sheet => sheet.Charts.First(other => other.Name == chart.Name).Sentence));
            }
        }
        var marks = Style.Quiet(new HFlowContainer());
        marks.AddThemeConstantOverride("h_separation", 12);
        foreach (var mark in sheet.Marks.Select(mark => mark.Kind).Distinct().Order())
        {
            marks.AddChild(Style.Row(5, new MarkSign(mark), Style.Text(Texts[$"life.legend.{mark}"], Style.Small, Style.SoftInk)));
        }
        all.AddChild(marks);
        all.AddChild(Say(sheet => sheet.Beginning));
        return all;
    }

    // The same choice as in the panel of the workplace.
    private HBoxContainer Importance(LifeRow row, int place)
    {
        var name = Style.Text("", Style.Small);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var picker = new ImportancePicker(_play, row.Work!.Value);
        _live.Add(sheet =>
        {
            picker.Refresh();
            if (sheet.Rows.ElementAtOrDefault(place) is { } now)
            {
                name.Text = $"{now.Text}  {now.Value}";
            }
        });
        return Style.Row(Style.Near, name, picker);
    }
}

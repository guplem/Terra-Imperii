using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.History;
using Terra.Play.Keys;
using Terra.Play.Words;
using Terra.Sim.History;

namespace Terra.Game.History;

/// <summary>
/// The page about the life of the city: four pages of charts, each with a sentence above it. The time goes on, and the
/// player still sees the city beside it.
/// </summary>
internal sealed partial class LifePanel : MarblePlate
{
    private const float LeastTop = 62;
    private const float Side = 14;
    private const float Half = 348;
    private const float Gap = 18;
    private const float Whole = (2 * Half) + Gap;
    private const float LowChart = 176;
    private const float HighChart = 210;
    /// <summary>The room for the three buttons of a kind of work.</summary>
    private const float Choice = 170;
    private const float LeastChart = 128;
    private const float AroundFourCharts = 270;
    private const float AroundGrowth = 510;
    private const ulong Milliseconds = 500;

    private readonly PlayState _play;
    private readonly List<(Label Sentence, ChartView View)> _charts = [];
    private readonly List<LifeLine> _rowLines = [];
    private readonly List<LifeLine> _problemLines = [];
    private readonly List<LifeLine> _familyLines = [];
    private readonly List<LifeLine> _birthLines = [];
    private VBoxContainer? _families;
    private VBoxContainer? _births;
    private Label? _outlook;
    private PartLine? _end;
    private bool _isWell;
    private VBoxContainer? _rows;
    private VBoxContainer? _problems;
    private Label? _beginning;
    private HBoxContainer? _legend;
    private MarkKind[] _marks = [];
    private (LifePage Page, LifeTime Time)? _built;
    private int[] _selected = [];
    private ulong _looked;

    public LifePanel(PlayState play)
        : base(14)
    {
        _play = play;
        Visible = false;
    }

    public LifePanel()
        : this(null!)
    {
    }

    private Texts Texts => _play.Texts;

    private static float Top => Mathf.Max(LeastTop, TopBar.End + 6);

    /// <summary>Changes the words and the lines in place, so a chart under the mouse stays the same one.</summary>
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
        var isOther = _built is not { } built || built.Page != _play.LifePage || built.Time != _play.LifeTime;
        if (isNew || isOther || Time.GetTicksMsec() - _looked >= Milliseconds)
        {
            _looked = Time.GetTicksMsec();
            Show(LifeWords.Of(_play.World, Texts, _play.LifePage, _play.LifeTime), isOther);
        }
        ResetSize();
        var screen = GetViewportRect().Size;
        var top = Top;
        Scale = Vector2.One * Mathf.Min(1, Mathf.Min((screen.X - (2 * Side)) / Size.X, (screen.Y - top - 6) / Size.Y));

        // Always the same place, so the buttons do not move away from the mouse when the page changes.
        Position = new(Side, top);
    }

    private void Show(LifeSheet sheet, bool isOther)
    {
        if (isOther)
        {
            _built = (_play.LifePage, _play.LifeTime);
            Build(sheet);
        }
        foreach (var (chart, (sentence, view)) in sheet.Charts.Zip(_charts))
        {
            sentence.Text = chart.Sentence;
            sentence.AddThemeColorOverride("font_color", chart.Level == Level.Good ? Style.Ink : Style.Of(chart.Level));
            view.Show(chart, sheet);
        }
        _beginning!.Text = sheet.Beginning;
        _beginning.Visible = sheet.Beginning.Length > 0;
        ShowLegend([.. sheet.Marks.Select(mark => mark.Kind).Distinct().Order()]);
        Fill(_rows, _rowLines, sheet.Rows, "LifeRow", Half - 78);
        if (sheet.Growth is { } growth && _outlook is not null)
        {
            Fill(_families, _familyLines, growth.Families, "LifeFamily", Half - 56);
            Fill(_births, _birthLines, growth.Births, "LifeBirth", Half - 56);
            _outlook.Text = growth.Outlook;
        }
        if (_isWell != sheet.IsWell)
        {
            // The words "all is well" stand in the place of the problems.
            _isWell = sheet.IsWell;
            Style.Clear(_problems!);
        }
        _end!.Visible = _problems!.Visible = _isWell || sheet.Problems.Count > 0;
        Fill(_problems, _problemLines, sheet.Problems, "LifeProblem", Whole - 56);
    }

    private void Build(LifeSheet sheet)
    {
        Style.Clear(this);
        _charts.Clear();
        _rowLines.Clear();
        _problemLines.Clear();
        _familyLines.Clear();
        _birthLines.Clear();
        (_rows, _families, _births, _outlook) = (null, null, null, null);
        _marks = [];
        var page = Style.Column(8, Head(), Times());
        page.AddChild(_beginning = Style.Paragraph("", Whole, Style.Small, Style.SoftInk));
        page.AddChild(new PartLine());
        page.AddChild(_legend = Style.Row(6));
        var grid = Style.Quiet(new GridContainer { Columns = 2 });
        grid.AddThemeConstantOverride("h_separation", (int)Gap);
        grid.AddThemeConstantOverride("v_separation", 8);

        // With large letters the screen has less room. Lower charts leave the letters large.
        var high = sheet.Growth is not null ? Mathf.Clamp(GetViewportRect().Size.Y - Top - AroundGrowth, LeastChart, LowChart) : sheet.Charts.Count <= 2 ? HighChart : Mathf.Clamp((GetViewportRect().Size.Y - Top - AroundFourCharts) / 2, LeastChart, LowChart);
        foreach (var chart in sheet.Charts)
        {
            grid.AddChild(Block(chart, high));
        }
        if (sheet.RowsTitle.Length > 0)
        {
            grid.AddChild(Wide(Style.Column(5, Style.Text(sheet.RowsTitle, Style.Part, Style.Ink, true), _rows = Style.Column(3))));
        }
        if (sheet.Growth is not null)
        {
            grid.AddChild(Wide(Style.Column(3, Style.Text(Texts["growth.title.family"], Style.Part, Style.Ink, true), _families = Style.Column(2))));
            grid.AddChild(Wide(Style.Column(3, Style.Text(Texts["growth.title.birth"], Style.Part, Style.Ink, true), _births = Style.Column(2))));
        }
        page.AddChild(grid);
        if (sheet.Growth is not null)
        {
            page.AddChild(_outlook = Style.Paragraph("", Whole, Style.Body, Style.SoftInk));
        }
        page.AddChild(_end = new PartLine());
        page.AddChild(_problems = Style.Column(3));
        AddChild(page);
    }

    private HBoxContainer Head()
    {
        var title = Style.Text(Texts["life.title"], Style.Head, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var close = new SlotButton(28, "", _play.ToggleLife, sign: Sign.Close) { IsBare = true, Tip = () => new(Texts["command.close"], Key: Texts.KeyOf(KeyActions.Life)) };
        close.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return Style.Row(10, new Glyph(Sign.Chart, 30, Style.TerracottaDark), title, close);
    }

    // The pages on the left, and the time on the right.
    private HBoxContainer Times()
    {
        var row = Style.Row(6);
        foreach (var page in Enum.GetValues<LifePage>())
        {
            row.AddChild(new StoneButton($"life.page.{page}", Texts[$"life.page.{page}"], () => _play.OpenLife(page), Style.Name) { Name = $"Life{page}", IsActive = page == _play.LifePage, FocusMode = FocusModeEnum.None });
        }
        row.AddChild(Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }));
        foreach (var time in Enum.GetValues<LifeTime>())
        {
            row.AddChild(new StoneButton($"life.time.{time}", Texts[$"life.time.{time}"], () => _play.LifeTime = time, Style.Name) { Name = $"Time{time}", IsActive = time == _play.LifeTime, FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        }
        return row;
    }

    private VBoxContainer Block(Chart chart, float high)
    {
        var sentence = Style.Paragraph(chart.Sentence, Half, Style.Body);

        // Two lines always have their place, so a longer sentence does not move the chart.
        sentence.CustomMinimumSize = new(Half, 40);
        sentence.VerticalAlignment = VerticalAlignment.Top;
        var view = new ChartView(Texts, Half, high) { Name = $"Chart{chart.Name}" };
        _charts.Add((sentence, view));
        return Wide(Style.Column(2, Style.Text(chart.Title, Style.Part, Style.Ink, true), sentence, view));
    }

    // The words above can need more room than two charts, and then both columns share it.
    private static VBoxContainer Wide(VBoxContainer column)
    {
        column.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return column;
    }

    // Only the signs that the charts show now.
    private void ShowLegend(MarkKind[] marks)
    {
        _legend!.Visible = marks.Length > 0;
        if (marks.SequenceEqual(_marks))
        {
            return;
        }
        _marks = marks;
        Style.Clear(_legend);
        foreach (var mark in marks)
        {
            _legend.AddChild(new MarkSign(mark));
            _legend.AddChild(Style.Text($"{Texts[$"life.legend.{mark}"]}   ", Style.Small, Style.SoftInk));
        }
    }

    // The buttons stay while their number is the same.
    private void Fill(VBoxContainer? into, List<LifeLine> lines, IReadOnlyList<LifeRow> rows, string name, float width)
    {
        if (into is null || (lines.Count == rows.Count && (into.GetChildCount() > 0 || (rows.Count == 0 && into == _problems && !_isWell))))
        {
            foreach (var (line, row) in lines.Zip(rows))
            {
                line.Show(row);
            }
            return;
        }
        Style.Clear(into);
        lines.Clear();
        foreach (var row in rows)
        {
            var line = new LifeLine(row, row.Work is null ? width : width - Choice, into != _rows, _play.Follow, Texts["life.go"], _play);
            line.Button.Name = $"{name}{lines.Count}";
            lines.Add(line);
            into.AddChild(line.Whole);
        }
        if (rows.Count == 0 && into == _rows && _play.LifePage == LifePage.Work)
        {
            into.AddChild(Style.Paragraph(Texts["life.no-workplaces"], width, Style.Body, Style.SoftInk));
        }
        if (rows.Count == 0 && into == _problems && _isWell)
        {
            into.AddChild(Style.Row(8, new Glyph(Sign.Done, 18, Style.Good), Style.Text(Texts["life.no-problems"], Style.Body, Style.SoftInk)));
        }
    }
}

using Godot;
using Terra.Game.Interface;
using Terra.Play.History;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Families;
using Terra.Sim.Goods;

namespace Terra.Game.History;

/// <summary>What stands below the chart: the conditions of the growth, the workplaces, or the reasons of the mood.</summary>
internal sealed partial class LifePanel
{
    private const int MostBad = 3;
    private const int MostGood = 2;
    private const float Half = (Wide - Between) / 2;
    private const int Between = 24;

    // The page shows the bad reasons, because there the player can help, and then the best ones. The arrow opens all.
    private LifeRow[] Shown(LifeSheet sheet) => _play.LifePage == LifePage.Mood && !HasRest
        ? [.. sheet.Rows.Where(row => row.Level == Level.Bad).Take(MostBad), .. sheet.Rows.Where(row => row.Level != Level.Bad).Take(MostGood)]
        : [.. sheet.Rows];

    private Control? Below(LifeSheet sheet)
    {
        if (sheet.Growth is { } growth)
        {
            return Style.Row(Between, Conditions("growth.title.family", "LifeFamily", growth.Families, now => now.Families), Conditions("growth.title.birth", "LifeBirth", growth.Births, now => now.Births));
        }
        if (_play.LifePage == LifePage.Work)
        {
            // Behind the arrow, each workplace has its name and its choice in place of its tile.
            return HasRest && sheet.Rows.Count > 0 ? null : sheet.Rows.Count == 0 ? Style.Paragraph(Texts["life.no-workplaces"], Wide, Style.Body, Style.SoftInk) : Workplaces(sheet);
        }
        return _play.LifePage == LifePage.Mood && Shown(sheet) is { Length: > 0 } rows ? Reasons(rows.Length) : null;
    }

    // Each condition is a meter with the sign of the top bar. A click on a missing one begins its repair.
    private VBoxContainer Conditions(string title, string name, IReadOnlyList<LifeRow> rows, Func<GrowthSheet, IReadOnlyList<LifeRow>> find)
    {
        var column = Style.Column(0, Style.Text(Texts[title], Style.Small, Style.TerracottaDark));
        column.CustomMinimumSize = new(Half, 0);
        for (var i = 0; i < rows.Count; i++)
        {
            var place = i;
            var row = rows[i];
            var meter = new Meter(row.Part switch
            {
                GrowthPart.Wood => TopBar.Picture(_studio.Of(Good.Wood), PictureSize),
                var part => new Glyph(part switch { GrowthPart.Beds => Sign.Bed, GrowthPart.Food => Sign.Food, GrowthPart.Mood => Sign.Happy, _ => Sign.Person }, PictureSize - 2, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter },
            });
            var button = Line(meter, $"{name}{i}", () => _play.Follow(row), () => new(row.Text, row.IsDone ? "" : Texts["life.go"]));
            column.AddChild(button);
            _live.Add(sheet =>
            {
                if (sheet.Growth is { } growth && find(growth).ElementAtOrDefault(place) is { } now)
                {
                    row = now;
                    button.IsPlain = now.IsDone || (now.Things.Count == 0 && now.Notice is null);
                    button.AccessibilityName = now.Text;
                    meter.Set(now.Meter ?? new(0, 1));
                }
            });
        }
        return column;
    }

    // The picture of each workplace with its people. The choice of the work is behind the arrow.
    private GridContainer Workplaces(LifeSheet first)
    {
        var grid = Style.Quiet(new GridContainer { Columns = 2 });
        grid.AddThemeConstantOverride("h_separation", Between);
        grid.AddThemeConstantOverride("v_separation", 5);
        for (var i = 0; i < first.Rows.Count; i++)
        {
            var (place, row) = (i, first.Rows[i]);
            var picture = row.Things.Count > 0 && _play.World.TryGet<Building>(new(row.Things[0]), out var building) ? _studio.Of(building) : null;
            var tile = new Tile(picture, () => _play.Follow(row), 36) { Name = $"LifeRow{i}", Tip = () => new(row.Text, Texts["life.go"]) };
            var meter = new Meter(null) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var line = Style.Row(Style.Near, tile, meter);
            line.CustomMinimumSize = new(Half, 0);
            grid.AddChild(line);
            _live.Add(sheet =>
            {
                if (sheet.Rows.ElementAtOrDefault(place) is { } now)
                {
                    row = now;
                    meter.Set(now.Meter ?? new(0, 1));
                    tile.AccessibilityName = $"{now.Text}: {now.Value}";
                }
            });
        }
        return grid;
    }

    // Why the people feel so: a triangle, few words, how many people, and the points. A click goes to them.
    private VBoxContainer Reasons(int count)
    {
        var column = Style.Column(0);
        for (var i = 0; i < count; i++)
        {
            var place = i;
            var arrow = new Glyph(Sign.Down, 13) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var words = Style.Text("");
            words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var (people, points) = (Number(36, Style.SoftInk), Number(44, Style.Ink));
            LifeRow? row = null;
            var button = Line(
                Style.Row(7, arrow, words, new Glyph(Sign.Person, 16, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, people, points), $"LifeRow{i}",
                () => _play.Follow(row!), () => new(row?.Text ?? "", Texts["life.go"]));
            column.AddChild(button);
            _live.Add(sheet =>
            {
                if (Shown(sheet).ElementAtOrDefault(place) is not { } now)
                {
                    return;
                }
                row = now;
                (words.Text, people.Text, points.Text, button.AccessibilityName) = (now.Brief, $"{now.Things.Count}", now.Value, now.Text);
                var color = now.Level == Level.Bad ? Style.Bad : Style.Good;
                (arrow.Sign, arrow.Color) = (now.Level == Level.Bad ? Sign.Down : Sign.Up, color);
                points.AddThemeColorOverride("font_color", color);
                button.IsPlain = now.Things.Count == 0;
            });
        }
        return column;
    }

    private static Label Number(float wide, Color color)
    {
        var number = Style.Text("", Style.Body, color);
        number.CustomMinimumSize = new(wide, 0);
        number.HorizontalAlignment = HorizontalAlignment.Right;
        return number;
    }

    private static WordButton Line(Control inside, string name, Action press, Func<Tip> tip) => TipLayer.For(new WordButton(inside, press) { Name = name, IsBare = true }, tip);
}

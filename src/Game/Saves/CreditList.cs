using Godot;
using Terra.Game.Interface;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>The person who makes the game, and then each source: on the left what it is for, on the right whose it is.</summary>
internal sealed partial class CreditList : VBoxContainer
{
    private const float UseWidth = 310;
    private const float SourceWidth = 370;
    private const int Gap = 18;

    /// <summary>The width of the list.</summary>
    public const float Whole = UseWidth + Gap + SourceWidth;

    private readonly Texts _texts;

    public CreditList()
        : this(Texts.Load("en"))
    {
    }

    public CreditList(Texts texts)
    {
        _texts = texts;
        AddThemeConstantOverride("separation", 7);
        var author = Credits.Author;
        AddChild(Middle(Style.Text(texts[$"credits.for.{author.Id}"], Style.Body, Style.SoftInk)));
        AddChild(Middle(new WebLink($"credits.{author.Id}", author.Names[0], Style.Head, true)));
        var studio = Credits.Studio;
        AddChild(Middle(Style.Text(texts[$"credits.for.{studio.Id}"], Style.Body, Style.SoftInk)));
        AddChild(Middle(new StudioMark($"credits.{studio.Id}", studio.Names[0])));
        foreach (var group in Credits.Groups)
        {
            AddChild(Title(texts[$"credits.{group.Id}"]));
            foreach (var credit in group.Credits)
            {
                AddChild(Row(credit));
            }
            if (group.HasNote)
            {
                var note = Style.Paragraph(texts[$"credits.{group.Id}.note"], Whole, Style.Small, Style.SoftInk);
                note.HorizontalAlignment = HorizontalAlignment.Center;
                AddChild(note);
            }
        }

        // A file and not a web page, because the notices must be there with no network too.
        var licenses = Credits.LicensesPath(OS.GetExecutablePath());
        AddChild(Middle(End = new WebLink("credits.licenses", new(texts["credits.licenses"], licenses))));
    }

    /// <summary>The last link of the list.</summary>
    public WebLink End { get; }

    private HBoxContainer Row(Credit credit)
    {
        var use = Style.Paragraph(_texts[$"credits.for.{credit.Id}"], UseWidth);
        use.HorizontalAlignment = HorizontalAlignment.Right;
        var names = Style.Row(8, [.. credit.Names.Select((link, at) => new WebLink(at == 0 ? $"credits.{credit.Id}" : $"credits.{credit.Id}.{at + 1}", link))]);
        if (credit.License is { } license)
        {
            names.AddChild(Style.Text("·", Style.Body, Style.SoftInk));
            names.AddChild(new WebLink($"credits.{credit.Id}.license", license, Style.Small));
        }
        var source = Style.Column(3, names);
        source.CustomMinimumSize = new(SourceWidth, 0);
        if (credit.By is { } by)
        {
            source.AddChild(Style.Text(_texts["credits.by", by], Style.Small, Style.SoftInk));
        }
        use.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        return Style.Row(Gap, use, source);
    }

    // A thin line on both sides, so the eye finds each group.
    private static HBoxContainer Title(string text)
    {
        var title = Style.Row(12, Line(), Style.Text(text, Style.Part, Style.TerracottaDark, true), Line());
        title.CustomMinimumSize = new(0, 40);
        return title;
    }

    private static ColorRect Line() => Style.Quiet(new ColorRect
    {
        Color = new Color(Style.Bronze, 0.6f),
        CustomMinimumSize = new(0, 1),
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
    });

    private static Control Middle(Control control)
    {
        control.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        return control;
    }
}

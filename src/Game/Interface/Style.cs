using Godot;
using Terra.Play.Civilizations;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>The colors, the letters and the boxes of the panels. The colors come from the civilization of the city.</summary>
internal static class Style
{
    // For a text and a small sign. A bar takes a brighter one from BarOf.
    public static readonly Color Good = new(StateColors.Good);
    public static readonly Color Care = new(StateColors.Care);
    public static readonly Color Bad = new(StateColors.Bad);

    /// <summary>The star of a favorite.</summary>
    public static readonly Color Gold = new("c48a14");

    /// <summary>The mark of a hard winter in the charts.</summary>
    public static readonly Color Frost = new("2f6fb0");

    /// <summary>What a school practiced, in a bar. It is no state, so it is none of the three colors above.</summary>
    public static readonly Color School = Frost;

    /// <summary>
    /// The lines of the charts. A script proved that people who do not see red and green can tell each pair apart on
    /// marble. Each line also has its own dashes and dots.
    /// </summary>
    public static readonly IReadOnlyList<Color> Lines = [new("1f56b0"), new("d0700a"), new("0f9a80"), new("a8287a")];

    // The sizes of the letters. The title font has small letters with thin lines, so it never goes under Name.
    public const int Mark = 13;
    public const int Small = 15;
    public const int Body = 16;
    public const int Lead = 18;
    public const int Name = 21;
    public const int Part = 24;
    public const int Head = 30;
    public const int Start = 34;
    public const int Page = 40;
    public const int Great = 92;

    // The room between things: inside of a line, between lines, between parts, and around a page.
    public const int Tight = 4;
    public const int Near = 8;
    public const int Apart = 16;
    public const int Wide = 28;

    /// <summary>The corners of a plate and of a button.</summary>
    public const int Round = 4;

    /// <summary>A shadow of a brown night, never black.</summary>
    public static readonly Color Shadow = new(0.12f, 0.07f, 0.03f);

    // The names are the Roman ones. Another civilization has other colors in the same places.
    public static Color Marble { get; private set; }

    public static Color MarbleShade { get; private set; }

    public static Color Bronze { get; private set; }

    public static Color BronzeLight { get; private set; }

    public static Color BronzeDark { get; private set; }

    public static Color Terracotta { get; private set; }

    public static Color TerracottaLight { get; private set; }

    public static Color TerracottaDark { get; private set; }

    public static Color Ink { get; private set; }

    public static Color SoftInk { get; private set; }

    public static Color Stone { get; private set; }

    public static Color StoneLight { get; private set; }

    public static Color StoneActive { get; private set; }

    public static Color StoneDown { get; private set; }

    public static Color Paper { get; private set; }

    public static Color Hollow { get; private set; }

    public static Color HollowDark { get; private set; }

    public static Color Niche { get; private set; }

    /// <summary>The colors of the civilization. A panel keeps them, so this comes before the first panel.</summary>
    public static void Take(Palette colors)
    {
        // Each text without a font of its own takes this one, also in the windows of the engine.
        ThemeDB.GetDefaultTheme().DefaultFont = GD.Load<Font>("res://Interface/Fonts/text.tres");
        Marble = new(colors.Ground);
        MarbleShade = new(colors.GroundShade);
        Bronze = new(colors.Border);
        BronzeLight = new(colors.BorderLight);
        BronzeDark = new(colors.BorderDark);
        Terracotta = new(colors.Band);
        TerracottaLight = new(colors.BandLight);
        TerracottaDark = new(colors.BandDark);
        Ink = new(colors.Ink);
        SoftInk = new(colors.SoftInk);
        Stone = new(colors.Button);
        StoneLight = new(colors.ButtonLight);
        StoneActive = new(colors.ButtonActive);
        StoneDown = new(colors.ButtonDown);
        Paper = new(colors.Field);
        Hollow = new(colors.Hollow);
        HollowDark = new(colors.HollowDark);
        Niche = new(colors.Niche);
    }

    /// <summary>The titles. It is the same file on each computer, so no text changes its width.</summary>
    public static Font Title { get; } = GD.Load<Font>("res://Interface/Fonts/title.tres");

    /// <summary>The letters of the texts, a little heavier, for a number that stands before its word.</summary>
    public static Font Strong { get; } = GD.Load<Font>("res://Interface/Fonts/strong.tres");

    /// <summary>The titles from <see cref="Head"/> on. Large letters look heavy with the weight of the small ones.</summary>
    public static Font GreatTitle { get; } = GD.Load<Font>("res://Interface/Fonts/great.tres");

    /// <summary>A thin line around a plate or between two parts.</summary>
    public static Color Line => new(Bronze, 0.6f);

    /// <summary>A sign that the player must see on a plate. Plain bronze is too pale for that.</summary>
    public static Color Accent => Bronze.Lerp(BronzeDark, 0.5f);

    public static Label Text(string text, int size = Body, Color? color = null, bool isTitle = false)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Ink);
        if (isTitle)
        {
            label.AddThemeFontOverride("font", TitleOf(size));
        }
        return label;
    }

    /// <summary>The width of a word with the font of the texts.</summary>
    public static float WideOf(string text, int size) => ThemeDB.GetDefaultTheme().DefaultFont.GetStringSize(text, fontSize: size).X;

    public static Font TitleOf(int size) => size >= Head ? GreatTitle : Title;

    /// <summary>Green, amber or red.</summary>
    public static Color Of(Level level) => level switch { Level.Bad => Bad, Level.Low => Care, _ => Good };

    /// <summary>The color of a bar or another large form.</summary>
    public static Color BarOf(Level level) => new(level switch { Level.Bad => StateColors.BadBar, Level.Low => StateColors.CareBar, _ => StateColors.GoodBar });

    /// <summary>A face for a mood.</summary>
    public static Sign FaceOf(Level level) => level switch { Level.Bad => Sign.Sad, Level.Low => Sign.Calm, _ => Sign.Happy };

    /// <summary>A text that breaks into lines at a width.</summary>
    public static Label Paragraph(string text, float width, int size = Body, Color? color = null, bool isTitle = false)
    {
        var label = Text(text, size, color, isTitle);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new(width, 0);
        return label;
    }

    /// <summary>A sentence on a page. No word stands alone on its last line, because the lines get about the same length.</summary>
    public static Label Sentence(string text, float width, int size = Body, Color? color = null)
    {
        var label = Paragraph(text, width, size, color);
        label.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        Say(label, text, width);
        return label;
    }

    /// <summary>Changes the words of a <see cref="Sentence"/>.</summary>
    /// <param name="width">The whole room.</param>
    public static void Say(Label label, string text, float width)
    {
        label.Text = text;
        var (font, size) = (label.GetThemeFont("font"), label.GetThemeFontSize("font_size"));
        float High(float wide) => font.GetMultilineStringSize(text, HorizontalAlignment.Left, wide, size).Y;
        var (least, most) = (width / 2, width);
        var high = High(width);
        if (high > High(100_000) * 1.5f)
        {
            // The narrowest room with the same number of lines.
            for (var i = 0; i < 9; i++)
            {
                var middle = (least + most) / 2;
                (least, most) = High(middle) > high ? (middle, most) : (least, middle);
            }
        }
        label.CustomMinimumSize = new(Mathf.Min(width, Mathf.Ceil(most) + 1), label.CustomMinimumSize.Y);
    }

    /// <summary>The name of a key on a small pale plate.</summary>
    public static PanelContainer KeyChip(string key, bool isStrong = false, float least = 30)
    {
        var box = Box(isStrong ? Terracotta : new Color(StoneLight, 0.8f), isStrong ? TerracottaDark : new Color(BronzeDark, 0.45f), 3);
        (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (8, 8, 1, 2);
        var chip = Quiet(new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, CustomMinimumSize = new(least, 0) });
        chip.AddThemeStyleboxOverride("panel", box);
        var words = Text(key, Small, isStrong ? StoneLight : SoftInk);
        words.HorizontalAlignment = HorizontalAlignment.Center;
        chip.AddChild(words);
        return chip;
    }

    /// <summary>A place to write in.</summary>
    public static LineEdit Field(string text, int most, float width = 0)
    {
        var field = new LineEdit { Text = text, MaxLength = most, CustomMinimumSize = new(width, 38) };
        field.AddThemeFontSizeOverride("font_size", Lead);
        field.AddThemeColorOverride("font_color", Ink);
        field.AddThemeColorOverride("caret_color", Ink);
        field.AddThemeColorOverride("font_placeholder_color", SoftInk);
        var box = Box(Paper, Line);
        (box.ContentMarginLeft, box.ContentMarginRight) = (10, 10);
        field.AddThemeStyleboxOverride("normal", box);
        field.AddThemeStyleboxOverride("focus", Box(new Color(1, 1, 1, 0), BronzeDark, Round, 2));
        return field;
    }

    /// <summary>A place to write some lines in. Tab goes to the next part of the page.</summary>
    public static TextEdit Area(string text, float width, float high)
    {
        var area = new TextEdit { Text = text, CustomMinimumSize = new(width, high), WrapMode = TextEdit.LineWrappingMode.Boundary, TabInputMode = false };
        area.AddThemeFontSizeOverride("font_size", Lead);
        area.AddThemeColorOverride("font_color", Ink);
        area.AddThemeColorOverride("caret_color", Ink);
        var box = Box(Paper, Line);
        box.SetContentMarginAll(10);
        area.AddThemeStyleboxOverride("normal", box);
        area.AddThemeStyleboxOverride("focus", Box(new Color(1, 1, 1, 0), BronzeDark, Round, 2));
        return area;
    }

    public static StyleBoxFlat Box(Color fill, Color border, float radius = Round, int width = 1)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border, AntiAliasing = true, CornerDetail = 6 };
        box.SetCornerRadiusAll((int)radius);
        box.SetBorderWidthAll(width);
        return box;
    }

    /// <summary>Keeps a plate inside the screen. On a very small screen, the top left corner wins.</summary>
    public static Vector2 Inside(Vector2 place, Vector2 plate, Vector2 screen, float top = 8) =>
        new(Mathf.Max(8, Mathf.Min(place.X, screen.X - plate.X - 8)), Mathf.Max(top, Mathf.Min(place.Y, screen.Y - plate.Y - 8)));

    public static T Quiet<T>(T control)
        where T : Control
    {
        control.MouseFilter = Control.MouseFilterEnum.Ignore;
        control.FocusMode = Control.FocusModeEnum.None;
        return control;
    }

    public static HBoxContainer Row(int gap = 6, params Control[] parts) => Fill(new HBoxContainer(), gap, parts);

    public static VBoxContainer Column(int gap = 4, params Control[] parts) => Fill(new VBoxContainer(), gap, parts);

    public static void Clear(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static T Fill<T>(T box, int gap, Control[] parts)
        where T : BoxContainer
    {
        box.AddThemeConstantOverride("separation", gap);
        foreach (var part in parts)
        {
            box.AddChild(part);
        }
        return Quiet(box);
    }
}

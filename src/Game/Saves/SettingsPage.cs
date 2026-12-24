using Godot;
using Terra.Game.Interface;

namespace Terra.Game.Saves;

/// <summary>
/// The settings are one page: the topics at the left, and the choices of one topic at the right. All topics have the same
/// room, so the page never moves when the player goes from one to the next.
/// </summary>
internal abstract partial class MenuLayer
{
    private const float TopicsWidth = 210;
    private const float WidestSettings = 1000;
    private const float HighestSettings = 440;

    // Wider choices would look empty.
    private const float WidestChoices = 520;

    /// <summary>The width of the right part.</summary>
    private float SettingsWidth => Mathf.Min(PageRoom.X, WidestSettings) - TopicsWidth - Style.Wide;

    private float ChoicesWidth => Mathf.Min(SettingsWidth, WidestChoices);

    protected void ShowOptions() => ShowPicture();

    private void SettingsPage(string topic, Control[] parts, params Control[] others)
    {
        StoneButton Topic(string key, Action page) => new(key, Texts[key], () => TakeTopic(key, page), Style.Part, ButtonKind.Row) { IsActive = key == topic };
        var topics = Style.Column(
            Style.Tight,
            Topic("menu.picture", ShowPicture),
            Topic("menu.sounds", ShowSound),
            Topic("menu.keys", () => ShowKeys()),
            Topic("menu.letters", ShowLetters));
        topics.CustomMinimumSize = new(TopicsWidth, 0);
        var high = Mathf.Min(PageRoom.Y - TitleHeight - FooterHeight, HighestSettings);
        var choices = new ScrollPart(Style.Column(Style.Apart, parts)) { CustomMinimumSize = new(SettingsWidth, high) };
        Page(Texts["menu.options"], Style.Row(Style.Wide, topics, choices), Footer(others));
    }

    private void TakeTopic(string key, Action page)
    {
        Go(page);
        Stay(key);
    }

    /// <summary>One of a few choices. The one of this moment has the color.</summary>
    private static StoneButton Pick(string key, string words, Action take, bool isNow, string why = "") =>
        new(key, words, take, Style.Name) { IsActive = isNow, Disabled = why.Length > 0, Why = why };

    /// <summary>A topic with its choices in one row, and a sentence about it.</summary>
    private VBoxContainer Group(string title, Control help, params StoneButton[] choices)
    {
        var row = Style.Row(Style.Near);
        foreach (var choice in choices)
        {
            choice.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            choice.SizeFlagsStretchRatio = 1;
            row.AddChild(choice);
        }
        row.CustomMinimumSize = new(ChoicesWidth, 0);
        row.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return Style.Column(5, Style.Text(Texts[title], Style.Lead), row, help);
    }

    private Label Help(string key) => Style.Sentence(Texts[key], SettingsWidth, Style.Body, Style.SoftInk);
}

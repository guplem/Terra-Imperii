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
            Topic("menu.letters", ShowLetters),
            Topic("tutorial.list", () => ShowLessons()),
            Topic("menu.updates", ShowUpdates));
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
    private static StoneButton Pick(string key, string words, Action take, bool isNow, string why = "", string help = "")
    {
        var step = ChoiceStrip.Step(key, words, take, isNow, why.Length > 0 || help.Length > 0 ? () => new(words, help) : null);
        (step.Disabled, step.Why) = (why.Length > 0, why);
        return step;
    }

    /// <summary>A topic at the left, and its choices on a strip at the right. The tip of the topic says more.</summary>
    private HBoxContainer Group(string title, string help, params StoneButton[] choices)
    {
        var topic = TipLayer.For(Style.Text(Texts[title], Style.Lead), () => new(Texts[title], Texts[help]));
        var line = ChoiceStrip.Line(topic, new ChoiceStrip(choices), ChoicesWidth);
        line.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return line;
    }

    private Label Help(string key) => Style.Sentence(Texts[key], SettingsWidth, Style.Body, Style.SoftInk);
}

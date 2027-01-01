using Godot;
using Terra.Play.Direct;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>
/// The one thing in front, and one row for each deed. The strong row has the key. A thin line parts the deeds of the
/// thing from those of the own body.
/// </summary>
internal sealed partial class DeedRows : VBoxContainer
{
    public const float Wide = 320;

    // More rows would cover the work of the hands. The wheel moves the rows that are in sight.
    private const int Most = 6;
    private const float KeyWide = 30;

    private string _shown = "";

    public DeedRows()
    {
        AddThemeConstantOverride("separation", 2);
        Style.Quiet(this);
    }

    public void Show(Texts texts, Hand hand, int pick, string key)
    {
        var first = Math.Clamp(pick - Most + 1, 0, Math.Max(0, hand.Choices.Count - Most));
        var rows = hand.Choices.Skip(first).Take(Most).ToArray();
        var signature = string.Join('|', rows.Select(row => row.Text).Prepend($"{hand.Thing}|{hand.Why}|{hand.Tip}|{pick}|{first}|{key}|{hand.Choices.Count}"));
        if (signature == _shown)
        {
            return;
        }
        _shown = signature;
        Style.Clear(this);
        var isHeadShown = false;
        if (rows.All(row => row.IsOwn))
        {
            Head(texts, hand, rows.Length == 0);
            isHeadShown = true;
        }
        for (var i = 0; i < rows.Length; i++)
        {
            if (i > 0 ? rows[i].IsOwn != rows[i - 1].IsOwn : isHeadShown && GetChildCount() > 0)
            {
                AddChild(Style.Quiet(new ColorRect { Color = Style.Line, CustomMinimumSize = new(Wide, 1) }));
            }
            if (!isHeadShown && !rows[i].IsOwn)
            {
                Head(texts, hand, false);
                isHeadShown = true;
            }
            AddChild(Row(rows[i].Text, first + i == pick ? key : ""));
        }
        var more = hand.Choices.Count - rows.Length;
        if (more > 0)
        {
            Add(texts["hand.rows", more], Style.Small, Style.SoftInk);
        }
        Add(hand.Tip, Style.Body, Style.TerracottaDark);
    }

    private void Head(Texts texts, Hand hand, bool isAlone)
    {
        Add(hand.Thing, Style.Name, Style.Ink);
        Add(hand.Why.Length == 0 && hand.Thing.Length == 0 && isAlone ? texts["hand.nothing"] : hand.Why, Style.Body, Style.SoftInk);
    }

    private void Add(string words, int size, Color ink)
    {
        if (words.Length > 0)
        {
            AddChild(Words(words, size, ink, Wide));
        }
    }

    private static PanelContainer Row(string words, string key)
    {
        var isStrong = key.Length > 0;
        var box = Style.Box(isStrong ? Style.StoneLight : new Color(Style.StoneLight, 0), isStrong ? Style.Line : new Color(Style.Bronze, 0));
        (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (5, 5, 2, 3);
        var line = Style.Quiet(new PanelContainer());
        line.AddThemeStyleboxOverride("panel", box);
        var chip = isStrong ? Style.KeyChip(key, true, KeyWide) : Style.Quiet(new Control { CustomMinimumSize = new(KeyWide, 0) });
        line.AddChild(Style.Row(8, chip, Words(words, Style.Lead, Style.Ink, Wide - KeyWide - 18)));
        return line;
    }

    private static Label Words(string words, int size, Color ink, float wide)
    {
        var label = Style.Text(words, size, ink);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new(wide, 0);
        return label;
    }
}

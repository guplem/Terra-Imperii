using System.Text.RegularExpressions;
using Godot;
using Terra.Play.Build;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// The rows of the card of a building: a simple word in one column, and behind it what it says, each part with its sign. A
/// row that is too long goes on below.
/// </summary>
internal sealed partial class CardRows : Container
{
    private const float PictureSide = 26;
    private const float SignSide = 20;
    private const float WarningSide = 15;
    private const float BetweenItems = 14;
    private const float BetweenRows = 7;
    private const float BetweenTightRows = 3;
    private const float AfterTitle = 18;

    private readonly float _width;
    private readonly float _start;
    private readonly bool _isTight;
    private readonly List<(Label Title, List<Control> Items)> _rows = [];

    public CardRows()
        : this(null, [], 0)
    {
    }

    /// <param name="studio">It has the pictures of the goods.</param>
    /// <param name="rows">What the card says.</param>
    /// <param name="width">The most room for a row.</param>
    /// <param name="isTight">The screen is low, so two short rows share one line where they fit.</param>
    public CardRows(IconStudio? studio, IReadOnlyList<CardRow> rows, float width, bool isTight = false)
    {
        (_width, _isTight) = (width, isTight);
        Style.Quiet(this);
        AccessibilityName = string.Join(". ", rows.Select(row => row.Name));
        var titles = rows.Select(row => Style.Text(row.Title, Style.Body, Style.SoftInk)).ToArray();
        _start = titles.Select(title => title.GetCombinedMinimumSize().X).DefaultIfEmpty().Max() + AfterTitle;
        foreach (var (row, title) in rows.Zip(titles))
        {
            title.Name = $"Card{row.Part}";
            AddChild(title);
            _rows.Add((title, [.. row.Items.Select(item => Item(studio, item, width - _start))]));
            _rows[^1].Items.ForEach(item => AddChild(item));
        }
    }

    public override Vector2 _GetMinimumSize() => Place(false);

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            Place(true);
        }
    }

    internal static Sign SignOf(CardSign sign) => sign switch
    {
        CardSign.Hammer => Sign.Build,
        CardSign.Coin => Sign.Coin,
        CardSign.Person => Sign.Person,
        CardSign.People => Sign.People,
        CardSign.Bed => Sign.Bed,
        CardSign.Mood => Sign.Happy,
        CardSign.Knowledge => Sign.Knowledge,
        CardSign.Store => Sign.Store,
        CardSign.Road => Sign.Road,
        CardSign.Bridge => Sign.Bridge,
        CardSign.Canal => Sign.Canal,
        CardSign.Deal => Sign.Trade,
        CardSign.Animals => Sign.Animals,
        _ => Sign.None,
    };

    internal static HBoxContainer Item(IconStudio? studio, CardItem item, float room, int letters = Style.Body)
    {
        var part = Style.Row(4);
        if (item.Good != Good.None && studio is not null)
        {
            part.Name = $"Good{item.Good}";
            part.AddChild(TopBar.Picture(studio.Of(item.Good), PictureSide));
        }
        else if (item.Sign != CardSign.None)
        {
            part.Name = $"Card{item.Sign}";
            part.AddChild(new Glyph(SignOf(item.Sign), SignSide));
        }
        if (item.IsMissing)
        {
            part.AddChild(new Glyph(Sign.Warning, WarningSide, Style.Care));
        }
        var left = room - part.GetCombinedMinimumSize().X - (part.GetChildCount() > 0 ? 4 : 0);
        var color = item.IsMissing ? Style.Care : Style.Ink;
        var words = Style.Text(item.Text, letters, color);

        // The number is what the player compares, so it is stronger than its word.
        if (Number().Match(item.Text) is { Success: true } number && words.GetCombinedMinimumSize().X <= left - 2)
        {
            var strong = Style.Text(number.Value, letters, color);
            strong.AddThemeFontOverride("font", Style.Strong);
            strong.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            part.AddChild(strong);
            words.Text = item.Text[number.Length..].TrimStart();
        }
        if (words.GetCombinedMinimumSize().X > left)
        {
            (words.AutowrapMode, words.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new(left, 0));
        }
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        part.AddChild(words);
        return part;
    }

    [GeneratedRegex(@"^[+\-]?\d[\d.,/]*( h\b)?(?= )")]
    private static partial Regex Number();

    // Finds the place of each part. The size and the places come from the same steps, so they always fit.
    private Vector2 Place(bool isForReal)
    {
        var (top, x, line, isFree) = (0f, 0f, 0f, false);
        foreach (var (title, items) in _rows)
        {
            // Only a row with one short part shares its line, and only with another one like it.
            var isShort = items.Count == 1;
            var beside = x + title.GetCombinedMinimumSize().X + AfterTitle;
            var isBeside = _isTight && isFree && isShort && beside + items[0].GetCombinedMinimumSize().X <= _width;
            if (!isBeside)
            {
                top += line > 0 ? line + (_isTight ? BetweenTightRows : BetweenRows) : 0;
            }
            void Put(Control part, float left, float high)
            {
                var size = part.GetCombinedMinimumSize();
                if (isForReal)
                {
                    FitChildInRect(part, new(left, Mathf.Floor(top + ((high - size.Y) / 2)), size));
                }
            }
            Put(title, isBeside ? x : 0, PictureSide);
            (x, line, isFree) = (isBeside ? beside : _start, PictureSide, isShort && !isBeside);
            foreach (var item in items)
            {
                var size = item.GetCombinedMinimumSize();
                if (x > _start && !isBeside && x + size.X > _width)
                {
                    top += line;
                    (x, line) = (_start, PictureSide);
                }
                line = Mathf.Max(line, size.Y);
                Put(item, x, line);
                x += size.X + BetweenItems;
            }
        }
        return new(_width, top + line);
    }
}

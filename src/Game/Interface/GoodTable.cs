using Godot;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// Goods as pictures with numbers: a price, a recipe, or what a building holds. Each line can have a word before it, and
/// all words stand in one column. A line that is too long breaks between two goods.
/// </summary>
internal sealed partial class GoodTable : Container
{
    private const float PictureSide = 24;
    private const float WarningSide = 15;
    private const float HammerSide = 18;
    private const int BetweenParts = 5;
    private const float BetweenGoods = 11;
    private const float BetweenLines = 3;
    private const float AfterTitle = 9;
    private static readonly Color Pale = new(1, 1, 1, 0.45f);

    private readonly IconStudio _studio;
    private readonly float _width;
    private readonly Func<GoodSign?, Tip>? _tip;
    private readonly Func<string, Tip>? _workTip;
    private readonly List<(Label? Title, List<Control> Parts)> _rows = [];
    private readonly List<HBoxContainer> _signs = [];
    private readonly List<Label> _words = [];
    private readonly List<Label> _work = [];
    private readonly List<Label> _coins = [];

    // Each part with its place. A part with the same place stays when another one comes or goes.
    private readonly Dictionary<string, Control> _parts = [];
    private IReadOnlyList<GoodLine> _lines = [];

    public GoodTable()
        : this(null!, 0)
    {
    }

    /// <param name="studio">It has the pictures.</param>
    /// <param name="width">The most room for a line.</param>
    /// <param name="tip">What the mouse says over a sign, or over the words behind the signs. Without it, the mouse goes through.</param>
    /// <param name="workTip">What the mouse says over the work. It gets the parts of the work.</param>
    public GoodTable(IconStudio studio, float width, Func<GoodSign?, Tip>? tip = null, Func<string, Tip>? workTip = null)
    {
        (_studio, _width, _tip, _workTip) = (studio, width, tip, workTip);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Style.Quiet(this);
    }

    public GoodTable With(params IReadOnlyList<GoodLine> lines)
    {
        Set(lines);
        return this;
    }

    /// <summary>Shows these lines. A picture stays as long as its good is in the line, so a tip below the mouse stays too.</summary>
    public void Set(IReadOnlyList<GoodLine> lines)
    {
        if (lines.SequenceEqual(_lines))
        {
            return;
        }
        var isSame = lines.Select(Shape).SequenceEqual(_lines.Select(Shape));
        _lines = lines;
        AccessibilityName = string.Join(". ", lines.Select(line => line.Name));
        if (!isSame)
        {
            Build();
        }
        foreach (var (sign, part) in lines.SelectMany(line => line.Signs.Concat(line.Into)).Zip(_signs))
        {
            var (warning, number) = (part.GetChild<Glyph>(1), part.GetChild<Label>(2));
            number.Text = sign.Number;
            number.Visible = sign.Number.Length > 0;
            number.AddThemeColorOverride("font_color", sign.IsMissing ? Style.Care : Style.Ink);
            warning.Visible = sign.IsMissing;
            part.Modulate = sign.IsPale ? Pale : Colors.White;
        }
        foreach (var (line, words) in lines.Where(line => line.Words.Length > 0).Zip(_words))
        {
            Say(words, line);
        }
        foreach (var (line, work) in lines.Where(line => line.Work.Length > 0).Zip(_work))
        {
            Fit(work, line.Work, _width - HammerSide - BetweenParts);
        }
        foreach (var (line, coins) in lines.Where(line => line.Coins.Length > 0).Zip(_coins))
        {
            coins.Text = line.Coins;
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

    private static string Shape(GoodLine line) =>
        $"{line.Title}|{string.Join(',', line.Signs.Select(sign => sign.Good))}|{string.Join(',', line.Into.Select(sign => sign.Good))}|{line.MakesWords}|{line.Words.Length > 0}|{line.Work.Length > 0}|{line.Coins.Length > 0}";

    private void Build()
    {
        Dictionary<string, Control> old = new(_parts);
        _parts.Clear();
        _rows.Clear();
        _signs.Clear();
        _words.Clear();
        _work.Clear();
        _coins.Clear();
        T Keep<T>(string place, Func<T> make)
            where T : Control
        {
            if (!old.Remove(place, out var part))
            {
                AddChild(part = make());
            }
            _parts.Add(place, part);
            return (T)part;
        }
        for (var i = 0; i < _lines.Count; i++)
        {
            var (line, row) = (_lines[i], i);
            var title = line.Title.Length > 0 ? Keep($"{row} {line.Title}", () => Style.Text(line.Title, Style.Body, Style.SoftInk)) : null;
            List<Control> parts = [];
            void Show(IReadOnlyList<GoodSign> signs, bool isInto)
            {
                foreach (var sign in signs)
                {
                    var part = Keep($"{row} {isInto} {sign.Good}", () => Sign(sign.Good, row, isInto));
                    _signs.Add(part);
                    parts.Add(part);
                }
            }
            void Hammer()
            {
                if (line.Work.Length > 0)
                {
                    var work = Keep($"{row} work", () => Work(row));
                    _work.Add(work.GetChild<Label>(1));
                    parts.Add(work);
                }
                if (line.Coins.Length > 0)
                {
                    var coins = Keep($"{row} coins", () => Work(row, true));
                    _coins.Add(coins.GetChild<Label>(1));
                    parts.Add(coins);
                }
            }
            Show(line.Signs, false);

            // The work is a part of the price, so it stands before the arrow.
            var isBefore = line.Into.Count > 0 || line.MakesWords;
            if (isBefore)
            {
                Hammer();
            }
            if (line.Into.Count > 0 || line.MakesWords)
            {
                parts.Add(Keep($"{row} arrow", () => Style.Text("→", Style.Body, Style.SoftInk)));
            }
            Show(line.Into, true);
            if (line.Words.Length > 0)
            {
                var words = Keep($"{row} words", Words);
                _words.Add(words);
                parts.Add(words);
            }
            if (!isBefore)
            {
                Hammer();
            }
            _rows.Add((title, parts));
        }
        foreach (var part in old.Values)
        {
            RemoveChild(part);
            part.QueueFree();
        }
        QueueSort();
        UpdateMinimumSize();
    }

    private HBoxContainer Sign(Good good, int row, bool isInto)
    {
        var part = Style.Row(3, TopBar.Picture(_studio.Of(good), PictureSide), new Glyph(Interface.Sign.Warning, WarningSide, Style.Care), Style.Text("", Style.Body));

        // A line below can show the same good again. The robot must find both.
        var again = _signs.Count(one => $"{one.Name}".StartsWith($"Good{good}", StringComparison.Ordinal));
        part.Name = $"Good{good}{(again == 0 ? "" : again + 1)}";

        // The picture stays while its numbers change, so the tip asks for the sign of now.
        GoodSign? Now() => _lines.ElementAtOrDefault(row) is { } line ? (isInto ? line.Into : line.Signs).FirstOrDefault(sign => sign.Good == good) : null;
        return _tip is null ? part : TipLayer.For(part, () => _tip(Now()));
    }

    private Label Words()
    {
        var words = Style.Text("", Style.Body);
        return _tip is null ? words : TipLayer.For(words, () => _tip(null));
    }

    // The hammer says that it is work and no good, and the coin says what the work costs.
    private HBoxContainer Work(int row, bool isCoins = false)
    {
        var part = Style.Row(BetweenParts, new Glyph(isCoins ? Interface.Sign.Coin : Interface.Sign.Build, HammerSide, Style.SoftInk), Style.Text("", Style.Body));
        part.Name = $"{(isCoins ? "Coins" : "Work")}{row}";
        string Parts() => _lines.ElementAtOrDefault(row) is not { } line ? "" : isCoins ? line.CoinsMore : line.WorkMore;
        return _workTip is null ? part : TipLayer.For(part, () => _workTip(Parts()));
    }

    // Words that are wider than the table break into lines.
    private void Say(Label words, GoodLine line)
    {
        words.AddThemeColorOverride("font_color", line.Level == Level.Good ? Style.SoftInk : Style.Of(line.Level));
        Fit(words, line.Words, _width);
    }

    private static void Fit(Label words, string text, float width)
    {
        words.Text = text;
        (words.AutowrapMode, words.CustomMinimumSize) = (TextServer.AutowrapMode.Off, Vector2.Zero);
        if (words.GetCombinedMinimumSize().X > width)
        {
            (words.AutowrapMode, words.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new(width, 0));
        }
    }

    // Finds the place of each part. The size and the places come from the same steps, so they always fit.
    private Vector2 Place(bool isForReal)
    {
        var start = _rows.Select(row => row.Title is { } title ? title.GetCombinedMinimumSize().X + AfterTitle : 0).DefaultIfEmpty().Max();
        var (far, top) = (0f, 0f);
        foreach (var (title, parts) in _rows)
        {
            var high = parts.Select(part => part.GetCombinedMinimumSize().Y).Append(title?.GetCombinedMinimumSize().Y ?? 0).Max();
            void Put(Control part, Vector2 at)
            {
                var size = part.GetCombinedMinimumSize();
                far = Mathf.Max(far, at.X + size.X);
                if (isForReal)
                {
                    FitChildInRect(part, new(at.X, Mathf.Round(at.Y + ((high - size.Y) / 2)), size));
                }
            }
            if (title is not null)
            {
                Put(title, new(0, top));
            }
            var x = start;
            foreach (var part in parts)
            {
                var wide = part.GetCombinedMinimumSize().X;
                if (x > start && x + wide > _width)
                {
                    (x, top) = (start, top + high + BetweenLines);
                }
                Put(part, new(x, top));
                x += wide + BetweenGoods;
            }
            top += high + BetweenLines;
        }
        return new(far, Mathf.Max(0, top - BetweenLines));
    }
}

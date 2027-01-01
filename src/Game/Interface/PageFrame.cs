using Godot;
using Terra.Play.Panels;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>
/// The frame of a page about the city or a neighbor. It has the head, the width and the arrow of a panel, so a player who
/// reads a panel reads a page too. It stands at the top left, and the middle of the world stays free.
/// </summary>
internal abstract partial class PageFrame() : MarblePlate(Around)
{
    /// <summary>The room of the parts. It is the same as in a panel.</summary>
    protected const float Wide = CommandRow.Room;

    private const float LeastTop = 62;
    private const float Side = 14;
    private const int Around = 11;
    private const float ButtonSide = 26;
    private const float LeastRest = 110;
    private ScrollPart? _rest;
    private Control? _inside;

    // Godot sends the wheel through a part to the world behind it. A list that ends below the mouse then moved the world.
    public override void _Ready() => MouseForcePassScrollEvents = false;

    /// <summary>The arrow is open. It stays open for the next page of the same kind.</summary>
    protected bool HasRest { get; private set; }

    /// <summary>What a new page must read.</summary>
    protected abstract Texts Texts { get; }

    /// <summary>Makes the page again at once, after a click on the arrow.</summary>
    protected abstract void Again();

    /// <param name="picture">A flag or a sign.</param>
    /// <param name="title">Whose page it is.</param>
    /// <param name="now">The line below the title. A page with parts to choose has it below them, because it speaks of the chosen one.</param>
    /// <param name="close">It closes the page.</param>
    /// <param name="key">The key that opens and closes it.</param>
    /// <param name="beside">A small part at the right, such as a face.</param>
    /// <param name="hasMore">The page has something behind an arrow.</param>
    protected VBoxContainer Head(Control picture, string title, StateLine? now, Action close, string key, Control? beside = null, bool hasMore = true)
    {
        var name = Style.Text(title, Style.Part, Style.TerracottaDark, true);
        (name.SizeFlagsHorizontal, name.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

        // The player can write a wide name for the imperium. Smaller letters are better than a cut name.
        name.Resized += () => name.AddThemeFontSizeOverride("font_size", TitleSizes.FirstOrDefault(size => Fits(name, size), TitleSizes[^1]));
        var row = Style.Row(Style.Near, picture, name);
        row.CustomMinimumSize = new(Wide, 0);
        if (beside is not null)
        {
            beside.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(beside);
        }
        if (hasMore)
        {
            row.AddChild(Arrow());
        }
        row.AddChild(new SlotButton(ButtonSide, "", close, sign: Sign.Close) { IsBare = true, Tip = () => new(Texts["command.close"], Key: key), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        return now is null ? Style.Column(2, row) : Style.Column(2, row, now);
    }

    private static readonly int[] TitleSizes = [Style.Part, Style.Name, 18, Style.Small, 13];

    private static bool Fits(Label name, int size) => name.GetThemeFont("font").GetStringSize(name.Text, HorizontalAlignment.Left, -1, size).X <= name.Size.X;

    /// <summary>A line of the page, with its whole sentence in the tip and a link to who or what can help.</summary>
    protected static StateLine Line(PageNow now, WordButton? link = null)
    {
        var line = new StateLine { Name = "PageNow", Room = Wide, AccessibilityName = now.More };
        Tell(line, now, link);
        return line;
    }

    protected static void Tell(StateLine line, PageNow now, WordButton? link)
    {
        line.Set(now.Words, now.Level);
        line.LinkTo(link);
        line.AccessibilityName = now.More.Length > 0 ? now.More : now.Words;
    }

    /// <summary>What the arrow opens. A long one gets a scroll, so the letters stay large.</summary>
    protected Control Rest(Control inside)
    {
        _inside = inside;
        return _rest = new ScrollPart(inside) { Name = "Rest", SizeFlagsVertical = SizeFlags.ShrinkBegin };
    }

    /// <summary>Gives the page its size and its place. Call it in each look.</summary>
    protected void Put()
    {
        var screen = GetViewportRect().Size;
        var top = Mathf.Max(LeastTop, TopBar.EndOver(Side + GetCombinedMinimumSize().X) + 6);
        if (IsInstanceValid(_rest) && IsInstanceValid(_inside) && _rest!.IsInsideTree())
        {
            var others = GetCombinedMinimumSize().Y - _rest.CustomMinimumSize.Y;
            var high = Mathf.Min(_inside!.GetCombinedMinimumSize().Y, Mathf.Max(LeastRest, screen.Y - top - others - Side));
            if (!Mathf.IsEqualApprox(_rest.CustomMinimumSize.Y, high))
            {
                _rest.CustomMinimumSize = new(0, high);
            }
        }
        ResetSize();
        Scale = Vector2.One * Mathf.Min(1, Mathf.Min((screen.X - (2 * Side)) / Size.X, (screen.Y - top - 6) / Size.Y));
        Position = new(Side, top);
    }

    private SlotButton Arrow() => new(ButtonSide, "", () =>
    {
        HasRest = !HasRest;

        // The arrow is a part of what goes away, so its click ends first.
        Callable.From(Again).CallDeferred();
    }, sign: HasRest ? Sign.Less : Sign.More)
    {
        Name = "PageMore",
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        AccessibilityName = Texts[HasRest ? "panel.less" : "panel.more"],
        Tip = () => new(Texts[HasRest ? "panel.less" : "panel.more"]),
    };
}

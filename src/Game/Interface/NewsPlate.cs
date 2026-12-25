using Godot;
using Terra.Play.Words;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Game.Interface;

/// <summary>What only happened: one small sign with a number for each kind of news. A click opens and closes the list.</summary>
internal sealed partial class NewsPlate : PanelContainer
{
    private const float SignSize = 19;
    private readonly Func<Notice, Control?> _pictureOf;
    private readonly HBoxContainer _row = Style.Row(10);
    private string _shown = "";
    private bool _isHovered;

    /// <param name="texts">The words of the player.</param>
    /// <param name="pictureOf">The face of a child, the flag of a city or another picture, or null for a sign.</param>
    public NewsPlate(Texts texts, Func<Notice, Control?> pictureOf)
    {
        _pictureOf = pictureOf;
        Name = "News";
        Visible = false;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddChild(_row);
        TipLayer.For(this, () => new(texts["news.title"], HasList ? "" : texts["news.help"]));
        MouseEntered += () => Paint(true);
        MouseExited += () => Paint(false);
        Paint(false);
    }

    public NewsPlate()
        : this(null!, _ => null)
    {
    }

    /// <summary>The player reads the news below the signs.</summary>
    public bool HasList { get; private set; }

    /// <summary>Where it goes in the stack.</summary>
    public Vector2 Place { get; set; }

    /// <summary>It stood nowhere before, so it does not glide.</summary>
    public bool IsNew { get; private set; } = true;

    public void Show(IReadOnlyList<NewsSign> news)
    {
        IsNew = !Visible;
        Visible = news.Count > 0;
        HasList &= Visible;
        var now = string.Join('|', news.Select(sign => $"{sign.Group} {sign.Count} {sign.Latest.Target}"));
        if (now == _shown)
        {
            return;
        }
        _shown = now;
        Style.Clear(_row);
        foreach (var sign in news)
        {
            var picture = _pictureOf(sign.Latest) ?? new Glyph(SignOf(sign.Group), SignSize, Style.TerracottaDark) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            _row.AddChild(Style.Row(5, picture, Style.Text($"{sign.Count}", Style.Body)));
        }
        ResetSize();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton click)
        {
            return;
        }
        AcceptEvent();
        if (click is { ButtonIndex: MouseButton.Left, Pressed: false })
        {
            HasList = !HasList;
            Paint(_isHovered);
        }
    }

    // The two people of a wedding have no picture together, so it is a heart.
    private static Sign SignOf(NewsGroup group) => group switch
    {
        NewsGroup.Wedding or NewsGroup.Favorite => Sign.Remember,
        NewsGroup.Knowledge => Sign.Knowledge,
        NewsGroup.Neighbor => Sign.Trade,
        _ => Sign.Person,
    };

    private void Paint(bool isHovered)
    {
        _isHovered = isHovered;
        var box = Style.Box(HasList ? Style.StoneActive : isHovered ? Style.StoneLight : new Color(Style.Marble, 0.97f), isHovered || HasList ? Style.Terracotta : new Color(Style.BronzeDark, 0.55f));
        (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(Style.Shadow, 0.25f), 6, new(0, 2));
        box.SetContentMarginAll(4);
        (box.ContentMarginLeft, box.ContentMarginRight) = (6, 9);
        AddThemeStyleboxOverride("panel", box);
    }
}

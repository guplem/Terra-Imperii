using Godot;
using Terra.Game.Interface;
using Terra.Play.Knowledge;

namespace Terra.Game.Knowledge;

/// <summary>
/// One piece of knowledge as one line of a list. Its sign says the state too, so the color is never the only sign: a hook is
/// known, a scroll can be learned now, and an empty place waits for something else. A house at the end means that the
/// piece opens a building. The tile changes in place, so a click never loses it.
/// </summary>
internal sealed partial class PieceTile : PanelContainer
{
    public const float Wide = 202;
    private const float SignSize = 20;
    private const float EndSize = 16;
    private const float Around = 14;
    private const float RowGap = 6;
    private readonly Action<PieceCard> _press;
    private readonly Glyph _sign = new(Sign.None, SignSize) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label _name = Style.Paragraph("", 0, Style.Small);
    private readonly SeasonBar _share = new() { CustomMinimumSize = new(60, 5) };
    private readonly Glyph _wish = new(Sign.Wish, EndSize, Style.Terracotta) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private PieceCard? _card;
    private bool _isChosen;
    private bool _isHovered;

    public PieceTile()
        : this(false, _ => { })
    {
    }

    public PieceTile(bool opensBuilding, Action<PieceCard> press)
    {
        _press = press;
        CustomMinimumSize = new(Wide, 40);
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;

        // The place of the star is always free, so the words do not jump when the player chooses a wish.
        _name.CustomMinimumSize = new(Wide - Around - SignSize - RowGap - ((EndSize + RowGap) * (opensBuilding ? 2 : 1)), 0);
        var words = Style.Column(3, _name, _share);
        words.Alignment = BoxContainer.AlignmentMode.Center;
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var row = Style.Row((int)RowGap, _sign, words, _wish);
        if (opensBuilding)
        {
            row.AddChild(new Glyph(Sign.KeepBuilding, EndSize, Style.BronzeDark) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        }
        AddChild(row);
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
        TipLayer.For(this, () => new(_card?.Name ?? "", _card?.Gives ?? ""));
    }

    public void Show(PieceCard card, bool isChosen)
    {
        (_card, _isChosen) = (card, isChosen);
        var isFar = card.Nearness == Nearness.Far;
        (_sign.Sign, _sign.Color) = card.Who?.IsInDanger == true ? (Sign.Warning, Style.Care)
            : card.Nearness == Nearness.Known ? (Sign.Done, Style.Good)
            : (isFar ? Sign.None : Sign.Knowledge, Style.TerracottaDark);
        _name.Text = card.Name;
        _name.AddThemeColorOverride("font_color", isFar ? Style.SoftInk : Style.Ink);
        _share.Visible = card.Nearness != Nearness.Known && card.Share > 0;
        _share.Share = card.Share;
        _wish.Visible = card.IsWish;
        Paint();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton click)
        {
            return;
        }
        AcceptEvent();
        if (click is { ButtonIndex: MouseButton.Left, Pressed: false } && _card is not null)
        {
            _press(_card);
        }
    }

    private void Hover(bool on)
    {
        _isHovered = on;
        Paint();
    }

    private void Paint()
    {
        // A choice has no frame of its own. Only the chosen one and the one below the mouse have a ground.
        var fill = _isChosen ? new Color(Style.StoneActive, 0.75f) : new Color(Style.StoneLight, _isHovered ? 0.9f : 0);
        var box = Style.Box(fill, Style.Terracotta, Style.Round, 0);
        box.BorderWidthLeft = _isChosen ? 4 : 0;
        box.SetContentMarginAll(4);
        box.ContentMarginLeft = box.ContentMarginRight = Around / 2;
        AddThemeStyleboxOverride("panel", box);
    }
}

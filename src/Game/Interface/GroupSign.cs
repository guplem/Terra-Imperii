using Godot;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// The picture of a group or of a good in the top bar. When one good of a group is short, its picture takes the place of
/// the group, with a warning on its corner. So the bar names the good, and nothing moves.
/// </summary>
internal sealed partial class GroupSign : Control
{
    public const float Side = 27;
    private const float BadgeSide = 15;
    private const float Air = 3;

    private readonly IconStudio _studio;
    private readonly Texture2D? _own;
    private readonly TextureRect _picture;
    private readonly Glyph? _glyph;
    private readonly Glyph _badge;
    private Good _short;

    public GroupSign()
        : this(null!, BarGroup.Food)
    {
    }

    public GroupSign(IconStudio studio, BarGroup group)
        : this(studio, group switch
        {
            BarGroup.Food => null,
            BarGroup.Wood => studio.Of(Good.Wood),
            BarGroup.Stone => studio.Of(Good.Stone),
            BarGroup.Tools => studio.Of(Good.Tool),
            BarGroup.Arms => studio.Of(Good.Sword),
            _ => studio.OfMaterials(),
        })
    {
    }

    /// <param name="studio">It has the pictures.</param>
    /// <param name="own">The picture of the group, or null for the bowl of the food.</param>
    public GroupSign(IconStudio studio, Texture2D? own)
    {
        (_studio, _own) = (studio, own);
        Style.Quiet(this);
        CustomMinimumSize = new(Side, Side);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _picture = TopBar.Picture(own ?? new ImageTexture(), Side);
        _picture.Size = new(Side, Side);
        AddChild(_picture);
        if (own is not null && own == studio?.OfMaterials())
        {
            // The crate has air around its things, so it needs more room to look as large as a log.
            (_picture.Position, _picture.Size) = (Vector2.One * -Air, Vector2.One * (Side + (2 * Air)));
        }
        if (own is null)
        {
            AddChild(_glyph = new Glyph(Sign.Food, TopBar.SignSide) { Size = new(TopBar.SignSide, TopBar.SignSide), Position = Vector2.One * (Side - TopBar.SignSide) / 2 });
            _picture.Visible = false;
        }
        AddChild(_badge = new Glyph(Sign.Warning, BadgeSide, Style.Care) { Size = new(BadgeSide, BadgeSide), Position = new(Side - BadgeSide + 3, Side - BadgeSide + 2), Visible = false });
    }

    /// <summary>Only the warning, for a sign that already is the good.</summary>
    public void Mark(bool isShort) => _badge.Visible = isShort;

    /// <param name="shortOne">The good that is short, or none.</param>
    /// <param name="level">The state of the whole group. The bowl of the food has its color.</param>
    public void Show(Good shortOne, Level level = Level.Good)
    {
        _glyph?.Color = Style.Of(level);
        if (_short == shortOne)
        {
            return;
        }
        _short = shortOne;
        var isShort = shortOne != Good.None;
        _badge.Visible = isShort;
        _glyph?.Visible = !isShort;
        _picture.Visible = isShort || _own is not null;
        _picture.Texture = isShort ? _studio.Of(shortOne) : _own;
    }
}

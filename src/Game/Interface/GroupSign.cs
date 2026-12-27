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
    private readonly Texture2D _own;
    private readonly TextureRect _picture;
    private readonly Glyph _badge;
    private Good _short;

    public GroupSign()
        : this(null!, BarGroup.Food)
    {
    }

    public GroupSign(IconStudio studio, BarGroup group)
        : this(studio, group switch
        {
            BarGroup.Food => studio.OfFood(),
            BarGroup.Wood => studio.Of(Good.Wood),
            BarGroup.Stone => studio.Of(Good.Stone),
            BarGroup.Tools => studio.OfTools(),
            BarGroup.Arms => studio.Of(Good.Sword),
            _ => studio.OfMaterials(),
        })
    {
    }

    /// <param name="studio">It has the pictures.</param>
    /// <param name="own">The picture of the group, or of a good that the player pinned.</param>
    public GroupSign(IconStudio studio, Texture2D own)
    {
        (_studio, _own) = (studio, own);
        Style.Quiet(this);
        CustomMinimumSize = new(Side, Side);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _picture = TopBar.Picture(own, Side);
        _picture.Size = new(Side, Side);
        AddChild(_picture);
        if (own is not null && (own == studio?.OfMaterials() || own == studio?.OfFood()))
        {
            // The crate and the basket have air around their things, so they need more room to look as large as a log.
            (_picture.Position, _picture.Size) = (Vector2.One * -Air, Vector2.One * (Side + (2 * Air)));
        }
        AddChild(_badge = new Glyph(Sign.Warning, BadgeSide, Style.Care) { Size = new(BadgeSide, BadgeSide), Position = new(Side - BadgeSide + 3, Side - BadgeSide + 2), Visible = false });
    }

    /// <summary>Only the warning, for a sign that already is the good.</summary>
    public void Mark(bool isShort) => _badge.Visible = isShort;

    /// <param name="shortOne">The good that is short, or none.</param>
    /// <param name="level">The state of the whole group. The food can be short with no single good to name.</param>
    public void Show(Good shortOne, Level level = Level.Good)
    {
        (_badge.Visible, _badge.Color) = (shortOne != Good.None || level != Level.Good, level == Level.Bad ? Style.Bad : Style.Care);
        if (_short == shortOne)
        {
            return;
        }
        _short = shortOne;
        var isShort = shortOne != Good.None;
        _picture.Texture = isShort ? _studio.Of(shortOne) : _own;
    }
}

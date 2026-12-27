using Godot;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Interface;

/// <summary>
/// The corners of a building in the menu, always in the same places: what it gives at the top left, why it must wait at the
/// top right, whose it is at the bottom left, and its key at the bottom right.
/// </summary>
internal sealed class BuildingSlot
{
    private const float Side = 23;
    private const float Inner = 19;
    private const float SignSide = 16;
    private const float FlagSide = 16;
    private const float MarkSide = 12;
    private const float Edge = 3;
    private (bool, Texture2D?, bool) _shown;
    private Control? _state;

    public BuildingSlot(SlotButton button, SimWorld world, IconStudio studio, Design design)
    {
        Button = button;
        var gives = MenuSigns.Of(world, design);
        button.AddChild(Corner("Gives", new(Edge, Edge), gives.Good != Good.None ? Painted(studio.Of(gives.Good)) : Drawn(CardRows.SignOf(gives.Sign))));
        if (design.People is { } people)
        {
            button.AddChild(Corner("Whose", new(Edge, button.CustomMinimumSize.Y - Side - Edge), new FlagSign(CityFlag.Of(people), FlagSide)));
        }
    }

    public SlotButton Button { get; }

    /// <summary>Shows at the top right why the building must wait, or that it is the better one.</summary>
    /// <param name="isLocked">The city lacks a piece of knowledge.</param>
    /// <param name="lacks">The picture of the material that the city never had, or null.</param>
    /// <param name="isBetter">The replace tool offers it first.</param>
    public void Show(bool isLocked, Texture2D? lacks, bool isBetter)
    {
        var now = (isLocked, lacks, isBetter);
        if (now == _shown)
        {
            return;
        }
        _shown = now;
        Button.IsPale = isLocked || lacks is not null;
        _state?.Free();
        _state = null;
        Control? sign = isLocked ? Drawn(Sign.Lock) : lacks is not null ? Painted(lacks) : isBetter ? new Glyph(Sign.Up, SignSide, Style.Good) : null;
        if (sign is null)
        {
            return;
        }
        _state = Corner(isLocked ? "Locked" : lacks is not null ? "Lacks" : "Better", new(Button.CustomMinimumSize.X - Side - Edge, Edge), sign);
        if (!isLocked && lacks is not null)
        {
            _state.AddChild(new Glyph(Sign.Warning, MarkSide, Style.Care) { Size = Vector2.One * MarkSide, Position = new(-4, Side - MarkSide + 3) });
        }
        Button.AddChild(_state);
    }

    private static Panel Corner(string name, Vector2 place, Control sign)
    {
        var corner = Style.Quiet(new Panel { Name = name, Position = place, Size = Vector2.One * Side });
        corner.AddThemeStyleboxOverride("panel", Style.Box(new Color(Style.StoneLight, 0.94f), new Color(Style.BronzeDark, 0.45f), 3));
        sign.Size = sign.CustomMinimumSize;
        sign.Position = (corner.Size - sign.Size) / 2;
        corner.AddChild(sign);
        return corner;
    }

    private static Glyph Drawn(Sign sign) => new(sign, SignSide);

    private static TextureRect Painted(Texture2D? picture) => Style.Quiet(new TextureRect
    {
        Texture = picture,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        CustomMinimumSize = Vector2.One * Inner,
    });
}

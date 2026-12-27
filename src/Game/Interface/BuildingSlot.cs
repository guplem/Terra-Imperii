using Godot;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Interface;

/// <summary>
/// The corners of a building in the menu, always in the same places: what it gives at the top left, what is missing at the top
/// right, whose it is or that it is the better one at the bottom left, and its key at the bottom right.
/// </summary>
internal sealed class BuildingSlot
{
    private const float Side = 26;
    private const float Inner = 23;
    private const float SignSide = 18;
    private const float FlagSide = 18;
    private const float MarkSide = 12;
    private const float Edge = 2;
    private (MenuMarks, Texture2D?) _shown;
    private Control? _missing;
    private Control? _better;

    public BuildingSlot(SlotButton button, SimWorld world, IconStudio studio, Design design)
    {
        Button = button;
        var gives = MenuSigns.Of(world, design);
        button.AddChild(Corner("Gives", new(Edge, Edge), gives.Good != Good.None ? Painted(studio.Of(gives.Good)) : Drawn(CardRows.SignOf(gives.Sign))));
        if (design.People is { } people)
        {
            button.AddChild(Corner("Whose", LowerLeft, new FlagSign(CityFlag.Of(people), FlagSide)));
        }
    }

    public SlotButton Button { get; }

    /// <summary>Shows what is missing, and that it is the better one.</summary>
    /// <param name="marks">What the rules say.</param>
    /// <param name="lacks">The picture of the missing material, or null.</param>
    public void Show(MenuMarks marks, Texture2D? lacks)
    {
        if ((marks, lacks) == _shown)
        {
            return;
        }
        _shown = (marks, lacks);
        Button.IsPale = marks.IsLocked;
        _missing?.Free();
        _better?.Free();
        (_missing, _better) = (null, null);
        if (marks.IsLocked || lacks is not null)
        {
            _missing = Corner(marks.IsLocked ? "Locked" : "Lacks", new(Button.CustomMinimumSize.X - Side - Edge, Edge), marks.IsLocked ? Drawn(Sign.Lock) : Painted(lacks));
            if (!marks.IsLocked)
            {
                _missing.AddChild(new Glyph(Sign.Warning, MarkSide, Style.Care) { Size = Vector2.One * MarkSide, Position = new(-4, Side - MarkSide + 3) });
            }
            Button.AddChild(_missing);
        }
        if (marks.IsBetter)
        {
            _better = Corner("Better", LowerLeft, new Glyph(Sign.Up, SignSide, Style.Good));
            Button.AddChild(_better);
        }
    }

    // No building has both signs of this place: the replace tool never offers one of another people.
    private Vector2 LowerLeft => new(Edge, Button.CustomMinimumSize.Y - Side - Edge);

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

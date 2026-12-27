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
    // The plates of the corners grow with the button.
    private const float Share = 0.3f;
    private const float InnerShare = 0.88f;
    private const float SignShare = 0.76f;

    // The plate of a missing material is so much wider than the others.
    private const float LacksWide = 1.75f;
    private const float MarkShare = 0.72f;
    private const float Edge = 4;
    private (MenuMarks, Texture2D?) _shown;
    private Control? _missing;
    private Control? _better;

    private readonly float _side;

    public BuildingSlot(SlotButton button, SimWorld world, IconStudio studio, Design design)
    {
        Button = button;
        _side = Mathf.Round(button.CustomMinimumSize.Y * Share);
        var gives = MenuSigns.Of(world, design);
        button.AddChild(Corner("Gives", new(Edge, Edge), gives.Good != Good.None ? Painted(studio.Of(gives.Good)) : Drawn(CardRows.SignOf(gives.Sign))));
        if (design.People is { } people)
        {
            button.AddChild(Corner("Whose", LowerLeft, new FlagSign(CityFlag.Of(people), _side * SignShare)));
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
        Button.IsGray = marks.IsLocked;
        _missing?.Free();
        _better?.Free();
        (_missing, _better) = (null, null);
        if (marks.IsLocked || lacks is not null)
        {
            _missing = marks.IsLocked ? Corner("Locked", new(Button.CustomMinimumSize.X - _side - Edge, Edge), Drawn(Sign.Lock)) : Lacks(lacks);
            Button.AddChild(_missing);
        }
        if (marks.IsBetter)
        {
            _better = Corner("Better", LowerLeft, new Glyph(Sign.Up, _side * SignShare, Style.Good));
            Button.AddChild(_better);
        }
    }

    // No building has both signs of this place: the replace tool never offers one of another people.
    private Vector2 LowerLeft => new(Edge, Button.CustomMinimumSize.Y - _side - Edge);

    private Panel Corner(string name, Vector2 place, Control sign)
    {
        var corner = Style.Quiet(new Panel { Name = name, Position = place, Size = Vector2.One * _side });
        corner.AddThemeStyleboxOverride("panel", Style.Box(Style.StoneLight, new Color(Style.Bronze, 0.75f)));
        sign.Size = sign.CustomMinimumSize;
        sign.Position = (corner.Size - sign.Size) / 2;
        corner.AddChild(sign);
        return corner;
    }

    // It says "! clay", as the card does. With the plate of the others, the material looked like a second gift of the building.
    private Panel Lacks(Texture2D? picture)
    {
        var size = new Vector2(Mathf.Round(_side * LacksWide), _side);
        var plate = Style.Quiet(new Panel { Name = "Lacks", Position = new(Button.CustomMinimumSize.X - size.X - Edge, Edge), Size = size });
        plate.AddThemeStyleboxOverride("panel", Style.Box(Style.StoneLight.Lerp(Style.Care, 0.3f), Style.Care, width: 2));
        var mark = Mathf.Round(_side * MarkShare);
        plate.AddChild(new Glyph(Sign.Warning, mark, Style.Care) { Size = Vector2.One * mark, Position = new(Edge, Mathf.Round((_side - mark) / 2)) });
        var good = Painted(picture);
        good.Size = good.CustomMinimumSize;
        good.Position = new(size.X - good.Size.X - 2, (_side - good.Size.Y) / 2);
        plate.AddChild(good);
        return plate;
    }

    private Glyph Drawn(Sign sign) => new(sign, Mathf.Round(_side * SignShare));

    private TextureRect Painted(Texture2D? picture) => Style.Quiet(new TextureRect
    {
        Texture = picture,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        CustomMinimumSize = Vector2.One * _side * InnerShare,
    });
}

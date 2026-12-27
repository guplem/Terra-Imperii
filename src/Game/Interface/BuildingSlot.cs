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
    private const float MarkSide = 12;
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
            _missing = Corner(marks.IsLocked ? "Locked" : "Lacks", new(Button.CustomMinimumSize.X - _side - Edge, Edge), marks.IsLocked ? Drawn(Sign.Lock) : Painted(lacks));
            if (!marks.IsLocked)
            {
                _missing.AddChild(new Glyph(Sign.Warning, MarkSide, Style.Care) { Size = Vector2.One * MarkSide, Position = new(-4, _side - MarkSide + 3) });
            }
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

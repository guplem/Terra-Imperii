using Godot;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// `--signs=StoneAxe,Spear` shows the signs of these goods on the marble of the panels: large, and as small as in a meter.
/// Look at a new sign beside the others here, because a sign alone always looks clear.
/// </summary>
internal sealed partial class SignSheet : PanelContainer
{
    private static readonly float[] Sides = [96, 32, 24];

    public SignSheet()
        : this(null!, "")
    {
    }

    /// <param name="studio">It has the pictures.</param>
    /// <param name="goods">The names of the goods.</param>
    public SignSheet(IconStudio studio, string goods)
    {
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Style.Marble, ContentMarginLeft = 24, ContentMarginRight = 24, ContentMarginTop = 18, ContentMarginBottom = 18 });
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Both;
        var table = new GridContainer { Columns = goods.Split(',').Length };
        AddChild(table);
        foreach (var side in Sides)
        {
            foreach (var good in goods.Split(',').Select(Enum.Parse<Good>))
            {
                var picture = TopBar.Picture(studio.Of(good), side);
                picture.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
                table.AddChild(picture);
            }
        }
    }
}

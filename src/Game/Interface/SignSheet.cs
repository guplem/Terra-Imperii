using Godot;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// `--signs=StoneAxe,Spear` shows the signs of these goods on the marble of the panels: large, and as small as in a meter.
/// `--signs=all` shows each <see cref="Sign"/>: large, in a command, not possible, under the pointer, chosen, and small.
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
        if (goods == "all")
        {
            var all = new GridContainer { Columns = 10 };
            AddChild(all);
            foreach (var sign in Enum.GetValues<Sign>().Where(sign => sign != Sign.None))
            {
                all.AddChild(All(sign));
            }
            return;
        }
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

    private static VBoxContainer All(Sign sign)
    {
        static Control On(Sign sign, Color ground, Color line)
        {
            var plate = new PanelContainer();
            plate.AddThemeStyleboxOverride("panel", Style.Box(ground, line));
            plate.AddChild(new Glyph(sign, 24));
            return plate;
        }
        var clear = new Color(1, 1, 1, 0);
        return Style.Column(
            2,
            Style.Row(3, new Glyph(sign, 72), Style.Column(2, On(sign, Style.StoneLight, Style.Terracotta), On(sign, Style.StoneActive, Style.Terracotta), new Glyph(sign, 16))),
            Style.Row(5, On(sign, clear, clear), new Glyph(sign, 24) { Modulate = new(1, 1, 1, 0.4f) }, new Glyph(sign, 24, Style.Good), new Glyph(sign, 24, Style.Bad)),
            Style.Text($"{sign}", Style.Mark, Style.SoftInk));
    }
}

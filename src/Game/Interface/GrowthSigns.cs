using Godot;
using Terra.Sim.Families;

namespace Terra.Game.Interface;

/// <summary>
/// Four small signs below the number of the people: beds, food, wood and mood. A missing one is amber with a line below
/// it, and a true one is pale. So one look says why nobody comes, also without the colors.
/// </summary>
internal sealed partial class GrowthSigns : HBoxContainer
{
    private const float Big = 12;

    private readonly (GrowthPart Part, Glyph Sign, ColorRect Line)[] _signs;

    public GrowthSigns()
    {
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 3);
        _signs = [Make(GrowthPart.Beds, Sign.Bed), Make(GrowthPart.Food, Sign.Food), Make(GrowthPart.Wood, Sign.Warmth), Make(GrowthPart.Mood, Sign.Happy)];
    }

    public void Show(IReadOnlyList<GrowthNeed> needs)
    {
        foreach (var (part, sign, line) in _signs)
        {
            var isMet = needs.First(need => need.Part == part).IsMet;
            var color = isMet ? new Color(Style.Bronze, 0.6f) : Style.Care;
            if (sign.Color != color)
            {
                sign.Color = color;
                line.Color = isMet ? Colors.Transparent : color;
            }
            if (part == GrowthPart.Mood && sign.Sign != (isMet ? Sign.Happy : Sign.Sad))
            {
                sign.Sign = isMet ? Sign.Happy : Sign.Sad;
            }
        }
    }

    private (GrowthPart, Glyph, ColorRect) Make(GrowthPart part, Sign sign)
    {
        var glyph = new Glyph(sign, Big, Style.Bronze);
        var line = Style.Quiet(new ColorRect { CustomMinimumSize = new(Big, 2), Color = Colors.Transparent });
        AddChild(Style.Column(0, glyph, line));
        return (part, glyph, line);
    }
}

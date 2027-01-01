using Godot;

namespace Terra.Game.Interface;

/// <summary>
/// The sign of an action or of an information, from <see cref="SignArt"/>. It has two tones of one color, so nobody takes
/// it for a painted good. The coin is a thing that is owned, so it keeps its own colors. The engine draws the curves for the pixels of the screen, so it is sharp at each size.
/// </summary>
internal sealed partial class Glyph : Control
{
    // One drawing takes about a tenth of a millisecond, and then all panels share it.
    private static readonly Dictionary<(Sign Sign, float Side, Color Color, Color Ground), DpiTexture> Drawn = [];

    private Sign _sign;
    private Color _color = Style.Ink;

    public Glyph()
        : this(Sign.None)
    {
    }

    public Glyph(Sign sign, float size = 22, Color? color = null)
    {
        (_sign, _color) = (sign, color ?? Style.Ink);
        CustomMinimumSize = new(size, size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public Sign Sign
    {
        get => _sign;
        set
        {
            if (_sign != value)
            {
                _sign = value;
                QueueRedraw();
            }
        }
    }

    public Color Color
    {
        get => _color;
        set
        {
            if (_color != value)
            {
                _color = value;
                QueueRedraw();
            }
        }
    }

    public override void _Draw()
    {
        var side = Mathf.Min(Size.X, Size.Y);
        if (_sign == Sign.None || side < 1)
        {
            return;
        }
        var key = (_sign, side, new Color(_color, 1), Style.Marble);
        if (!Drawn.TryGetValue(key, out var picture))
        {
            Drawn[key] = picture = DpiTexture.CreateFromString(Picture(_sign, _color), side / 24);
        }
        DrawTextureRect(picture, new Rect2((Size - (Vector2.One * side)) / 2, Vector2.One * side), false, new Color(1, 1, 1, _color.A));
    }

    private static string Picture(Sign sign, Color color)
    {
        // A cut shows the ground: the marble, or a dark plate below a pale sign.
        var cut = color.Luminance > 0.55f ? new Color("5f1a0f") : Style.Marble.Lightened(0.35f);

        // The person chose the pin with its colors: a dark edge and a body of terracotta. Where nothing is fixed, it has two tones as the others.
        var isPin = sign == Sign.Pin && color.S > 0.6f;
        var (edge, light) = isPin ? (Style.Ink, Style.Terracotta) : (color, InLight(color));
        var body = SignArt.All[sign].Replace("{a}", Html(edge)).Replace("{b}", Html(light)).Replace("{c}", Html(cut));
        return $"""<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">{body}</svg>""";
    }

    // The sun is gold, so the side in the light is brighter and nearer to gold. A pale sign gets a shadow side in place of it.
    private static Color InLight(Color color)
    {
        color.ToHsv(out var hue, out var saturation, out var value);
        const float gold = 0.105f;
        return value > 0.8f
            ? Color.FromHsv(hue, Mathf.Min(1, saturation * 1.2f), value * 0.8f)
            : Color.FromHsv(Mathf.Lerp(hue, gold, 0.35f), Mathf.Min(saturation, 0.62f), value + ((1 - value) * 0.5f));
    }

    private static string Html(Color color) => $"#{color.ToHtml(false)}";
}

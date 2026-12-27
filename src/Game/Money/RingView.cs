using Godot;
using Terra.Game.Interface;
using Terra.Play.Money;
using Terra.Play.Words;

namespace Terra.Game.Money;

/// <summary>
/// The way of the coins as a ring: from the chest to the work, to the homes, to the market, and back to the chest. The
/// width of an arrow is its number, so a thin one shows at once where the coins stop.
/// </summary>
internal sealed partial class RingView : Control
{
    private const float High = 148;
    private const float Around = 21;
    private const float SignSide = 24;
    private const float Thin = 1.5f;
    private const float Thick = 9;
    private const float Head = 6;
    private const int Parts = 14;
    private const float Reach = 13;

    private static readonly (string Key, Sign Sign)[] Stops = [("chest", Sign.Coin), ("work", Sign.Build), ("homes", Sign.Bed), ("market", Sign.Trade)];

    private readonly Texts? _texts;
    private readonly Label[] _names;
    private CoinRing _ring = new(0, 0, 0, 0, 0, 0);
    private Func<int, string> _name = coins => $"{coins}";
    private Vector2 _mouse;

    public RingView()
        : this(null!, 0)
    {
    }

    public RingView(Texts texts, float wide)
    {
        _texts = texts;
        CustomMinimumSize = new(wide, High);
        _names = texts is null ? [] : [.. Stops.Select(stop => Style.Text(texts[$"ring.{stop.Key}"], Style.Small, Style.SoftInk))];
        foreach (var (stop, name, at) in Stops.Zip(_names, Places(wide)))
        {
            AddChild(new Glyph(stop.Sign, SignSide, Style.TerracottaDark) { Position = at - (Vector2.One * SignSide / 2), Size = Vector2.One * SignSide });
            AddChild(Style.Quiet(name));
        }
        TipLayer.For(this, Tip, true);
    }

    /// <param name="ring">The coins of yesterday.</param>
    /// <param name="name">A number with the name of the coins.</param>
    public void Show(CoinRing ring, Func<int, string> name)
    {
        _name = name;
        if (_ring != ring)
        {
            _ring = ring;
            AccessibilityName = string.Join(' ', Arrows().Select(arrow => _texts![$"ring.{arrow.Key}", name(arrow.Coins)]));
            QueueRedraw();
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion move)
        {
            _mouse = move.Position;
        }
    }

    public override void _Draw()
    {
        var most = Mathf.Max(1, Arrows().Max(arrow => arrow.Coins));
        foreach (var arrow in Arrows())
        {
            Bend(arrow, Thin + ((Thick - Thin) * arrow.Coins / most));
        }
        var places = Places(Size.X);
        for (var i = 0; i < places.Length; i++)
        {
            DrawCircle(places[i], Around, new Color(Style.Paper, 0.8f), true, -1, true);
            DrawArc(places[i], Around, 0, Mathf.Tau, 40, Style.Line, 1.2f, true);

            // The chest and the homes have their coins beside them, so these two have more words.
            var wide = _names[i].GetCombinedMinimumSize().X;
            _names[i].Position = i switch
            {
                0 or 2 => new(places[i].X - (wide / 2), places[i].Y + Around),
                1 => new(places[i].X + Around + 5, places[i].Y - Around - 2),
                _ => new(places[i].X + Around + 5, places[i].Y + Around - 18),
            };
        }
        Write($"{_ring.Chest}", places[0] + new Vector2(0, -Around - 7), Style.Lead, Style.Ink);
        Write($"{_ring.Homes}", places[2] + new Vector2(0, -Around - 7), Style.Lead, Style.Ink);
    }

    private static Vector2[] Places(float wide) => [new(34, High / 2), new(wide / 2, Around + 2), new(wide - 34, High / 2), new(wide / 2, High - Around - 2)];

    // The number of an arrow stands at its middle, away from the others.
    private Arrow[] Arrows()
    {
        var at = Places(Size.X > 1 ? Size.X : CustomMinimumSize.X);
        Arrow[] ring = [new("pay", at[0], at[1], _ring.Pay), new("pay", at[1], at[2], _ring.Pay), new("buy", at[2], at[3], _ring.Sales), new("sales", at[3], at[0], _ring.Sales)];
        return _ring.Tax > 0 ? [.. ring, new("tax", at[2], at[0], _ring.Tax)] : ring;
    }

    private void Bend(Arrow arrow, float width)
    {
        Vector2[] line = [.. Enumerable.Range(0, Parts + 1).Select(i => arrow.At(i / (float)Parts)).Where(point => point.DistanceTo(arrow.From) > Around + 5 && point.DistanceTo(arrow.To) > Around + 5 + Head)];
        if (line.Length < 2)
        {
            return;
        }
        var color = arrow.Coins == 0 ? new Color(Style.Accent, 0.45f) : Style.Accent;
        DrawPolyline(line, color, width, true);
        var way = (line[^1] - line[^2]).Normalized();
        var side = way.Orthogonal() * ((width / 2) + 4);
        DrawColoredPolygon([line[^1] + side, line[^1] + (way * (Head + (width / 2))), line[^1] - side], color);
        Write($"{arrow.Coins}", arrow.Number, Style.Body, Style.Ink);
    }

    private void Write(string text, Vector2 at, int size, Color color)
    {
        var wide = Style.WideOf(text, size);
        DrawString(GetThemeDefaultFont(), at + new Vector2(-wide / 2, 0), text, HorizontalAlignment.Left, -1, size, color);
    }

    private Tip Tip()
    {
        var near = Arrows().MinBy(arrow => Enumerable.Range(0, Parts + 1).Min(i => arrow.At(i / (float)Parts).DistanceTo(_mouse)))!;
        var isNear = Enumerable.Range(0, Parts + 1).Min(i => near.At(i / (float)Parts).DistanceTo(_mouse)) <= Reach;
        return new(isNear ? _texts![$"ring.{near.Key}", _name(near.Coins)] : _texts!["budget.title"], _texts["ring.help"]);
    }

    /// <summary>One way of the coins. It bends away from the middle, and the tax goes straight.</summary>
    private sealed record Arrow(string Key, Vector2 From, Vector2 To, int Coins)
    {
        private Vector2 Bend => Key == "tax" ? (From + To) / 2 : new((From.X + To.X) / 2, Mathf.Lerp((From.Y + To.Y) / 2, From.Y == High / 2 ? To.Y : From.Y, 0.55f));

        public Vector2 Number => At(0.5f) + (Key == "tax" ? new(0, -9) : new Vector2(0, Bend.Y < High / 2 ? -11 : 21));

        public Vector2 At(float share) => From.Lerp(Bend, share).Lerp(Bend.Lerp(To, share), share);
    }
}

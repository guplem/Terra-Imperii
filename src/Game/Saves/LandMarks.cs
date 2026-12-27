using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Cities;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>
/// The mark of the player on the large map of a new game, and the numbers of the places for the neighbors.
/// <see cref="MapMarks"/> knows what is a secret, so nothing here asks where a neighbor lives.
/// </summary>
internal sealed partial class LandMarks : Control
{
    // The name of the city of the player.
    private const int Letters = 21;
    private const int Outline = 4;

    // The pixels of a mark, for a large screen, and its side on the page.
    private const int MarkPixels = 192;
    private const float MarkSide = 44;

    // The flag on the mark: the top of its pole over the foot, and its cloth. It is a little larger than the drawn one.
    private const float PoleTop = 35;
    private static readonly Vector2 Cloth = new((float)PlaceNumber.FlagWide, (float)PlaceNumber.FlagHigh);

    private readonly Dictionary<(Color Color, MapStyle Style), Texture2D?> _markPictures = [];
    private readonly StoneButton[] _numbers;
    private readonly Texts _texts;
    private readonly Func<LandPreview?> _land;
    private readonly Func<GameChoices> _wish;
    private MapMarks? _now;

    public LandMarks()
        : this(Shell.Language.Texts, () => null, () => GameChoices.Land(0))
    {
    }

    /// <param name="texts">The words of the player.</param>
    /// <param name="land">The land of this moment, or null until it is ready.</param>
    /// <param name="wish">The choices of this moment.</param>
    public LandMarks(Texts texts, Func<LandPreview?> land, Func<GameChoices> wish)
    {
        (_texts, _land, _wish) = (texts, land, wish);
        Style.Quiet(this);
        Resized += Arrange;
        _numbers = [.. Enumerable.Range(1, GameChoices.MostNeighbors).Select(NumberOf)];
    }

    /// <summary>The color of the first city.</summary>
    public Color Mine
    {
        get;
        set
        {
            field = value;
            QueueRedraw();
        }
    }

    /// <summary>How the people of the first city draw a map.</summary>
    public MapStyle Hand { get; set; }

    /// <summary>The neighbor that goes to a number after a click. Its number is gold.</summary>
    public int? Mover { get; set; }

    /// <summary>What a click on a number does, in one sentence.</summary>
    public Func<int, string>? SayOfPlace { get; set; }

    /// <summary>The player clicked on the number of a place.</summary>
    public event Action<int>? PlaceChosen;

    /// <summary>The picture of the mark is ready. The mark and the numbers wait for it.</summary>
    public bool IsReady => MarkOf(Mine) is not null;

    /// <summary>Takes the choices of this moment.</summary>
    public void Arrange()
    {
        var side = Size.X;
        _now = _land() is { } land && side > 0 ? MapMarks.Of(land, _wish(), side, WidthOf(_texts["setup.people"])) : null;
        foreach (var (at, button) in _numbers.Index())
        {
            var number = _now?.Numbers.ElementAtOrDefault(at) ?? default;
            button.Visible = number.Place > 0;
            button.IsActive = number.Neighbor is not null && number.Neighbor == Mover;
            button.Position = new Vector2((float)number.X, (float)number.Y) - (button.Size / 2);
        }
        QueueRedraw();
    }

    private static double WidthOf(string name) => Math.Ceiling((double)Style.Title.GetStringSize(name, HorizontalAlignment.Left, -1, Letters).X) + (2 * Outline);

    public override void _Draw()
    {
        if (_now is not { } now)
        {
            return;
        }
        var side = Size.X;
        var paper = new Color(LandDrawing.PaperOf(Hand));
        Vector2 On(Spot spot) => new((float)(spot.East * side), (float)(spot.South * side));
        foreach (var number in now.Numbers)
        {
            var (from, to) = (On(number.Spot), new Vector2((float)number.X, (float)number.Y));
            if (from.DistanceTo(to) > PlaceNumber.Radius)
            {
                DrawWay(from, to, number.Neighbor is { } who ? new(CityFlag.Of(who).Cloth) : paper, paper);
            }
        }
        if (now.Mine.IsBeside)
        {
            // The mark comes later, so it covers the end of the line.
            DrawWay(On(now.Home), new((float)now.Mine.X, (float)(now.Mine.Mark.Top + now.Mine.Mark.Bottom) / 2), Mine, paper);
        }
        foreach (var number in now.Numbers)
        {
            DrawNumber(number, number.Neighbor is { } who ? CityFlag.Of(who) : null, paper);
        }
        if (MarkOf(Mine) is { } mark)
        {
            var (place, name) = (now.Mine, _texts["setup.people"]);
            DrawTextureRect(mark, new((float)place.X - (MarkSide / 2), (float)place.Y - (MarkSide * CityMark.FootShare), MarkSide, MarkSide), false);
            FlagSign.DrawCloth(this, new((float)place.X, (float)place.Y - PoleTop), Cloth, CityFlag.Ours(Mine.ToHtml(false)), 1.2f, Style.Ink);
            var at = new Vector2((float)place.Name.Left + Outline, (float)place.Name.Bottom - 7);
            DrawStringOutline(Style.Title, at, name, HorizontalAlignment.Left, -1, Letters, 2 * Outline, paper);
            DrawString(Style.Title, at, name, HorizontalAlignment.Left, -1, Letters, Style.Ink);
        }
    }

    // The ground below the button of a number. The figure of the flag counts too, because the color alone does not tell the
    // neighbors apart for everybody.
    private void DrawNumber(PlaceNumber number, CityFlag? flag, Color paper)
    {
        var at = new Vector2((float)number.X, (float)number.Y);
        const float radius = (float)PlaceNumber.Radius;
        if (flag is not null)
        {
            const float ring = radius + (float)PlaceNumber.Ring;
            var top = at + new Vector2((float)number.Flag.X, (float)number.Flag.Y);
            DrawLine(top, new(top.X, at.Y + (number.HasFlagBeside ? radius : 0)), Style.Ink, 2, true);
            FlagSign.DrawCloth(this, top, Cloth, flag, 1.2f, Style.Ink);
            DrawCircle(at, ring, Style.Ink, true, -1, true);
            DrawCircle(at, ring - 0.8f, new(flag.Cloth), true, -1, true);
        }
        // The one that a click moves is gold with a border, as each chosen thing.
        if (number.Neighbor is not null && number.Neighbor == Mover)
        {
            DrawCircle(at, radius + 1, Style.TerracottaDark, true, -1, true);
        }
        DrawCircle(at, radius, paper, true, -1, true);
    }

    // A dot on the true place, and a fine line from there.
    private void DrawWay(Vector2 from, Vector2 to, Color color, Color paper)
    {
        const float dot = (float)MarkPlaces.Dot;
        DrawLine(from, to, paper, 3.5f, true);
        DrawLine(from, to, Style.Ink, 1.3f, true);
        DrawCircle(from, dot + 1.5f, paper, true, -1, true);
        DrawCircle(from, dot, Style.Ink, true, -1, true);
        DrawCircle(from, dot - 1.2f, color, true, -1, true);
    }

    // Null until another thread has drawn it. The mark and the numbers wait for it.
    private Texture2D? MarkOf(Color color)
    {
        if (!_markPictures.TryGetValue((color, Hand), out var mark))
        {
            _markPictures[(color, Hand)] = null;
            _ = DrawMark(color, Hand);
        }
        return mark;
    }

    private async Task DrawMark(Color color, MapStyle style)
    {
        var image = await Closing.Work(() => LandMap.Smooth(LandMap.ImageOf(CityMark.Draw(MarkPixels, color.ToHtml(false), style))));
        if (IsInstanceValid(this) && IsInsideTree())
        {
            _markPictures[(color, style)] = LandMap.TextureOf(image);
            QueueRedraw();
        }
    }

    // The row on the card of the neighbor does the same for the keyboard.
    private StoneButton NumberOf(int place)
    {
        const float side = 2 * (float)PlaceNumber.Radius;
        var button = new StoneButton($"menu.place.{place}", $"{place}", () => PlaceChosen?.Invoke(place), Style.Lead, ButtonKind.Plain, side / 2)
        {
            Visible = false,
            IsTight = true,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new(side, side),
            Size = new(side, side),
        };
        // The tip would cover the flag that just came.
        button.Pressed += () => TipLayer.Show(null, button);
        ChoiceStrip.Explain(button, () => new(_texts[$"setup.home.{place}"], $"{SayOfPlace?.Invoke(place)}\n{_texts["setup.home.walk", _land()?.MinutesTo(place) ?? 0]}"));
        AddChild(button);
        return button;
    }
}

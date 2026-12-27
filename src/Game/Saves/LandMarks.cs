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
/// The marks of the cities on the large map of a new game, and the numbers of the places for a neighbor.
/// <see cref="MapMarks"/> knows what is a secret, so nothing here asks where a neighbor lives.
/// </summary>
internal sealed partial class LandMarks : Control
{
    // The names of the cities.
    private const int Letters = 21;
    private const int Outline = 4;

    // The pixels of a mark, for a large screen, and its side on the page.
    private const int MarkPixels = 192;
    private const float MarkSide = 44;

    // The flag on the mark: the top of its pole over the foot, and its cloth. It is a little larger than the drawn one.
    private const float PoleTop = 35;
    private static readonly Vector2 Cloth = new(18, 11);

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

    /// <summary>The neighbor that goes to a number after a click. Its own number is gold.</summary>
    public int? Mover { get; set; }

    /// <summary>What a click on a number does, in one sentence.</summary>
    public Func<int, string>? SayOfPlace { get; set; }

    /// <summary>The player clicked on the number of a place.</summary>
    public event Action<int>? PlaceChosen;

    /// <summary>The pictures of all marks are ready. The marks and the names wait for each other.</summary>
    public bool IsReady(int neighbors) => MarkOf(Mine) is not null && Enumerable.Range(0, neighbors).All(other => MarkOf(new(CityFlag.Of(other).Cloth)) is not null);

    /// <summary>Takes the choices of this moment.</summary>
    public void Arrange()
    {
        var side = Size.X;
        _now = _land() is { } land && side > 0 ? MapMarks.Of(land, _wish(), side, WidthOf, _texts["setup.people"], _texts["setup.neighbor"]) : null;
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
        var shown = now.Cities.Select(city => (City: city, Flag: city.Neighbor is { } neighbor ? CityFlag.Of(neighbor) : CityFlag.Ours(Mine.ToHtml(false)))).ToArray();
        foreach (var (city, flag) in shown.Where(item => item.City.At.IsBeside))
        {
            DrawWay(new((float)(city.Spot.East * side), (float)(city.Spot.South * side)), city.At, new(flag.Cloth), paper);
        }
        foreach (var number in now.Numbers)
        {
            DrawCircle(new((float)number.X, (float)number.Y), (float)PlaceNumber.Radius, paper, true, -1, true);
        }
        foreach (var (city, flag) in shown)
        {
            if (MarkOf(new(flag.Cloth)) is not { } mark)
            {
                continue;
            }
            var place = city.At;
            DrawTextureRect(mark, new((float)place.X - (MarkSide / 2), (float)place.Y - (MarkSide * CityMark.FootShare), MarkSide, MarkSide), false);
            // The figure of the flag too, because the color alone does not tell the neighbors apart for everybody.
            FlagSign.DrawCloth(this, new((float)place.X, (float)place.Y - PoleTop), Cloth, flag, 1.2f, Style.Ink);
            var at = new Vector2((float)place.Name.Left + Outline, (float)place.Name.Bottom - 7);
            DrawStringOutline(Style.Title, at, city.Name, HorizontalAlignment.Left, -1, Letters, 2 * Outline, paper);
            DrawString(Style.Title, at, city.Name, HorizontalAlignment.Left, -1, Letters, Style.Ink);
        }
    }

    // A dot on the true place, and a fine line from there to the mark.
    private void DrawWay(Vector2 from, MarkPlace place, Color color, Color paper)
    {
        // The mark comes later, so it covers the end of the line.
        var to = new Vector2((float)place.X, (float)(place.Mark.Top + place.Mark.Bottom) / 2);
        var dot = (float)MarkPlaces.Dot;
        DrawLine(from, to, paper, 3.5f, true);
        DrawLine(from, to, Style.Ink, 1.3f, true);
        DrawCircle(from, dot + 1.5f, paper, true, -1, true);
        DrawCircle(from, dot, Style.Ink, true, -1, true);
        DrawCircle(from, dot - 1.2f, color, true, -1, true);
    }

    // Null until another thread has drawn it. The marks and the names wait for each other.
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

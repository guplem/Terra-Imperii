using Godot;
using Terra.Game.Curtains;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Cities;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>The large map on the page of a new game: the land drawn on papyrus, and a mark where each city starts.</summary>
internal sealed partial class LandMap : PanelContainer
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

    // A player who types a number does not want a land for each digit.
    private const double Patience = 0.3;

    // How much of a change happens in a second.
    private const float Speed = 4;
    private const float Pale = 0.35f;

    // Null is a land that failed, or a sheet that nobody made.
    private readonly Dictionary<Key, LandPreview?> _lands = [];
    private readonly Dictionary<(Key Land, MapStyle Style), Sheets?> _sheets = [];
    private readonly Dictionary<(Color Color, MapStyle Style), Texture2D?> _markPictures = [];
    private readonly TextureRect _before = Sheet();
    private readonly TextureRect _picture = Sheet();
    private readonly ShaderMaterial _coverBefore = Cover();
    private readonly ShaderMaterial _cover = Cover();
    private readonly RegionView _region;
    private readonly Control _marks;
    private readonly StoneButton[] _numbers;
    private readonly Texts _texts;
    private readonly Func<GameChoices> _wish;
    private (Key Land, MapStyle Style)? _shown;
    private Key _wanted;
    private double _waited = Patience;
    private bool _isPainting;
    private bool _isOpening;
    private MapMarks? _now;

    public LandMap()
        : this(0, Shell.Language.Texts, () => GameChoices.Land(0))
    {
    }

    /// <param name="side">The length of each side.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="wish">The choices of this moment.</param>
    public LandMap(float side, Texts texts, Func<GameChoices> wish)
    {
        (_texts, _wish) = (texts, wish);
        CustomMinimumSize = new(side, side);

        // The sheet has its own worn edge and its shadow, so it needs no frame.
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        _marks = Style.Quiet(new Control());
        _marks.Draw += DrawMarks;
        _marks.Resized += Arrange;
        _numbers = [.. Enumerable.Range(1, GameChoices.MostNeighbors).Select(NumberOf)];
        _region = new(texts);
        (_before.Material, _picture.Material) = (_coverBefore, _cover);
        AddChild(_before);
        AddChild(_picture);
        AddChild(_region);
        AddChild(_marks);
    }

    /// <summary>The place that the player sees clearly. Null while the sheet changes.</summary>
    public string? Drawn => _before.Texture is null && _picture.Modulate.A >= 1 ? _shown?.Land.Place : null;

    /// <summary>A land is ready.</summary>
    public event Action? Finished;

    /// <summary>The small picture of a new land for its card, in the style of this moment. It is null for a land that failed.</summary>
    /// <returns>False while nobody knows it yet.</returns>
    public bool TryCardOf(GameChoices wish, out Texture2D? card)
    {
        var isKnown = _sheets.TryGetValue((KeyOf(wish), Hand), out var sheets);
        card = sheets?.Small;
        return isKnown;
    }

    /// <summary>Another land that gets its picture when nothing else waits. Its card in the list shows it.</summary>
    public Func<GameChoices>? Later { get; init; }

    /// <summary>The color of the first city.</summary>
    public Color Mine
    {
        get;
        set
        {
            field = value;
            _marks.QueueRedraw();
        }
    }

    /// <summary>How the people of the first city draw a map.</summary>
    public MapStyle Hand { get; set; }

    /// <summary>How many other cities the land of this moment has room for, or null until the land is ready.</summary>
    public int? Room => Now?.Neighbors.Count;

    /// <summary>The number of the place where the map shows each neighbor. It is null for a secret one.</summary>
    public IReadOnlyList<int?> Seen => Now?.SeenOf(_wish().Neighbors) ?? [];

    /// <summary>For a robot: the number that the player chose for each neighbor, or 0.</summary>
    public IEnumerable<int> Chosen => _wish().Neighbors.Select(neighbor => neighbor.Place);

    /// <summary>The neighbor that goes to a number after a click. Its own number is gold.</summary>
    public int? Mover { get; set; }

    /// <summary>What a click on a number does, in one sentence.</summary>
    public Func<int, string>? SayOfPlace { get; init; }

    /// <summary>The player clicked on the number of a place.</summary>
    public event Action<int>? PlaceChosen;

    /// <summary>The facts of the land of this moment. None until the land is ready.</summary>
    public IReadOnlyList<LandFact> Facts => Now?.Facts ?? [];

    private LandPreview? Now => _lands.GetValueOrDefault(KeyOf(_wish()));

    public override void _Process(double delta)
    {
        var wish = _wish();
        var key = KeyOf(wish);
        (_wanted, _waited) = key == _wanted ? (key, _waited + delta) : (key, _shown is null || wish.Place.Length > 0 ? Patience : 0);
        var isKnown = _sheets.TryGetValue((key, Hand), out var sheets);
        if (sheets is not null)
        {
            Show((key, Hand), sheets.Large);
        }

        // The old sheet is pale while the new one is not ready, and it goes away when the new one failed. A change that began
        // goes to its end first, because the next one waits for it.
        var step = (float)delta * Speed;
        var clear = _before.Texture is not null || _shown == (key, Hand) ? 1 : isKnown && sheets is null ? 0 : Pale;
        _picture.Modulate = new(1, 1, 1, Mathf.MoveToward(_picture.Modulate.A, clear, step));
        if (_picture.Modulate.A >= 1)
        {
            _before.Texture = null;
        }
        var hasMarks = _shown?.Land == key && (sheets is not null || !isKnown) && _lands.GetValueOrDefault(key) is not null && MarkOf(Mine) is not null && Enumerable.Range(0, wish.Neighbors.Count).All(other => MarkOf(new(CityFlag.Of(other).Cloth)) is not null);
        _marks.Modulate = new(1, 1, 1, hasMarks ? Mathf.MoveToward(_marks.Modulate.A, 1, step) : 0);

        // Nobody can click on a number that is not in sight.
        _marks.Visible = _marks.Modulate.A > 0;

        _region.Follow(wish.Place.Length > 0 ? _shown?.Land.Place ?? "" : "", _shown?.Style ?? Hand, step);

        var isReady = IsReady(wish);
        if (!_isPainting && !isReady && _waited >= Patience)
        {
            _ = Paint(wish, Hand);
        }
        else if (!_isPainting && isReady && Later?.Invoke() is { } later && !IsReady(later))
        {
            _ = Paint(later, Hand);
        }
        if (!_isOpening && RealPlaces.Names.OrderByDescending(name => name == wish.Place).FirstOrDefault(name => !_sheets.ContainsKey((new(name, 0), Hand))) is { } place)
        {
            _ = Open(place, Hand);
        }
    }

    /// <summary>A neighbor came, went or moved, or the player chose another view.</summary>
    public void Refresh()
    {
        Arrange();
        CoverUnknown();
    }

    /// <summary>The material of a sheet that can have empty paper.</summary>
    public static ShaderMaterial Cover()
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Saves/unknown_land.gdshader") };
        material.SetShaderParameter("rim", (float)LandDrawing.Rim);
        return material;
    }

    // On a map to explore, the player knows only the land around the first huts. All land stays covered until that place
    // is ready.
    private void CoverUnknown()
    {
        var land = _shown is { } shown ? _lands.GetValueOrDefault(shown.Land) : null;
        CoverUnknown(_cover, KnownPaper.Of(_wish().Vision, land?.Mine), _shown?.Style ?? Hand);
    }

    /// <summary>Lays empty paper over the land that the player may not see.</summary>
    public static void CoverUnknown(ShaderMaterial cover, KnownPaper known, MapStyle style)
    {
        cover.SetShaderParameter("paper", new Color(LandDrawing.PaperOf(style)));
        cover.SetShaderParameter("known", new Vector3((float)known.Middle.East, (float)known.Middle.South, (float)known.Radius));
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
        ChoiceStrip.Explain(button, () => new(_texts[$"setup.home.{place}"], $"{SayOfPlace?.Invoke(place)}\n{_texts["setup.home.walk", Now?.MinutesTo(place) ?? 0]}"));
        _marks.AddChild(button);
        return button;
    }

    // The new sheet comes over the old one. A quick player waits for the end of the last change, so nothing jumps.
    private void Show((Key Land, MapStyle Style) key, Texture2D texture)
    {
        if (_shown == key || _before.Texture is not null)
        {
            return;
        }
        if (_picture.Texture is not null)
        {
            (_before.Texture, _before.Modulate) = (_picture.Texture, _picture.Modulate);
            foreach (var part in (StringName[])["paper", "known"])
            {
                _coverBefore.SetShaderParameter(part, _cover.GetShaderParameter(part));
            }
        }
        // The marks stay when only the style is another one.
        _marks.Modulate = _shown?.Land == key.Land ? _marks.Modulate : Colors.Transparent;
        (_picture.Texture, _picture.Modulate, _shown) = (texture, Colors.Transparent, key);
        LandSheet.Keep(key.Land.Place, key.Land.Number, key.Land.Scale, key.Style, texture);
        CoverUnknown();
        Arrange();
    }

    // A real place has its sheets in the game already, so only its cities wait for the land.
    private bool IsReady(GameChoices wish) => _lands.ContainsKey(KeyOf(wish)) && (wish.Place.Length > 0 || _sheets.ContainsKey((KeyOf(wish), Hand)));

    // To open a sheet takes longer than a frame, so another thread does it.
    private async Task Open(string place, MapStyle style)
    {
        _isOpening = true;
        try
        {
            var image = await Closing.Work(() => Opened(RealPlaces.MapOf(place, style)));
            if (IsInstanceValid(this) && IsInsideTree())
            {
                _sheets[(new(place, 0), style)] = TextureOf(image) is { } large ? new(large, null) : null;
            }
        }
        finally
        {
            _isOpening = false;
        }
    }

    // The land needs about a second, and each style of it a part of one. Another thread does both.
    private async Task Paint(GameChoices wish, MapStyle style)
    {
        _isPainting = true;
        var key = KeyOf(wish);
        var land = _lands.GetValueOrDefault(key);
        Sheets? sheets = null;
        try
        {
            land ??= await Closing.Work(() => LandPreview.Of(wish));
            if (wish.Place.Length == 0)
            {
                var (large, small) = await Closing.Work(() => (Smooth(ImageOf(land.Drawing.Large(style))), Smooth(ImageOf(land.Drawing.Small(style)))));
                sheets = new(ImageTexture.CreateFromImage(large), ImageTexture.CreateFromImage(small));
            }
        }
        catch (Exception error)
        {
            // The page stays without the picture, and the player can still start.
            GD.PushWarning($"The land {key} was not drawn: {error}");
        }
        _isPainting = false;
        if (IsInstanceValid(this) && IsInsideTree())
        {
            Keep(key, land, style, sheets);
            Finished?.Invoke();
        }
    }

    private void Keep(Key key, LandPreview? land, MapStyle style, Sheets? sheets)
    {
        if (key.Place.Length == 0)
        {
            // Each number is another land, so only the last one stays in the memory, and the one that the player wants now.
            var wanted = KeyOf(_wish());
            foreach (var old in _lands.Keys.Where(old => old.Place.Length == 0 && old != key && old != wanted).ToArray())
            {
                _lands.Remove(old);
                Enum.GetValues<MapStyle>().ToList().ForEach(each => _sheets.Remove((old, each)));
            }
            _sheets[(key, style)] = sheets;
        }
        _lands[key] = land;
        Arrange();
    }

    // The marks of the cities and the numbers of the places. MapMarks knows what is a secret.
    private void Arrange()
    {
        var side = _marks.Size.X;
        _now = Now is { } land && side > 0 ? MapMarks.Of(land, _wish(), side, WidthOf, _texts["setup.people"], _texts["setup.neighbor"]) : null;
        foreach (var (at, button) in _numbers.Index())
        {
            var number = _now?.Numbers.ElementAtOrDefault(at) ?? default;
            button.Visible = number.Place > 0;
            button.IsActive = number.Neighbor is not null && number.Neighbor == Mover;
            button.Position = new Vector2((float)number.X, (float)number.Y) - (button.Size / 2);
        }
        _marks.QueueRedraw();
    }

    private static double WidthOf(string name) => Math.Ceiling((double)Style.Title.GetStringSize(name, HorizontalAlignment.Left, -1, Letters).X) + (2 * Outline);

    private void DrawMarks()
    {
        if (_now is not { } now)
        {
            return;
        }
        var side = _marks.Size.X;
        var paper = new Color(LandDrawing.PaperOf(Hand));
        var shown = now.Cities.Select(city => (City: city, Flag: city.Neighbor is { } neighbor ? CityFlag.Of(neighbor) : CityFlag.Ours(Mine.ToHtml(false)))).ToArray();
        foreach (var (city, flag) in shown.Where(item => item.City.At.IsBeside))
        {
            DrawWay(new((float)(city.Spot.East * side), (float)(city.Spot.South * side)), city.At, new(flag.Cloth), paper);
        }
        foreach (var number in now.Numbers)
        {
            _marks.DrawCircle(new((float)number.X, (float)number.Y), (float)PlaceNumber.Radius, paper, true, -1, true);
        }
        foreach (var (city, flag) in shown)
        {
            if (MarkOf(new(flag.Cloth)) is not { } mark)
            {
                continue;
            }
            var place = city.At;
            _marks.DrawTextureRect(mark, new((float)place.X - (MarkSide / 2), (float)place.Y - (MarkSide * CityMark.FootShare), MarkSide, MarkSide), false);
            // The figure of the flag too, because the color alone does not tell the neighbors apart for everybody.
            FlagSign.DrawCloth(_marks, new((float)place.X, (float)place.Y - PoleTop), Cloth, flag, 1.2f, Style.Ink);
            var at = new Vector2((float)place.Name.Left + Outline, (float)place.Name.Bottom - 7);
            _marks.DrawStringOutline(Style.Title, at, city.Name, HorizontalAlignment.Left, -1, Letters, 2 * Outline, paper);
            _marks.DrawString(Style.Title, at, city.Name, HorizontalAlignment.Left, -1, Letters, Style.Ink);
        }
    }

    // A dot on the true place, and a fine line from there to the mark.
    private void DrawWay(Vector2 from, MarkPlace place, Color color, Color paper)
    {
        // The mark comes later, so it covers the end of the line.
        var to = new Vector2((float)place.X, (float)(place.Mark.Top + place.Mark.Bottom) / 2);
        var dot = (float)MarkPlaces.Dot;
        _marks.DrawLine(from, to, paper, 3.5f, true);
        _marks.DrawLine(from, to, Style.Ink, 1.3f, true);
        _marks.DrawCircle(from, dot + 1.5f, paper, true, -1, true);
        _marks.DrawCircle(from, dot, Style.Ink, true, -1, true);
        _marks.DrawCircle(from, dot - 1.2f, color, true, -1, true);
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
        var image = await Closing.Work(() => Smooth(ImageOf(CityMark.Draw(MarkPixels, color.ToHtml(false), style))));
        if (IsInstanceValid(this) && IsInsideTree())
        {
            _markPictures[(color, style)] = TextureOf(image);
            _marks.QueueRedraw();
        }
    }

    /// <summary>The picture of a WebP file with its smaller copies, or null for no file.</summary>
    public static Image? Opened(byte[] file)
    {
        var image = new Image();
        return file.Length > 0 && image.LoadWebpFromBuffer(file) == Error.Ok ? Smooth(image) : null;
    }

    public static ImageTexture? TextureOf(Image? image) => image is null ? null : ImageTexture.CreateFromImage(image);

    /// <summary>The picture of a drawn sheet.</summary>
    public static Image ImageOf(byte[] pixels) =>
        (int)Math.Sqrt(pixels.Length / 4) is var side ? Image.CreateFromData(side, side, false, Image.Format.Rgba8, pixels) : new();

    // Without the smaller copies, a coast shows steps on a small screen.
    private static Image Smooth(Image image)
    {
        image.GenerateMipmaps();
        return image;
    }

    private static TextureRect Sheet() => Style.Quiet(new TextureRect
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
    });

    private static Key KeyOf(GameChoices choices) => new(choices.Place, choices.Number, choices.Scale);

    private readonly record struct Key(string Place, ulong Number, LandScale Scale = LandScale.Small);

    // A real place has the small one in the game.
    private sealed record Sheets(Texture2D Large, Texture2D? Small);
}

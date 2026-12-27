using Godot;
using Terra.Game.Curtains;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>The large map on the page of a new game: the land drawn on papyrus, and a mark where each city starts.</summary>
internal sealed partial class LandMap : PanelContainer
{
    // A player who types a number does not want a land for each digit.
    private const double Patience = 0.3;

    // How much of a change happens in a second.
    private const float Speed = 4;
    private const float Pale = 0.35f;

    // Null is a land that failed, or a sheet that nobody made.
    private readonly Dictionary<Key, LandPreview?> _lands = [];
    private readonly Dictionary<(Key Land, MapStyle Style), Sheets?> _sheets = [];
    private readonly TextureRect _before = Sheet();
    private readonly TextureRect _picture = Sheet();
    private readonly ShaderMaterial _coverBefore = Cover();
    private readonly ShaderMaterial _cover = Cover();
    private readonly RegionView _region;
    private readonly Func<GameChoices> _wish;
    private (Key Land, MapStyle Style)? _shown;
    private Key _wanted;
    private double _waited = Patience;
    private bool _isPainting;
    private bool _isOpening;

    public LandMap()
        : this(0, Shell.Language.Texts, () => GameChoices.Land(0))
    {
    }

    /// <param name="side">The length of each side.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="wish">The choices of this moment.</param>
    public LandMap(float side, Texts texts, Func<GameChoices> wish)
    {
        _wish = wish;
        CustomMinimumSize = new(side, side);

        // The sheet has its own worn edge and its shadow, so it needs no frame.
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        Marks = new(texts, () => Now, wish);
        _region = new(texts);
        (_before.Material, _picture.Material) = (_coverBefore, _cover);
        AddChild(_before);
        AddChild(_picture);
        AddChild(_region);
        AddChild(Marks);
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

    /// <summary>How the people of the first city draw a map.</summary>
    public MapStyle Hand
    {
        get => Marks.Hand;
        set => Marks.Hand = value;
    }

    /// <summary>How many other cities the land of this moment has room for, or null until the land is ready.</summary>
    public int? Room => Now?.Neighbors.Count;

    /// <summary>The number of the place where the map shows each neighbor. It is null for a secret one.</summary>
    public IReadOnlyList<int?> Seen => Now?.SeenOf(_wish().Neighbors) ?? [];

    /// <summary>For a robot: the number that the player chose for each neighbor, or 0.</summary>
    public IEnumerable<int> Chosen => _wish().Neighbors.Select(neighbor => neighbor.Place);

    /// <summary>The marks of the cities and the numbers of the places.</summary>
    public LandMarks Marks { get; }

    /// <summary>The facts of the land of this moment. None until the land is ready.</summary>
    public IReadOnlyList<LandFact> Facts => Now?.Facts ?? [];

    /// <summary>The land of this moment, or null until it is ready.</summary>
    public LandPreview? Now => _lands.GetValueOrDefault(KeyOf(_wish()));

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
        var hasMarks = _shown?.Land == key && (sheets is not null || !isKnown) && _lands.GetValueOrDefault(key) is not null && Marks.IsReady;
        Marks.Modulate = new(1, 1, 1, hasMarks ? Mathf.MoveToward(Marks.Modulate.A, 1, step) : 0);

        // Nobody can click on a number that is not in sight.
        Marks.Visible = Marks.Modulate.A > 0;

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
        Marks.Arrange();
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
        Marks.Modulate = _shown?.Land == key.Land ? Marks.Modulate : Colors.Transparent;
        (_picture.Texture, _picture.Modulate, _shown) = (texture, Colors.Transparent, key);
        LandSheet.Keep(key.Land.Place, key.Land.Number, key.Land.Scale, key.Style, texture);
        CoverUnknown();
        Marks.Arrange();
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
        Marks.Arrange();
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
    public static Image Smooth(Image image)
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

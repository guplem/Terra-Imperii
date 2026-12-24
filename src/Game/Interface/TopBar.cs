using Godot;
using Terra.Game.Goods;
using Terra.Game.Net;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.History;
using Terra.Play.Keys;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Game.Interface;

/// <summary>The bar at the top: the goods, the date with the speed, the people, and the health of the city.
/// With large letters, the last plates go to a second row.</summary>
internal sealed partial class TopBar : HFlowContainer
{
    private const float Edge = 6;
    private const float LeastShare = 0.9f;
    private const float WideSides = 13;
    private const float NarrowSides = 9;

    // Each plate has one line in its middle, with letters and signs of the same height. A thin mark can hang below it.
    private const float High = 48;
    private const float SignSide = 22;
    private const float PictureSide = 26;
    private const float ButtonSide = 30;
    private PlayerSigns? _players;
    private readonly PlayState _play;
    private readonly Dictionary<Good, Label> _goods = [];
    private readonly Dictionary<Good, int> _before = [];
    private readonly Dictionary<Good, Control> _late = [];
    private readonly Label _date = Style.Text("", Style.Name, Style.Ink, true);
    private readonly SeasonBar _season = new();
    private readonly Label _people = Style.Text("", Style.Lead);
    private readonly GrowthSigns _growth = new();
    private readonly Label _free = Style.Text("", Style.Lead);
    private readonly Label _idle = Style.Text("", Style.Lead);
    private readonly List<SlotButton> _speeds = [];
    private readonly Label _food = Style.Text("", Style.Lead);
    private readonly Label _fuel = Style.Text("", Style.Lead);
    private readonly Glyph _foodSign = new(Sign.Food, SignSide);
    private readonly Glyph _fuelSign = new(Sign.Warmth, SignSide);
    private readonly Glyph _face = new(Sign.Happy, SignSide);
    private readonly Label _neighborName = Style.Text("", Style.Lead);
    private readonly Glyph _neighborFace = new(Sign.Calm, SignSide);
    private MarblePlate? _neighborPlate;
    private SlotButton? _neighbor;
    private SlotButton? _life;
    private CityState _state = new(0, Level.Good, 0, Level.Good, 0, Level.Good, 0, 0, Level.Good);
    private Holding[] _count = [];
    private bool _isNarrow;

    public TopBar(PlayState play, IconStudio studio)
    {
        _play = play;
        Style.Quiet(this);
        AddThemeConstantOverride("h_separation", 8);
        AddThemeConstantOverride("v_separation", 6);
        Alignment = AlignmentMode.Center;
        AddChild(GoodsPlate(studio));
        AddChild(TimePlate());
        AddChild(PeoplePlate());
        AddChild(HealthPlate());
        AddChild(_neighborPlate = NeighborPlate());
        PlaceEnds();
    }

    // The first and the last thing of a plate must not touch its frame.
    private void PlaceEnds()
    {
        foreach (var plate in GetChildren().OfType<MarblePlate>())
        {
            plate.Sides = _isNarrow ? NarrowSides : WideSides;
        }
    }

    /// <summary>Where the free part of the screen begins, in the middle.</summary>
    public static float End { get; private set; }

    private Texts Texts => _play.Texts;

    public void Refresh()
    {
        var world = _play.World;
        _count = CityGoods.Count(world);
        foreach (var (good, label) in _goods)
        {
            var now = _count[(int)good].Total;
            label.Text = $"{now}";
            if (_before.TryGetValue(good, out var before) && before != now)
            {
                Blink(label, now > before);
            }
            _before[good] = now;

            // They stay when the last one is gone, so that the bar does not jump.
            _late.GetValueOrDefault(good)?.SetVisible(_late[good].Visible || now > 0);
        }
        _date.Text = CityWords.Date(Texts, world.Now);
        _season.Share = CityWords.SeasonShare(world.Now);
        _state = CityState.Of(world);
        _people.Text = $"{_state.People}/{_state.Beds}";
        Paint(_people, _state.Homes);
        _growth.Show(Growth.Families(world));
        Show(_food, _foodSign, _state.FoodDays, _state.Food);
        Show(_fuel, _fuelSign, _state.FuelDays, _state.Fuel);
        (_face.Sign, _face.Color) = (Style.FaceOf(_state.Face), Style.Of(_state.Face));
        _free.Text = $"{CityWords.Free(world).Count}";
        _idle.Text = $"{CityWords.Idle(world).Count}";
        ShowNeighbor();
        _life!.IsActive = _play.IsLifeOpen;
        _speeds[0].IsActive = _play.Clock.IsPaused;
        for (var i = 0; i < GameClock.Speeds.Count; i++)
        {
            _speeds[i + 1].IsActive = !_play.Clock.IsPaused && _play.Clock.Speed == GameClock.Speeds[i];
        }
    }

    /// <summary>
    /// Puts the bar in the middle. On a narrow screen, the name of the neighbor goes away and the plates come closer.
    /// Then the long names of the players lose their end. If that is not enough, the bar gets a little smaller. Large
    /// letters must stay large, so then there are two rows.
    /// </summary>
    public void FitIn(float width)
    {
        var room = width - (2 * Edge);
        Narrow(false);
        _players?.Lengthen();
        if (OneRow() > room)
        {
            Narrow(true);
        }
        if (OneRow() > room)
        {
            _players?.Shorten(OneRow() - room);
        }
        var share = Mathf.Min(1, room / OneRow());
        if (share < LeastShare)
        {
            Narrow(false);
            _players?.Lengthen();
            share = 1;
        }
        Scale = Vector2.One * share;
        (Position, Size) = (new(Edge, 8), new(room / share, 0));
        End = Position.Y + (Size.Y * share);
    }

    private float OneRow()
    {
        float[] plates = [.. GetChildren().OfType<Control>().Where(plate => plate.Visible).Select(plate => plate.GetCombinedMinimumSize().X)];

        // Half a unit more, because a row that has exactly its room can break.
        return plates.Sum() + ((plates.Length - 1) * GetThemeConstant("h_separation")) + 0.5f;
    }

    private void Narrow(bool isNarrow)
    {
        if (isNarrow == _isNarrow)
        {
            return;
        }
        _isNarrow = isNarrow;
        _neighborName.Visible = !isNarrow;
        AddThemeConstantOverride("h_separation", isNarrow ? 3 : 8);
        PlaceEnds();
    }

    private MarblePlate GoodsPlate(IconStudio studio)
    {
        var plate = new MarblePlate(0) { CustomMinimumSize = new(0, High) };
        var row = Style.Row(9);
        // The arms get their place with the screen of combat. Until then, no city has any.
        foreach (var good in GoodKinds.All.Where(good => !GoodKinds.IsArm(good) && Culture.PeopleOf(_play.World).Uses(good)))
        {
            var amount = Style.Text("0", Style.Lead);
            amount.CustomMinimumSize = new(24, 0);
            _goods[good] = amount;
            var part = TipLayer.For(Style.Row(3, Picture(studio.Of(good), PictureSide), amount), () => GoodTip(good));
            if (GoodLooks.Of(good, Culture.Of(_play.World)).IsLate)
            {
                part.Visible = false;
                _late[good] = part;
            }
            row.AddChild(part);
        }
        plate.AddChild(row);
        return plate;
    }

    private Tip GoodTip(Good good)
    {
        var at = _count[(int)good];
        return new(Capital(Texts[$"good.{good}"]), Texts["goods.where", at.Stored, at.Workshops, at.OnTheGround, at.InHands]);
    }

    private MarblePlate TimePlate()
    {
        var plate = new MarblePlate(0) { CustomMinimumSize = new(0, High) };
        _date.CustomMinimumSize = new(142, 0);
        _date.HorizontalAlignment = HorizontalAlignment.Center;

        // The longest season in Spanish needs air too, on both sides.
        _date.AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginLeft = 5, ContentMarginRight = 5 });
        List<Control> speeds = [];
        void Add(Sign sign, Action press, Func<Tip> tip)
        {
            var button = new SlotButton(ButtonSide, "", press, sign: sign) { IsBare = true, Tip = tip };
            _speeds.Add(button);
            speeds.Add(button);
        }
        Add(Sign.Pause, _play.TogglePause, () => new(Texts["speed.pause"], Texts["paused"], Key: Texts.KeyOf(KeyActions.Pause)));
        foreach (var (speed, sign) in GameClock.Speeds.Zip((Sign[])[Sign.Slow, Sign.Middle, Sign.Fast]))
        {
            Add(sign, () => _play.SetSpeed(speed), () => new(Texts[$"speed.{speed}"], Texts["speed.help"]));
        }
        var strip = new SlotStrip(speeds);
        var row = Style.Row(Style.Near, _date, strip);
        if (_play.Party is { } party)
        {
            // Nobody changes the time of a shared city, so the players have the place of its buttons.
            strip.Visible = false;
            row.AddChild(_players = new PlayerSigns(party, Texts));
        }
        plate.AddChild(row);
        plate.AddChild(Hanging(_season, 11));
        return plate;
    }

    private MarblePlate PeoplePlate()
    {
        var plate = new MarblePlate(0) { CustomMinimumSize = new(0, High) };
        var row = Style.Row(12);
        row.AddChild(TipLayer.For(Style.Row(3, new Glyph(Sign.Person, SignSide, Style.TerracottaDark), _people), () =>
        {
            var world = _play.World;
            var adults = world.Ours<Citizen>().Count(item => Body.IsAdult(item.Component, world.Now) && !world.Has<Leaving>(item.Entity));
            return new(Texts["top.beds", _state.People, _state.Beds], GrowthWords.Inhabitants(Texts, adults, _state.People - adults), Texts["life.open"]) { Conditions = GrowthTip() };
        }));
        Opens(row.GetChild<Control>(0), LifePage.People).Name = "People";
        row.AddChild(TipLayer.For(Style.Row(3, new Glyph(Sign.Free, SignSide, Style.TerracottaDark), _free), () => new(Texts["free"], Texts["free.help"])));
        var idle = new SlotButton(ButtonSide, "", _play.NextIdle, sign: Sign.Idle)
        {
            Tip = () => CityWords.Idle(_play.World).Count is var count and > 0
                ? new(Texts["idle", count], Texts["idle.help"], Key: Texts.KeyOf(KeyActions.NextIdle))
                : new(Texts["idle.none"], Key: Texts.KeyOf(KeyActions.NextIdle)),
        };
        idle.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(Style.Row(4, idle, _idle));
        plate.AddChild(row);
        plate.AddChild(Hanging(_growth, 17));
        return plate;
    }

    // A thin mark in the free room below the line, so it moves nothing.
    private static MarginContainer Hanging(Control mark, int left)
    {
        var place = Style.Quiet(new MarginContainer { SizeFlagsVertical = SizeFlags.ShrinkEnd, SizeFlagsHorizontal = SizeFlags.ShrinkBegin });
        place.AddThemeConstantOverride("margin_left", left);
        place.AddThemeConstantOverride("margin_bottom", 3);
        place.AddChild(mark);
        return place;
    }

    private TipList GrowthTip()
    {
        var families = GrowthWords.Families(_play.World, Texts);
        static TipLine Line(GrowthLine line) => new(line.Text, line is { IsMet: false, Help: null } ? null : line.IsMet);
        return new([
            new(Texts["growth.title.family"], IsTitle: true), .. families.Select(Line), .. GrowthWords.Outlook(_play.World, Texts, families) is { } next ? (TipLine[])[new(next)] : [],
            new(Texts["growth.title.birth"], IsTitle: true), .. GrowthWords.Births(_play.World, Texts).Select(Line),
        ]);
    }

    // Three signs that tell the state of the city by their color.
    private MarblePlate HealthPlate()
    {
        var plate = new MarblePlate(0) { CustomMinimumSize = new(0, High) };
        _life = new SlotButton(ButtonSide, "", _play.ToggleLife, sign: Sign.Chart) { Name = "Life", Tip = () => new(Texts["life.title"], Texts["life.help"], Key: Texts.KeyOf(KeyActions.Life)) };
        _life.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        plate.AddChild(Style.Row(
            11,
            Opens(TipLayer.For(Style.Row(3, _foodSign, _food), () => new(Texts["top.food", CityWords.Days(Texts, _state.FoodDays)], Texts["top.food.help"], Texts["life.open"])), LifePage.Food),
            Opens(TipLayer.For(Style.Row(3, _fuelSign, _fuel), () => new(Texts["top.fuel", CityWords.Days(Texts, _state.FuelDays)], Texts["top.fuel.help", Pantry.LogsPerWinterDay], Texts["life.open"])), LifePage.Food),
            Opens(TipLayer.For(Style.Row(0, _face), () => new(Texts["top.mood", MoodWords.Name(Texts, _state.Mood)], Texts[_state.Face == Level.Bad ? "top.mood.danger" : "top.mood.help"], Texts["life.open"])), LifePage.Mood),
            _life));
        return plate;
    }

    // The numbers of this moment are the way to their past.
    private Control Opens(Control sign, LifePage page)
    {
        sign.MouseDefaultCursorShape = CursorShape.PointingHand;
        sign.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
            {
                // The page has the same words, so the tip would only cover it.
                TipLayer.Show(null, sign);
                _play.OpenLife(page);
            }
        };
        return sign;
    }

    // The sign is the pennant of their houses, so the player knows whom it means.
    private MarblePlate NeighborPlate()
    {
        var plate = new MarblePlate(0) { CustomMinimumSize = new(0, High) };
        _neighbor = new SlotButton(ButtonSide, "", _play.ToggleRelation, sign: Sign.Pennant) { Name = "Neighbors", Tip = NeighborTip };
        _neighbor.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        plate.AddChild(Style.Row(5, _neighbor, TipLayer.For(Style.Row(5, _neighborName, _neighborFace), NeighborTip)));
        return plate;
    }

    private Tip NeighborTip() => _play.Neighbor is { } city
        ? new(NeighborNews.Name(_play.Whole, Texts, city), NeighborNews.Summary(_play.Whole, Texts, city), Texts["page.help"], Key: Texts.KeyOf(KeyActions.Neighbors))
        : new("");

    // Null before the first look, so an opened game has no old news.
    private bool? _isFound;

    private void ShowNeighbor()
    {
        _neighborPlate!.Visible = _play.Neighbor is not null;
        if (_play.Neighbor is not { } city)
        {
            return;
        }
        var level = RelationWords.LevelOf(_play.Whole, city);
        _neighborName.Text = NeighborNews.Name(_play.Whole, Texts, city);
        var isFound = NeighborNews.Place(_play.Whole, city) is not null;
        if (isFound && _isFound == false)
        {
            _play.Say(Texts["said.found", NeighborNews.Name(_play.Whole, Texts, city)]);
        }
        _isFound = isFound;
        _neighborFace.Visible = NeighborNews.IsMet(_play.Whole, city);
        (_neighborFace.Sign, _neighborFace.Color) = (Style.FaceOf(level), Style.Of(level));
        _neighbor!.IsActive = _play.IsRelationOpen;
    }

    private void Show(Label label, Glyph sign, int days, Level level)
    {
        label.Text = Texts["top.days", CityWords.Days(Texts, days)];
        Paint(label, level);
        sign.Color = Style.Of(level);
    }

    // Only a problem has a color. Else the numbers would shout all the time.
    private static void Paint(Label label, Level level) =>
        label.AddThemeColorOverride("font_color", level == Level.Good ? Style.Ink : Style.Of(level));

    /// <summary>A picture that keeps its shape at a small size.</summary>
    public static TextureRect Picture(Texture2D texture, float size) => Style.Quiet(new TextureRect
    {
        Texture = texture,
        CustomMinimumSize = new(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
    });

    public static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static void Blink(Label label, bool isMore)
    {
        label.AddThemeColorOverride("font_color", isMore ? Style.Good : Style.Terracotta);
        var tween = label.CreateTween();
        tween.TweenInterval(0.7);
        tween.TweenCallback(Callable.From(() => label.AddThemeColorOverride("font_color", Style.Ink)));
    }
}

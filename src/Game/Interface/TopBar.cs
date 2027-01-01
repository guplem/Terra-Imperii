using Godot;
using Terra.Game.Goods;
using Terra.Game.Net;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Play.History;
using Terra.Play.Keys;
using Terra.Play.Time;
using Terra.Play.Orders;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Game.Interface;

/// <summary>The bar at the top, in three zones: the goods and the chest at the left edge, the date with the speed in the
/// middle, and the people, the health of the city and the neighbors at the right edge. With large letters, the right zone
/// goes to a second row.</summary>
internal sealed partial class TopBar : Control
{
    private const float Edge = 6;
    private const float Gap = 8;
    private const float NarrowGap = 3;

    // Clearly more room than between two plates of one zone, so the eye sees where a zone ends.
    private const float Between = 28;
    private const float NarrowBetween = 14;
    private const float RowGap = 6;
    private const float LeastShare = 0.9f;
    private const float WideSides = 13;
    private const float NarrowSides = 9;

    // Each plate has one line in its middle, with letters and signs of the same height. A thin mark can hang below it.
    internal const float High = 48;
    internal const float SignSide = 22;
    internal const float ButtonSide = 30;
    private PlayerSigns? _players;
    private readonly PlayState _play;
    private readonly GoodsPlate _goods;
    private readonly Label _date = Style.Text("", Style.Name, Style.Ink, true);
    private readonly SeasonPills _season = new();
    private readonly BarSign _person = new(Sign.Person);
    private readonly Figure _people = new("00");
    private readonly BarSign _bed = new(Sign.Bed);
    private readonly Figure _beds = new("00");
    private readonly Figure _idle = new("00");
    private readonly Figure _fixed = new("00");
    private HBoxContainer? _fixedPlace;
    private bool _hadFixed;
    private readonly List<SlotButton> _speeds = [];
    private readonly Glyph _face = new(Sign.Happy, SignSide);
    private readonly ChestPlate _chest;
    private readonly NeighborFlags _neighbors;
    private SlotButton? _life;
    private SlotButton? _knowledge;
    private SlotButton? _achievements;
    private CityState _state = new(0, Level.Good, 0, Level.Good, 0, Level.Good, 0, 0, Level.Good);
    private bool _isNarrow;
    private readonly MarblePlate[] _left;
    private readonly MarblePlate _time;
    private readonly MarblePlate[] _right;
    private static float _firstEnd;
    private static float _secondFrom = float.MaxValue;

    public TopBar(PlayState play, IconStudio studio, GroupList list)
    {
        _play = play;
        Style.Quiet(this);
        _left = [_goods = new(play, studio, list), _chest = new(play)];
        _time = TimePlate();
        _right = [PeoplePlate(), HealthPlate(), _neighbors = new(play)];
        foreach (var plate in (MarblePlate[])[.. _left, _time, .. _right])
        {
            AddChild(plate);
        }

        // A number can become longer before the next look. A plate then grows away from the edge of its zone.
        _time.GrowHorizontal = GrowDirection.Both;
        foreach (var plate in _right)
        {
            plate.GrowHorizontal = GrowDirection.Begin;
        }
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

    /// <summary>The same for a thing at the left side. A second row stands only at the right, so the left side can begin higher.</summary>
    /// <param name="right">The right end of the thing.</param>
    public static float EndOver(float right) => right <= _secondFrom ? _firstEnd : End;

    /// <summary>The middle of the button of the achievements, from the left side.</summary>
    public static float Laurel { get; private set; }

    private Texts Texts => _play.Texts;

    public void Refresh()
    {
        var world = _play.World;
        _date.Text = CityWords.Date(Texts, world.Now);
        _season.Days = CityWords.SeasonDays(world.Now);
        _state = CityState.Of(world);
        _goods.Refresh(_state);

        // Only a problem has a color. Else the numbers would shout all the time. A bed that is missing shows at the beds. All
        // else that keeps new families away shows at the people, and their tip says what it is.
        var needs = Growth.Families(world);
        var homes = _state.Homes == Level.Good && needs.Any(need => !need.IsMet && need.Part == GrowthPart.Beds) ? Level.Low : _state.Homes;
        var isBedShort = homes != Level.Good;
        var isAlone = GrowthWords.NeedsCare(world);
        _person.Show(isAlone ? Style.Care : null, isAlone);
        _people.Say($"{_state.People}");
        _bed.Show(isBedShort ? Style.Of(homes) : null, isBedShort);
        _beds.Say($"{_state.Beds}", isBedShort ? Style.Of(homes) : null);
        (_face.Sign, _face.Color) = (Style.FaceOf(_state.Face), Style.Of(_state.Face));
        var idle = CityWords.Idle(world).Count;
        _idle.Say($"{idle}", idle == 0 ? Style.SoftInk : null);
        var pinned = _play.AllFixed().Count;
        _fixed.Say($"{pinned}", pinned == 0 ? Style.SoftInk : null);

        // A city with no order of the player has nothing to show here. After the first one it stays, or the whole bar jumps.
        _hadFixed |= pinned > 0;
        _fixedPlace!.Visible = _hadFixed;
        _chest.Refresh();
        _neighbors.Refresh();
        _life!.IsActive = _play.IsLifeOpen;
        _knowledge!.IsActive = _play.IsKnowledgeOpen;
        _achievements!.IsActive = _play.IsAchievementsOpen;
        _speeds[0].IsActive = _play.Clock.IsPaused;
        for (var i = 0; i < GameClock.Speeds.Count; i++)
        {
            _speeds[i + 1].IsActive = !_play.Clock.IsPaused && _play.Clock.Speed == GameClock.Speeds[i];
        }
    }

    /// <summary>
    /// Puts each zone at its place. On a narrow screen, the time moves, then the name of the neighbor goes away and the
    /// plates come closer. Then the long names of the players lose their end. If that is not enough, the bar gets a little
    /// smaller. Large letters must stay large, so then the right zone takes a second row.
    /// </summary>
    public void FitIn(float width)
    {
        var room = width - (2 * Edge);
        Tighten(room, OneRow);
        var share = Mathf.Min(1, room / OneRow());
        if (share < LeastShare)
        {
            Tighten(room, FirstRow);
            share = Mathf.Min(1, room / FirstRow());

            // With no room for the time beside the goods, it goes down too.
            share = share < LeastShare ? Mathf.Min(1, room / BarZones.FirstRow(Widths(_left), 0, SpaceInZone, 0)) : share;
        }
        Place(room / share);
        Scale = Vector2.One * share;
        Position = new(Edge, 8);
        End = Position.Y + (Size.Y * share);
        var second = ((MarblePlate[])[_time, .. _right]).Where(plate => plate.Visible && plate.Position.Y > 0).Select(plate => plate.Position.X).DefaultIfEmpty(float.MaxValue).Min();
        _secondFrom = second < float.MaxValue ? Edge + (second * share) : float.MaxValue;
        _firstEnd = second < float.MaxValue ? Position.Y + (RowHeight() * share) : End;
        Laurel = _achievements!.GetGlobalRect().GetCenter().X;
    }

    private float SpaceInZone => _isNarrow ? NarrowGap : Gap;

    private float SpaceBetween => _isNarrow ? NarrowBetween : Between;

    private static float[] Widths(MarblePlate[] zone) => [.. zone.Where(plate => plate.Visible).Select(plate => plate.GetCombinedMinimumSize().X)];

    private float OneRow() => BarZones.OneRow(Widths(_left), _time.GetCombinedMinimumSize().X, Widths(_right), SpaceInZone, SpaceBetween);

    private float FirstRow() => BarZones.FirstRow(Widths(_left), _time.GetCombinedMinimumSize().X, SpaceInZone, SpaceBetween);

    private float RowHeight() => ((MarblePlate[])[.. _left, _time, .. _right]).Where(plate => plate.Visible).Max(plate => plate.GetCombinedMinimumSize().Y);

    // The least change first: less air, and then shorter names of the players.
    private void Tighten(float room, Func<float> need)
    {
        Narrow(false);
        _players?.Lengthen();
        if (need() > room)
        {
            Narrow(true);
        }
        if (need() > room)
        {
            _players?.Shorten(need() - room);
        }
    }

    private void Place(float room)
    {
        var places = BarZones.Of(room, Widths(_left), _time.GetCombinedMinimumSize().X, Widths(_right), SpaceInZone, SpaceBetween);
        var high = RowHeight();
        var rows = 0;
        MarblePlate[] plates = [.. _left.Where(plate => plate.Visible), _time, .. _right.Where(plate => plate.Visible)];
        foreach (var (plate, place) in plates.Zip((BarPlace[])[.. places.Left, places.Middle, .. places.Right]))
        {
            plate.Size = new(plate.GetCombinedMinimumSize().X, high);
            plate.Position = new(place.X, place.Row * (high + RowGap));
            rows = Math.Max(rows, place.Row);
        }
        Size = new(room, high + (rows * (high + RowGap)));
    }

    private void Narrow(bool isNarrow)
    {
        if (isNarrow == _isNarrow)
        {
            return;
        }
        _isNarrow = isNarrow;
        _neighbors.IsNarrow = isNarrow;
        PlaceEnds();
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
        var row = Style.Row(Style.Near, TipLayer.For(_date, () => new(_date.Text, CityWords.DayOfSeason(Texts, _play.World.Now))), strip);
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
        row.AddChild(TipLayer.For(Style.Row(12, Style.Row(3, _person, _people), Style.Row(3, _bed, _beds)), () =>
        {
            var world = _play.World;
            var adults = world.Ours<Citizen>().Count(item => Body.IsAdult(item.Component, world.Now) && !world.Has<Leaving>(item.Entity));
            return new(Texts["top.beds", _state.People, _state.Beds], $"{GrowthWords.Inhabitants(Texts, adults, _state.People - adults)}\n{Texts["free"]}: {CityWords.Free(world).Count}") { Conditions = GrowthTip() };
        }));
        Opens(_play, row.GetChild<Control>(0), LifePage.People).Name = "People";
        var idle = new SlotButton(ButtonSide, "", _play.NextIdle, sign: Sign.Idle)
        {
            Tip = () => CityWords.Idle(_play.World).Count is var count and > 0
                ? new(Texts["idle", count], $"{Texts["idle.help"]}\n{Texts["free"]}: {Texts["free.help"]}", Key: Texts.KeyOf(KeyActions.NextIdle))
                : new(Texts["idle.none"], Key: Texts.KeyOf(KeyActions.NextIdle)),
        };
        idle.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(Style.Row(4, idle, _idle));
        var pin = new SlotButton(ButtonSide, "", _play.ShowFixed, sign: Sign.Pin) { Name = "Fixed", Tip = () => new(Texts["work.fixed", _play.AllFixed().Count], Texts["work.fixed.help"]) };
        pin.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_fixedPlace = Style.Row(4, pin, _fixed));
        plate.AddChild(row);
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

    // The face tells the mood of the city by its form and its color.
    private MarblePlate HealthPlate()
    {
        var plate = new MarblePlate(0) { CustomMinimumSize = new(0, High) };
        _life = new SlotButton(ButtonSide, "", _play.ToggleLife, sign: Sign.Chart) { Name = "Life", Tip = () => new(Texts["life.title"], Texts["life.help"], Key: Texts.KeyOf(KeyActions.Life)) };
        _life.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _knowledge = new SlotButton(ButtonSide, "", _play.ToggleKnowledge, sign: Sign.Knowledge) { Name = "Knowledge", Tip = () => new(Texts["knowledge.title"], Texts["knowledge.help"], Key: Texts.KeyOf(KeyActions.Knowledge)) };
        _knowledge.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _achievements = new SlotButton(ButtonSide, "", _play.ToggleAchievements, sign: Sign.Laurel) { Name = "Achievements", Tip = () => new(Texts["menu.achievements"], Texts["achievements.help"], Key: Texts.KeyOf(KeyActions.Achievements)) };
        _achievements.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        plate.AddChild(Style.Row(
            11,
            Opens(_play, TipLayer.For(Style.Row(0, _face), () => new(Texts["top.mood", MoodWords.Name(Texts, _state.Mood)], Texts[_state.Face == Level.Bad ? "top.mood.danger" : "top.mood.help"], Texts["life.open"])), LifePage.Mood),
            Style.Row(5, _life, _knowledge, _achievements)));
        return plate;
    }

    /// <summary>The numbers of this moment are the way to their past.</summary>
    /// <param name="before">It closes what the page would cover.</param>
    internal static Control Opens(PlayState play, Control sign, LifePage page, Action? before = null)
    {
        sign.MouseDefaultCursorShape = CursorShape.PointingHand;
        sign.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
            {
                // The page has the same words, so the tip would only cover it.
                TipLayer.Show(null, sign);
                before?.Invoke();
                play.OpenLife(page);
            }
        };
        return sign;
    }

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
}

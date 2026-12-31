using Godot;
using Terra.Game.Play;
using Terra.Play.Goods;
using Terra.Play.History;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Game.Interface;

/// <summary>
/// The goods of the top bar: at most six groups, and the goods that the player pinned. A group shows its goods when the
/// mouse comes, and a click opens the page of the city. So the bar stays calm with any number of goods.
/// </summary>
internal sealed partial class GoodsPlate : MarblePlate
{
    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly GroupList _list;
    private readonly GoodsSheet _sheet = new();
    private readonly List<(BarGroup Group, Control Part, GroupSign Sign, Figure? Number)> _groups = [];
    private readonly List<(Good Good, GroupSign Sign, Figure Number)> _pins = [];
    private readonly HBoxContainer _row = Style.Row(Style.Wide / 2);
    private readonly HBoxContainer _pinned = Style.Row(Style.Wide / 2);

    // It keeps its room while nothing changes.
    private readonly Glyph _trend = new(Sign.Up, 11) { SizeFlagsVertical = SizeFlags.ShrinkCenter, Modulate = Colors.Transparent };
    private string _shown = "";
    private CityState? _state;

    public GoodsPlate()
        : this(null!, null!, null!)
    {
    }

    public GoodsPlate(PlayState play, IconStudio studio, GroupList list)
        : base(0)
    {
        (_play, _studio, _list) = (play, studio, list);
        CustomMinimumSize = new(0, TopBar.High);
        foreach (var group in Enum.GetValues<BarGroup>())
        {
            var sign = new GroupSign(studio, group);
            var number = group switch { BarGroup.Food => new Figure(Texts["top.days", "00"]), BarGroup.Materials => null, _ => new Figure("000") };
            var part = Style.Row(4, number is null ? [sign] : group == BarGroup.Food ? [sign, number, _trend] : [sign, number]);
            part.Name = $"Bar{group}";
            if (BarGroups.IsAlone(group))
            {
                var good = BarGroups.GoodsOf(group)[0];
                TipLayer.For(part, () => TipOf(good, group));
            }
            else
            {
                part.MouseFilter = MouseFilterEnum.Stop;
                part.MouseEntered += () => _list.Open(part, group, _sheet);
                part.MouseExited += () => _list.Leave(part);
            }
            TopBar.Opens(_play, part, group is BarGroup.Food or BarGroup.Wood ? LifePage.Food : LifePage.Work, _list.Close);
            _groups.Add((group, part, sign, number));
            _row.AddChild(part);
        }
        _row.AddChild(_pinned);
        AddChild(_row);
    }

    private Texts Texts => _play.Texts;

    public void Refresh(CityState state)
    {
        _state = state;
        _sheet.Look(_play.World);
        foreach (var (group, part, sign, number) in _groups)
        {
            var (shortOne, level) = (_sheet.ShortIn(group), group switch { BarGroup.Food => state.Food, BarGroup.Wood => state.Fuel, _ => Level.Good });

            // People can freeze beside a full store, when nobody brings them the logs.
            sign.Show(group == BarGroup.Wood && level != Level.Good ? Good.Wood : shortOne, level);

            // A city that never had arms does not think of them. Once there, the sign stays.
            part.Visible = group != BarGroup.Arms || BarGroups.GoodsOf(group).Any(_sheet.Knows);
            number?.Say(
                group == BarGroup.Food ? CityWords.HowLong(Texts, state.FoodDays) : $"{_sheet.NumberOf(group)}",
                level != Level.Good ? Style.Of(level) : BarGroups.IsAlone(group) && shortOne != Good.None ? Style.Care : null);
        }
        var trend = FoodTrend.Of(_play.World, state.FoodDays);
        _trend.Modulate = trend == 0 ? Colors.Transparent : Colors.White;
        (_trend.Sign, _trend.Color) = trend < 0 ? (Sign.Down, Style.Bad) : (Sign.Up, Style.Good);
        if (_shown != _play.Pins.State)
        {
            _shown = _play.Pins.State;
            Pin();
        }
        foreach (var (good, sign, number) in _pins)
        {
            sign.Show(_sheet.IsShort(good) ? good : Good.None);
            number.Say($"{_sheet.Of(good).Total}", _sheet.IsShort(good) ? Style.Care : null);
        }
        _list.Refresh(state);
    }

    private void Pin()
    {
        Style.Clear(_pinned);
        _pins.Clear();
        _pinned.Visible = _play.Pins.Goods.Count > 0;
        if (_pinned.Visible)
        {
            _pinned.AddChild(new PartLine(true) { CustomMinimumSize = new(4, GroupSign.Side), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        }
        foreach (var good in _play.Pins.Goods)
        {
            var (sign, number) = (new GroupSign(_studio, _studio.Of(good)), new Figure("000"));
            var part = TipLayer.For(Style.Row(4, sign, number), () => TipOf(good, BarGroups.Of(good)));
            part.Name = $"Pinned{good}";
            _pins.Add((good, sign, number));
            _pinned.AddChild(TopBar.Opens(_play, part, BarGroups.Of(good) == BarGroup.Food ? LifePage.Food : LifePage.Work));
        }
    }

    private Tip TipOf(Good good, BarGroup group)
    {
        var line = _sheet.Line(_play.World, Texts, good);
        var winter = group == BarGroup.Wood ? $"\n{Texts["top.fuel", CityWords.Days(Texts, _state?.FuelDays ?? 0)]}. {Texts["top.fuel.help", Pantry.LogsPerWinter, Calendar.DaysPerSeason]}" : "";
        return new($"{line.Name}: {line.Amount}", $"{Where(Texts, _sheet.Of(good), good)}\n{Texts["goods.day", line.Came, line.Went]}{winter}", Texts["life.open"], line.Why);
    }

    /// <summary>Where the units are, and what one unit of a food does for a person.</summary>
    public static string Where(Texts texts, Holding at, Good good) =>
        $"{WildWords.Worth(texts, good)}\n{texts["goods.where", at.Stored, at.Workshops, at.OnTheGround, at.InHands]}".TrimStart();
}

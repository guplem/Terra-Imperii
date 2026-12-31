using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Goods;
using Terra.Sim.History;

namespace Terra.Game.Knowledge;

/// <summary>The part of the panel of a school: what the pupils practice, who chose it, and what one lesson takes and counts for.</summary>
internal sealed partial class SchoolPart : VBoxContainer
{
    // Four works are in sight, and the wheel moves the others. The city above the panel stays free.
    private const float MostHigh = 186;
    private const float LeastHigh = 88;
    private const float GoodSize = 22;
    private const int Between = 1;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly Func<float> _room;
    private readonly ScrollPart _scroll;
    private readonly VBoxContainer _list = Style.Column(Between);
    private readonly Dictionary<Statistic, PracticeTile> _tiles = [];
    private readonly Glyph _pin = new(Sign.Pin, 16, Style.TerracottaDark);
    private readonly Label _who = Style.Text("", Style.Small, Style.SoftInk);
    private readonly Label _lesson = Style.Text("", Style.Small, Style.SoftInk);
    private string _shape = "";
    private (long Tick, int Orders) _looked = (-1, 0);
    private bool _isOwn;

    /// <param name="play">It gives the orders.</param>
    /// <param name="studio">It has the pictures.</param>
    /// <param name="width">The room for a line.</param>
    /// <param name="room">How much higher the whole panel can still be. It is below zero when the panel is too high.</param>
    public SchoolPart(PlayState play, IconStudio studio, float width, Func<float> room)
    {
        (_play, _studio, _room) = (play, studio, room);
        AddThemeConstantOverride("separation", 4);
        CustomMinimumSize = new(width, 0);
        Style.Quiet(this);
        _scroll = new ScrollPart(_list) { Name = "Practices" };
        if (play is null)
        {
            return;
        }
        var title = Style.Text(Texts["practice.title"], Style.Small, Style.TerracottaDark);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(Style.Row(Style.Near, title, TipLayer.For(Style.Row(Style.Tight, _pin, _who), () => new(Texts[_isOwn ? "practice.own" : "practice.auto"], Texts[_isOwn ? "practice.own.help" : "practice.auto.help"]))));
        AddChild(_scroll);
        var price = Style.Row(Style.Tight, Style.Text(Texts["practice.lesson"], Style.Small));
        foreach (var good in GoodKinds.All.Where(good => First.Goods[good] > 0))
        {
            price.AddChild(TopBar.Picture(_studio.Of(good), GoodSize));
            price.AddChild(Style.Text($"{First.Goods[good]}", Style.Small));
        }
        _lesson.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lesson.HorizontalAlignment = HorizontalAlignment.Right;
        price.AddChild(_lesson);
        AddChild(price);
    }

    public SchoolPart()
        : this(null!, null!, 0, null!)
    {
    }

    private Texts Texts => _play.Texts;

    private SchoolSheet First => SchoolSheet.Of(_play.World, Texts, _play.Clock.Waiting);

    /// <summary>One look for each tick is enough. In a pause, a new order changes it too.</summary>
    public void Refresh()
    {
        if (_play is null)
        {
            return;
        }
        var now = (_play.World.Now, _play.Clock.Waiting.Count);
        if (now != _looked && !Input.IsMouseButtonPressed(MouseButton.Left))
        {
            _looked = now;
            Look(First);
        }
        var all = _list.GetCombinedMinimumSize().Y;
        var high = Mathf.Clamp(_room() + _scroll.CustomMinimumSize.Y, LeastHigh, MostHigh);
        if (high < all && _tiles.Count > 0)
        {
            // Only whole lines are in sight. The bar at the side says that there are more.
            var line = (all + Between) / _tiles.Count;
            high = (Mathf.Max(1, Mathf.Floor((high + Between) / line)) * line) - Between;
        }
        _scroll.CustomMinimumSize = new(0, Mathf.Min(high, all));
    }

    private void Look(SchoolSheet sheet)
    {
        // With nothing to practice, the now line says it already.
        Visible = sheet.Rows.Count > 0;
        _isOwn = sheet.IsOwn;
        _pin.Visible = _isOwn;
        (_who.Text, _lesson.Text) = (Texts[_isOwn ? "practice.own" : "practice.auto"], sheet.Lesson);
        if (string.Join(',', sheet.Rows.Select(row => row.Statistic)) is var shape && shape != _shape)
        {
            _shape = shape;
            Style.Clear(_list);
            _tiles.Clear();
            foreach (var row in sheet.Rows)
            {
                _list.AddChild(_tiles[row.Statistic] = new PracticeTile(_studio, row, chosen => _play.Practice(chosen.Statistic)) { Name = $"Practice{row.Statistic}" });
            }
        }
        foreach (var row in sheet.Rows)
        {
            _tiles[row.Statistic].Show(row);
        }
    }
}

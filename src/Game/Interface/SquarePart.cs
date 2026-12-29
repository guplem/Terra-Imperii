using Godot;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>The part of the panel of a square: who came to deal, the neighbors with the way to a new order, and the list of the orders.</summary>
internal sealed partial class SquarePart : VBoxContainer
{
    private const int Edge = 7;
    private const float FlagSize = 24;
    private const float FaceSize = 28;

    // About three short orders are in sight, and a longer list has a scroll. The city above the panel stays free.
    private const float MostHigh = 196;

    // Many neighbors, large letters or a small window leave less room, and one order is always in sight.
    private const float LeastHigh = 64;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly float _width;
    private readonly Func<float> _room;
    private readonly ScrollPart _scroll;
    private readonly VBoxContainer _list = Style.Column(5);
    private readonly VBoxContainer _above = Style.Column(5);
    private readonly Label _count = Style.Text("", Style.Small, Style.SoftInk);
    private string _shape = "";
    private string _orders = "";
    private long _tick = -1;

    /// <param name="play">It gives the orders.</param>
    /// <param name="studio">It has the pictures.</param>
    /// <param name="width">The room for a line.</param>
    /// <param name="room">How much higher the whole panel can still be. It is below zero when the panel is too high.</param>
    public SquarePart(PlayState play, IconStudio studio, float width, Func<float> room)
    {
        (_play, _studio, _width, _room) = (play, studio, width, room);
        AddThemeConstantOverride("separation", 6);
        CustomMinimumSize = new(width, 0);
        Style.Quiet(this);
        _scroll = new ScrollPart(_list) { Name = "Orders" };
        if (play is null)
        {
            return;
        }
        AddChild(_above);
        AddChild(TipLayer.For(Style.Row(Style.Near, Title("square.orders"), _count), () => new(Texts["square.orders"], Texts["square.orders.help"])));
        AddChild(_scroll);
    }

    public SquarePart()
        : this(null!, null!, 0, null!)
    {
    }

    private Texts Texts => _play.Texts;

    /// <summary>Builds the lines again only when a word changed. The rules move people many times in a second, so one look for each tick is enough.</summary>
    public void Refresh()
    {
        if (_play is null || _tick == _play.Whole.Now)
        {
            return;
        }
        _tick = _play.Whole.Now;
        var neighbors = SquareRows.Neighbors(_play.Whole, Texts);
        var visitors = SquareRows.Visitors(_play.Whole);
        var orders = SquareRows.Orders(_play.Whole, Texts);

        // A new line takes the button away below a finger that is still down, and the click gets lost.
        if (Input.IsMouseButtonPressed(MouseButton.Left))
        {
            return;
        }
        if (string.Join('|', neighbors) + string.Join('|', visitors) is var shape && shape != _shape)
        {
            _shape = shape;
            Style.Clear(_above);
            Above(neighbors, visitors);
        }
        _count.Text = SquareRows.Count(_play.Whole, Texts);
        var now = string.Join('|', orders.Select(order => $"{order}{string.Join(',', order.Agreed is { } agreed ? agreed.Gives.Concat(agreed.Gets) : [])}")) + (neighbors.Count > 0);
        if (now != _orders)
        {
            _orders = now;
            Style.Clear(_list);
            foreach (var (order, number) in orders.Select((order, number) => (order, number)))
            {
                _list.AddChild(OrderBox.Of(_play, _studio, order, number, _width - (2 * Edge), true));
            }
            if (orders.Count == 0 && neighbors.Count > 0)
            {
                _list.AddChild(new EmptyPlace(Texts["square.orders.none"], _width));
            }
        }
        _scroll.CustomMinimumSize = new(0, Mathf.Min(Mathf.Clamp(_room() + _scroll.CustomMinimumSize.Y, LeastHigh, MostHigh), _list.GetCombinedMinimumSize().Y));
    }

    private Label Title(string key)
    {
        var title = Style.Text(Texts[key], Style.Small, Style.TerracottaDark);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return title;
    }

    private void Above(IReadOnlyList<SquareNeighbor> neighbors, IReadOnlyList<(int City, int Person)> visitors)
    {
        if (visitors.Count > 0)
        {
            _above.AddChild(Title("square.visitors"));
        }
        foreach (var ((city, person), number) in visitors.Select((visitor, number) => (visitor, number)))
        {
            var name = Strong(NeighborNews.Name(_play.Whole, Texts, city));
            var words = Style.Text(Texts["deal.row.came"], Style.Small, Style.SoftInk);
            (words.SizeFlagsHorizontal, words.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
            _above.AddChild(DealLook.Box(Style.Row(6, Flag(city), TopBar.Picture(_studio.OfPerson(_play.Whole, person), FaceSize), name, words,
                DealLook.Gold($"SeeOffer{number}", Texts["deal.see"], Sign.None, () => _play.OpenOffer(city, true), new(Texts["deal.see.offer"], Texts["deal.see.help"]))), Edge));
        }
        _above.AddChild(Title("square.neighbors"));
        if (neighbors.Count == 0)
        {
            _above.AddChild(Style.Paragraph(Texts["square.neighbors.none"], _width, Style.Body, Style.SoftInk));
        }
        foreach (var (neighbor, number) in neighbors.Select((neighbor, number) => (neighbor, number)))
        {
            _above.AddChild(Row(neighbor, number));
        }
    }

    // The flag and the name lead to their page. The face says how they see us, and the button makes a new order.
    private HBoxContainer Row(SquareNeighbor neighbor, int number)
    {
        var name = new WordButton(Style.Row(6, Flag(neighbor.City), Strong(neighbor.Name)), () => _play.ShowRelation(neighbor.City)) { Name = $"Neighbor{number}", IsBare = true, SizeFlagsVertical = SizeFlags.ShrinkCenter, AccessibilityName = neighbor.Name };
        var color = Style.Of(neighbor.Level);
        var mood = Style.Row(5, new Glyph(Style.FaceOf(neighbor.Level), 19, color) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Style.Text(neighbor.Mood, Style.Small, color));
        mood.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return Style.Row(Style.Near, TipLayer.For(name, () => new(neighbor.Name, Texts["square.neighbor.help"])), mood,
            DealLook.Gold($"Deal{number}", Texts["deal.new"], Sign.Plus, () => _play.OpenDeals(neighbor.City), new(Texts["deal.new"], neighbor.Obstacle ?? Texts["deal.new.help"]), neighbor.Obstacle is not null));
    }

    private FlagSign Flag(int city) => new(NeighborNews.FlagOf(_play.Whole, city), FlagSize) { SizeFlagsVertical = SizeFlags.ShrinkCenter };

    private static Label Strong(string words)
    {
        var label = Style.Text(words);
        label.AddThemeFontOverride("font", Style.Strong);
        label.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return label;
    }
}

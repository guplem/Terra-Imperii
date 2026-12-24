using Godot;
using Terra.Game.Play;
using Terra.Play.Diplomacy;
using Terra.Play.Keys;
using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Orders;

namespace Terra.Game.Interface;

/// <summary>
/// The page about the neighbor: one sentence, the four parts of the relation with their reasons, the trade and the
/// gifts. The time goes on, and the player still sees the city around it.
/// </summary>
internal sealed partial class RelationPage : MarblePlate
{
    private const float LeastTop = 62;
    private const float Side = 14;
    private const float NameWide = 210;
    private const float ReasonWide = 330;
    private const float SideWide = 350;
    private const int PointsWide = 30;
    private const int PointsGap = 7;
    private const int MostReasons = 3;
    private const int TicksBetweenGifts = 40;
    private const long Never = -TicksBetweenGifts - 1;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private string _shape = "";
    private long _giftsAt = Never;
    private IReadOnlyList<GiftOffer> _gifts = [];
    private string? _obstacle;

    public RelationPage(PlayState play, IconStudio studio)
        : base(14)
    {
        (_play, _studio) = (play, studio);
        Visible = false;
    }

    public RelationPage()
        : this(null!, null!)
    {
    }

    private Texts Texts => _play.Texts;

    private Sim.Core.World World => _play.Whole;

    /// <summary>Builds the page again only when a word or a number changed.</summary>
    public void Refresh()
    {
        if (_play.Mode == Mode.Leading)
        {
            _play.IsRelationOpen = false;
        }
        IsOpen = _play.IsRelationOpen;
        if (!IsOpen || _play.Neighbor is not { } city)
        {
            _giftsAt = Never;
            return;
        }
        if (World.Now - _giftsAt > TicksBetweenGifts || World.Now < _giftsAt)
        {
            (_giftsAt, _gifts, _obstacle) = (World.Now, RelationWords.Gifts(World, Texts, city), RelationWords.GiftObstacle(World, Texts, city));
        }
        var isMet = NeighborNews.IsMet(World, city);
        var place = NeighborNews.Place(World, city);
        var age = place is null ? null : NeighborNews.Age(World, Texts, place);
        var meters = RelationWords.Meters(World, Texts, city);
        var deals = RelationWords.Deals(World, Texts, city);
        var summary = NeighborNews.Summary(World, Texts, city);
        var shape = string.Join('|', meters.Select(meter => $"{meter.Value},{meter.Change},{string.Join(',', meter.Past)},{string.Join(',', meter.Reasons)}")
            .Concat(deals.Select(deal => $"{deal}")).Concat(_gifts.Select(gift => $"{gift}")).Append(summary).Append(_obstacle).Append($"{isMet}{place is null}{age}{MessengerWords.Waiting(World)}").Concat(RelationWords.Character(World, Texts, city)));
        if (shape != _shape)
        {
            _shape = shape;
            Style.Clear(this);
            AddChild(isMet ? Page(city, summary, See(place is not null, age), meters, deals) : Unmet(summary));
        }
        ResetSize();
        var screen = GetViewportRect().Size;
        var top = Mathf.Max(LeastTop, TopBar.End + 6);

        // Many reasons make a long page. On a low screen it gets smaller, so that the gifts are never cut.
        Scale = Vector2.One * Mathf.Min(1, Mathf.Min((screen.X - (2 * Side)) / Size.X, (screen.Y - top - 6) / Size.Y));
        var size = Size * Scale;
        // On the left, because the player still wants to see the middle of the world.
        Position = new(Side, Mathf.Max(top, (screen.Y - size.Y) * 0.36f));
    }

    // We never saw them, so the relation has no words yet.
    private VBoxContainer Unmet(string summary)
    {
        var title = Style.Text(Texts["setup.neighbor"], Style.Head, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var page = Style.Column(9, Style.Row(12, new Glyph(Sign.Pennant, 38), title, See(false, null), Close()), Style.Paragraph(summary, NameWide + ReasonWide, Style.Lead));
        AddTalk(page);
        return page;
    }

    // The camera goes to the place as we know it, so the player reads how old that is.
    private VBoxContainer See(bool isKnown, string? age)
    {
        var see = Words("page.city", Sign.Center, () =>
        {
            _play.IsRelationOpen = false;
            _play.VisitNeighbor();
        }, "SeeCity", isKnown ? null : Texts["refusal.NotMet"]);
        var column = Style.Column(1, see);
        column.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (age is not null)
        {
            var words = Style.Text(age, Style.Small, Style.SoftInk);
            words.HorizontalAlignment = HorizontalAlignment.Center;
            column.AddChild(words);
        }
        return column;
    }

    private SlotButton Close() =>
        new(28, "", _play.ToggleRelation, sign: Sign.Close) { IsBare = true, Tip = () => new(Texts["command.close"], Key: Texts.KeyOf(KeyActions.Neighbors)), SizeFlagsVertical = SizeFlags.ShrinkCenter };

    private void AddTalk(VBoxContainer page)
    {
        if (MessengerWords.Waiting(World) is not null)
        {
            page.AddChild(Style.Row(0, Words("page.messenger", Sign.Person, _play.Talk, "TalkButton")));
        }
    }

    private VBoxContainer Page(int city, string summary, Control see, IReadOnlyList<RelationMeter> meters, IReadOnlyList<Deal> deals)
    {
        var level = RelationWords.LevelOf(World, city);
        var (stance, isClosed) = RelationWords.StanceOf(World, Texts, city);
        var title = Style.Column(0, Style.Text(RelationWords.Name(World, city), Style.Head, Style.TerracottaDark, true), Style.Text(stance, Style.Small, isClosed ? Style.Bad : Style.SoftInk));
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var head = Style.Row(12, new Glyph(Sign.Pennant, 38), title, new Glyph(Style.FaceOf(level), 30, Style.Of(level)), see, Close());
        var page = Style.Column(9, head, Style.Paragraph(summary, NameWide + 170 + ReasonWide, Style.Lead));
        var known = RelationWords.Character(World, Texts, city);
        page.AddChild(Style.Paragraph(known.Count == 0 ? Texts["page.character.unknown"] : string.Join(". ", known), NameWide + 170 + ReasonWide, Style.Small, Style.SoftInk));
        AddTalk(page);
        foreach (var (meter, sign) in meters.Zip((Sign[])[Sign.Trust, Sign.Fear, Sign.Trade, Sign.Grievances]))
        {
            page.AddChild(new PartLine());
            page.AddChild(Row(meter, sign));
        }
        page.AddChild(new PartLine());
        page.AddChild(Style.Row(24, Trade(deals), Gifts(city)));
        return page;
    }

    private HBoxContainer Row(RelationMeter meter, Sign sign)
    {
        var color = Style.Of(meter.Level);
        var name = Style.Column(0, Style.Text(Texts[$"relation.{meter.Name}"], Style.Name, Style.Ink, true), Style.Paragraph(meter.Word, NameWide - 36, Style.Small, Style.SoftInk));
        name.CustomMinimumSize = new(NameWide - 36, 0);

        // More trust is good and more anger is bad. More fear is only a fact.
        var isGood = meter.Name == "Grievances" ? meter.Change < 0 : meter.Change > 0;
        var trend = meter.Change == 0 ? Texts["trend.same"] : Texts[meter.Change > 0 ? "trend.up" : "trend.down", Math.Abs(meter.Change)];
        var bar = Style.Column(2, new RelationBar(meter, Style.BarOf(meter.Level)), Style.Text(trend, Style.Small, meter.Change == 0 || meter.Name == "Fear" ? Style.SoftInk : isGood ? Style.Good : Style.Bad));
        var reasons = Style.Column(1);
        reasons.CustomMinimumSize = new(ReasonWide, 58);
        reasons.Alignment = BoxContainer.AlignmentMode.Center;
        foreach (var reason in meter.Reasons.Take(MostReasons))
        {
            reasons.AddChild(ReasonLine(meter, reason));
        }
        if (meter.Reasons.Count == 0)
        {
            // Below the words of the other reasons, which stand behind their points.
            reasons.AddChild(Style.Row(0, new Control { CustomMinimumSize = new(PointsWide + PointsGap, 0), MouseFilter = MouseFilterEnum.Ignore }, Style.Text(Texts["page.no-reasons"], Style.Small, Style.SoftInk)));
        }
        else if (meter.Reasons.Count > MostReasons)
        {
            var rest = string.Join('\n', meter.Reasons.Skip(MostReasons).Select(reason => $"{Signed(reason.Points)}  {reason.Text}"));
            reasons.AddChild(TipLayer.For(Style.Text(Texts["page.more", meter.Reasons.Count - MostReasons], Style.Small, Style.SoftInk), () => new(Texts[$"relation.{meter.Name}"], rest)));
        }
        return Style.Row(10, new Glyph(sign, 26, color), name, bar, reasons);
    }

    // A click on a wrong goes to its place.
    private HBoxContainer ReasonLine(RelationMeter meter, Reason reason)
    {
        var isGood = meter.Name == "Grievances" ? reason.Points < 0 : reason.Points > 0;
        var points = Style.Text(Signed(reason.Points), Style.Small, meter.Name == "Fear" ? Style.SoftInk : isGood ? Style.Good : Style.Bad);
        points.CustomMinimumSize = new(PointsWide, 0);
        points.HorizontalAlignment = HorizontalAlignment.Right;
        var line = Style.Row(PointsGap, points, Style.Paragraph(reason.Text, ReasonWide - PointsWide - PointsGap, Style.Small));
        if (reason.At is not { } at)
        {
            return line;
        }
        line.MouseFilter = MouseFilterEnum.Stop;
        line.MouseDefaultCursorShape = CursorShape.PointingHand;
        line.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
            {
                _play.IsRelationOpen = false;
                _play.LookAt(at);
            }
        };
        return line;
    }

    private VBoxContainer Trade(IReadOnlyList<Deal> deals)
    {
        var list = Style.Column(5, Style.Text(Texts["page.deals"], Style.Name, Style.Ink, true));
        list.CustomMinimumSize = new(SideWide, 0);
        foreach (var (deal, number) in deals.Select((deal, number) => (deal, number)))
        {
            var words = Style.Column(0, Style.Paragraph(deal.Text, SideWide - 100, Style.Body), Style.Paragraph(deal.State, SideWide - 100, Style.Small, deal.IsWaiting ? Style.Care : Style.SoftInk));
            var end = Words(deal.IsView ? "deal.end-view" : "deal.end", Sign.Close, () => _play.Give([new EndAgreement(deal.Id)]), $"EndDeal{number}");
            list.AddChild(deal.CanEnd ? Style.Row(8, words, end) : words);
        }
        if (RelationWords.NextDeal(World, Texts, deals) is { } next)
        {
            list.AddChild(Style.Paragraph(next, SideWide, Style.Small, Style.SoftInk));
        }
        return list;
    }

    private VBoxContainer Gifts(int city)
    {
        var row = Style.Row(7);
        foreach (var gift in _gifts)
        {
            row.AddChild(TipLayer.For(
                new WordButton(
                    Style.Row(5, TopBar.Picture(_studio.Of(gift.Load.Good), 28), Style.Column(-2, Style.Text($"{gift.Load.Amount}", Style.Body), Style.Text(Signed(gift.Trust), Style.Small, Style.Good))),
                    () => Send(city, gift.Load), _obstacle is not null)
                { Name = $"Gift{gift.Load.Good}" },
                () => new(Texts["page.gift", gift.Text], _obstacle ?? Texts["page.gifts.help"], gift.Effects)));
        }
        return Style.Column(
            5, Style.Text(Texts["page.gifts"], Style.Name, Style.Ink, true), row,
            Style.Paragraph(_gifts.Count == 0 ? Texts["page.gifts.none"] : _obstacle ?? Texts["page.gifts.help"], SideWide, Style.Small, _obstacle is null ? Style.SoftInk : Style.Care));
    }

    private void Send(int city, Load load)
    {
        _play.Give([new SendGift(city, load.Good, load.Amount)]);
        _play.Say(Texts["sent.gift"]);
    }

    private WordButton Words(string key, Sign sign, Action press, string name = "", string? obstacle = null)
    {
        var button = new WordButton(Style.Row(6, new Glyph(sign, 17), Style.Text(Texts[key], Style.Body)), press, obstacle is not null) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        TipLayer.For(button, () => new(Texts[key], obstacle ?? Texts[$"{key}.help"]));
        if (name.Length > 0)
        {
            button.Name = name;
        }
        return button;
    }

    private static string Signed(int value) => value > 0 ? $"+{value}" : value < 0 ? $"−{-value}" : "0";
}

/// <summary>The value on its scale, with the last days as a thin line above it.</summary>
internal sealed partial class RelationBar : Control
{
    private const float Wide = 150;
    private const float Chart = 24;
    private const float Bar = 8;
    private readonly RelationMeter? _meter;
    private readonly Color _color;

    public RelationBar()
    {
    }

    public RelationBar(RelationMeter meter, Color color)
    {
        (_meter, _color) = (meter, color);
        CustomMinimumSize = new(Wide, Chart + Bar + 3);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        if (_meter is null)
        {
            return;
        }
        float Share(int value) => (value - _meter.Least) / (100f - _meter.Least);
        var past = _meter.Past;
        if (past.Count > 1)
        {
            // The line uses its own scale, so a small change is still visible.
            var (low, high) = (past.Min(), past.Max());
            var middle = (low + high) / 2f;
            var range = Mathf.Max(16, high - low);
            Vector2[] line = [.. past.Select((value, i) => new Vector2(2 + ((Wide - 44) * i / (past.Count - 1)), (Chart / 2) - ((value - middle) / range * (Chart - 7))))];
            DrawPolyline(line, new Color(_color, 0.75f), 2, true);
            DrawCircle(line[^1], 3, _color, true, -1, true);
        }
        DrawString(GetThemeDefaultFont(), new(Wide - 38, Chart - 5), $"{_meter.Value}".Replace('-', '−'), HorizontalAlignment.Right, 38, Style.Lead, Style.Ink);
        var bar = new Rect2(0, Chart, Wide, Bar);
        DrawStyleBox(Style.Box(Style.Hollow, Style.Hollow, 3, 0), bar);
        var (zero, now) = (Share(0) * Wide, Share(_meter.Value) * Wide);
        DrawStyleBox(Style.Box(_color, _color, 3, 0), new Rect2(Mathf.Min(zero, now), Chart, Mathf.Max(3, Mathf.Abs(now - zero)), Bar));
        if (_meter.Least < 0)
        {
            DrawLine(new(zero, Chart - 2), new(zero, Chart + Bar + 2), Style.BronzeDark, 2);
        }
    }
}

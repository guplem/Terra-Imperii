using Godot;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Keys;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Orders;

namespace Terra.Game.Interface;

/// <summary>
/// The page about one neighbor: what matters now, the four parts of the relation, what they hold against us, and the deals.
/// <see cref="DealPage"/> is the window of a new one. The reasons and the past are behind the arrow. The time goes on, and the player still sees the city.
/// </summary>
internal sealed partial class RelationPage : PageFrame
{
    private const float FlagSize = 34;
    private const float NameWide = 100;
    private const float TrendSize = 11;
    private const float SignSize = 20;
    private const float CommandWide = 66;
    private const int NamedTabs = 3;
    private static readonly Sign[] Parts = [Sign.Trust, Sign.Fear, Sign.Trade, Sign.Grievances];

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private string _shape = "";
    private int _asked;

    public RelationPage(PlayState play, IconStudio studio)
    {
        (_play, _studio) = (play, studio);
        Visible = false;
    }

    public RelationPage()
        : this(null!, null!)
    {
    }

    protected override Texts Texts => _play.Texts;

    private Sim.Core.World World => _play.Whole;

    /// <summary>Builds the page again only when a word or a number changed.</summary>
    public void Refresh()
    {
        if (_play.Mode == Mode.Leading)
        {
            _play.IsRelationOpen = false;
        }
        IsOpen = _play.IsRelationOpen && !_play.IsDealsOpen;
        if (!IsOpen || _play.Neighbor is not { } city)
        {
            _asked = 0;
            return;
        }
        var isMet = NeighborNews.IsMet(World, city);
        var place = NeighborNews.Place(World, city);
        var age = place is null ? null : NeighborNews.Age(World, Texts, place);
        var meters = RelationWords.Meters(World, Texts, city);
        var deals = new DealsHere(DealRows.Waiting(World, city), [.. SquareRows.Orders(World, Texts).Where(order => order.City == city && order.Step != OrderStep.Yes)], DealRows.Agreed(World, Texts, city), RelationWords.Deals(World, Texts, city));
        var now = isMet ? RelationBrief.Now(World, Texts, city) : RelationBrief.Unmet(World, Texts, city);
        var shape = string.Join('|', meters.Select(meter => $"{meter.Value},{meter.Change},{string.Join(',', meter.Past)},{string.Join(',', meter.Reasons)}")
            .Append($"{deals.Waiting}{string.Join(',', deals.Ours)}{_asked}{DealGuess.NoOrder(World, Texts, city)}{_play.CanBuildSquare}").Concat(deals.Agreed.Select(deal => $"{deal.Id}{deal.Cost}{string.Join(',', deal.Gives.Concat(deal.Gets))}")).Concat(deals.Others.Select(deal => $"{deal}")).Append($"{now}{HasRest}")
            .Append($"{isMet}{place is null}{age}{string.Join(',', _play.Neighbors.Select(each => MessengerWords.Waiting(World, each)))} {city} {string.Join(',', _play.Neighbors)} {string.Join(',', RelationWords.Ties(World, Texts, city))}")
            .Concat(RelationWords.Character(World, Texts, city)));

        // A new page takes the button away below a finger that is still down, and the click gets lost.
        if (shape != _shape && !Input.IsMouseButtonPressed(MouseButton.Left))
        {
            _shape = shape;
            Style.Clear(this);
            var page = Style.Column(6, [.. Tabs(city), Top(city, now, isMet)]);
            if (isMet)
            {
                Fill(page, city, now, meters, deals);
            }
            else
            {
                page.AddChild(Style.Paragraph(Texts["page.find"], Wide, Style.Body, Style.SoftInk));
            }
            page.AddChild(new PartLine());
            page.AddChild(Commands(city, place is not null, age));
            AddChild(page);
        }
        Put();
    }

    protected override void Again()
    {
        _shape = "";
        Refresh();
    }

    private VBoxContainer Top(int city, PageNow now, bool isMet)
    {
        var level = RelationWords.LevelOf(World, city);
        var face = isMet ? TipLayer.For(new Glyph(Style.FaceOf(level), 26, Style.Of(level)), () => new(RelationWords.StanceOf(World, Texts, city).Text)) : null;
        var talk = now.Helper == 0 || DealRows.Waiting(World, city) is not null ? null : StateLine.Link(_studio.OfPerson(World, now.Helper), Texts["verb.Talk"], () => _play.Talk(city));
        if (talk is not null)
        {
            talk.Name = "TalkButton";
            TipLayer.For(talk, () => new(Texts["page.messenger"], Texts["page.messenger.help"]));
        }
        return Head(
            new FlagSign(NeighborNews.FlagOf(World, city), FlagSize), isMet ? RelationWords.Name(World, city) : Texts["setup.neighbor"], Line(now, talk),
            _play.ToggleRelation, Texts.KeyOf(KeyActions.Neighbors), face, isMet);
    }

    private void Fill(VBoxContainer page, int city, PageNow now, IReadOnlyList<RelationMeter> meters, DealsHere deals)
    {
        page.AddChild(new PartLine());
        page.AddChild(Style.Column(0, [.. meters.Zip(Parts).Select(part => Row(part.First, part.Second))]));
        if (RelationBrief.Bad(meters) is { Count: > 0 } bad)
        {
            var reasons = Style.Quiet(new HFlowContainer());
            reasons.AddThemeConstantOverride("h_separation", Style.Apart);
            foreach (var reason in bad)
            {
                reasons.AddChild(Bad(reason));
            }
            page.AddChild(reasons);
        }
        page.AddChild(new PartLine());
        page.AddChild(Deals(city, deals));
        if (HasRest)
        {
            page.AddChild(new PartLine());
            page.AddChild(Rest(More(city, now, meters, RelationWords.NextDeal(World, Texts, city, deals.Others))));
        }
    }

    // With one neighbor there is nothing to choose. Many flags have no room for their names, so the tip has them.
    private IEnumerable<Control> Tabs(int city) => _play.Neighbors is not { Count: > 1 } known ? [] :
    [
        new Steps([.. known.Select((each, place) =>
        {
            var name = NeighborNews.Name(World, Texts, each);
            var flag = Style.Row(4, [new FlagSign(NeighborNews.FlagOf(World, each), 22), .. MessengerWords.Waiting(World, each) is null ? (Control[])[] : [new Glyph(Sign.Warning, 14, Style.Care)]]);
            return new Step(known.Count <= NamedTabs ? name : "", () => _play.OpenRelation(each), $"Tab{place + 1}", () => new(name), flag);
        })], known.ToList().IndexOf(city)) { SizeFlagsHorizontal = SizeFlags.ShrinkBegin },
    ];

    // The name of a part must stay, because a sign alone does not say what trust or anger is.
    private HBoxContainer Row(RelationMeter meter, Sign sign)
    {
        var name = Style.Text(Texts[$"relation.{meter.Name}"]);
        name.CustomMinimumSize = new(NameWide, 0);
        var bar = new Meter(Style.Row(Style.Near, new Glyph(sign, SignSize, Style.SoftInk), name)) { Name = $"Part{meter.Name}" };
        bar.Set(RelationBrief.Bar(meter));
        var color = RelationBrief.IsBetter(meter) switch { true => Style.Good, false => Style.Bad, _ => Style.SoftInk };
        var trend = new Glyph(meter.Change > 0 ? Sign.Up : meter.Change < 0 ? Sign.Down : Sign.None, TrendSize, color) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var row = Style.Row(Style.Tight, bar, trend);
        row.AccessibilityName = $"{Texts[$"relation.{meter.Name}"]}: {meter.Value}. {meter.Word}";
        return TipLayer.For(row, () => new(
            Texts[$"relation.{meter.Name}"], meter.Word, string.Join('\n', new[] { meter.Change == 0 ? "" : Trend(meter) }.Concat(meter.Reasons.Take(4).Select(reason => $"{Signed(reason.Points)}  {reason.Text}")).Where(line => line.Length > 0))));
    }

    private string Trend(RelationMeter meter) => Texts[meter.Change > 0 ? "trend.up" : "trend.down", Math.Abs(meter.Change)];

    // A click on a wrong goes to its place.
    private Control Bad(Reason reason)
    {
        var words = Style.Row(6, new Glyph(Sign.Down, 13, Style.Bad), Style.Text(reason.Brief));
        Control line = reason.At is { } at
            ? new WordButton(words, () => LookAt(at))
            { Name = "Wrong", IsLink = true }
            : words;
        return TipLayer.For(line, () => new(reason.Text, $"{Signed(-Math.Abs(reason.Points))}"));
    }

    private void LookAt(Position place)
    {
        _play.IsRelationOpen = false;
        _play.LookAt(place);
    }

    private CommandRow Commands(int city, bool isKnown, string? age)
    {
        var row = new CommandRow();
        CommandButton Button(string verb, Sign sign, Action press, string name, string help, bool isLoss = false) =>
            new(sign, Texts[verb], "", press, CommandWide, isLoss) { Name = name, Tip = () => new(Texts[verb], help) };
        var go = Button("verb.Center", Sign.Center, () =>
        {
            _play.IsRelationOpen = false;
            _play.Visit(city);
        }, "SeeCity", isKnown ? $"{Texts["page.city.help"]} {age}".TrimEnd() : Texts["refusal.NotMet"]);
        go.IsOff = !isKnown;
        // The way out of a raid is always there, so a player who wants no fight never needs one.
        row.Set([go], RelationWords.Peace(World, Texts, city) is { } peace ? Button("verb.GiveIn", Sign.PutDown, () => _play.Give([peace.Order]), "GiveInButton", peace.Result, true) : null);
        return row;
    }

    // The whole story: what they are like, what they feel about others, and why each part is as it is.
    private VBoxContainer More(int city, PageNow now, IReadOnlyList<RelationMeter> meters, string? nextDeal)
    {
        var known = RelationWords.Character(World, Texts, city);
        var all = Style.Column(5, Style.Paragraph(now.More, Wide, Style.Body), Style.Paragraph(known.Count == 0 ? Texts["page.character.unknown"] : string.Join(". ", known), Wide, Style.Small, Style.SoftInk));
        if (nextDeal is not null)
        {
            all.AddChild(Style.Paragraph(nextDeal, Wide, Style.Small, Style.SoftInk));
        }
        foreach (var tie in RelationWords.Ties(World, Texts, city))
        {
            var color = tie.Level == Level.Bad ? Style.Bad : tie.Level == Level.Good ? Style.Good : Style.SoftInk;
            all.AddChild(Style.Row(6, new FlagSign(NeighborNews.FlagOf(World, tie.City), 18), Style.Text(tie.Text, Style.Small, color)));
        }
        foreach (var meter in meters.Where(meter => meter.Reasons.Count > 0 || meter.Past.Distinct().Count() > 1))
        {
            var title = Style.Column(0, Style.Text(Texts[$"relation.{meter.Name}"], Style.Small, Style.TerracottaDark), Style.Paragraph(meter.Word, Wide - PastLine.Wide - Style.Near, Style.Small, Style.SoftInk));
            all.AddChild(Style.Row(Style.Near, title, new PastLine(meter.Past)));
            foreach (var reason in meter.Reasons)
            {
                var isGood = meter.Name == "Grievances" ? reason.Points < 0 : reason.Points > 0;
                var color = meter.Name == "Fear" ? Style.SoftInk : isGood ? Style.Good : Style.Bad;
                var row = Style.Row(6, new Glyph(isGood || meter.Name == "Fear" ? Sign.Up : Sign.Down, TrendSize, color) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Points(reason.Points, color), Style.Paragraph(reason.Text, Wide - 62, Style.Small));

                // A wrong at a place leads there.
                all.AddChild(reason.At is { } at ? new WordButton(row, () => LookAt(at)) { IsBare = true, AccessibilityName = reason.Text } : row);
            }
        }
        return all;
    }

    private static Label Points(int points, Color color)
    {
        var number = Style.Text($"{Math.Abs(points)}", Style.Small, color);
        number.CustomMinimumSize = new(26, 0);
        return number;
    }

    private static string Signed(int value) => value > 0 ? $"+{value}" : value < 0 ? $"−{-value}" : "0";
}

/// <summary>How a value went in the last days, as a thin line.</summary>
internal sealed partial class PastLine : Control
{
    public const float Wide = 120;
    private const float High = 26;
    private const float LeastRange = 16;
    private readonly IReadOnlyList<int> _past = [];

    public PastLine()
    {
    }

    public PastLine(IReadOnlyList<int> past)
    {
        _past = past;
        CustomMinimumSize = new(Wide, High);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Style.Quiet(this);
    }

    public override void _Draw()
    {
        if (_past.Count < 2)
        {
            return;
        }

        // The line uses its own scale, so a small change is still visible.
        var (low, high) = (_past.Min(), _past.Max());
        var (middle, range) = ((low + high) / 2f, Mathf.Max(LeastRange, high - low));
        Vector2[] line = [.. _past.Select((value, i) => new Vector2(2 + ((Wide - 8) * i / (_past.Count - 1)), (High / 2) - ((value - middle) / range * (High - 8))))];
        DrawPolyline(line, new Color(Style.Lines[0], 0.8f), 2, true);
        DrawCircle(line[^1], 3, Style.Lines[0], true, -1, true);
    }
}

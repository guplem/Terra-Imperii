using Godot;
using Terra.Game.Play;
using Terra.Play.Diplomacy;
using Terra.Play.Keys;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Deals;
using Terra.Sim.Orders;

namespace Terra.Game.Interface;

/// <summary>
/// The page of the deals: what goes on and until when, and a new deal with the two lists "we give" and "we get". It takes
/// the place of the page of the neighbor.
/// </summary>
internal sealed partial class DealPage : PageFrame
{
    private const float FlagSize = 34;
    private const int Gap = 22;
    private const float ListWide = (Wide - Gap) / 2;
    private const float StopSide = 24;
    private const float CommandWide = 66;
    private const int TicksBetweenLooks = 40;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private (int, DealParts, DealParts, bool, string?, int, string?) _seen;
    private long _seenAt = long.MinValue;
    private int _asked;
    private DealDraft? _sent;
    private string _shape = "";

    public DealPage(PlayState play, IconStudio studio)
    {
        (_play, _studio) = (play, studio);
        Visible = false;

        // The lines of a new page get their height a moment later. The page takes its place then, and not with the next look:
        // else its buttons move away below a finger that comes down in between.
        MinimumSizeChanged += Put;
    }

    public DealPage()
        : this(null!, null!)
    {
    }

    protected override Texts Texts => _play.Texts;

    private Sim.Core.World World => _play.Whole;

    /// <summary>Builds the page again only when a word changed. The rules answer some times in a second, and after each click.</summary>
    public void Refresh()
    {
        if (_sent?.IsOnTheWay(World) == true)
        {
            _play.Say(Texts["deal.sent", RelationWords.Name(World, _sent.City)]);
            _sent = null;
        }
        IsOpen = _play.IsDealsOpen;
        if (!IsOpen)
        {
            (_seenAt, _asked) = (long.MinValue, 0);
            return;
        }
        var draft = _play.Draft;

        // Somebody can be free at any moment, and a deal can end. The player must not wait for these two.
        var now = (draft.City, draft.Gives, draft.Gets, draft.IsEachSeason, DealWords.Obstacle(World, Texts, draft), DealWords.Rows(World, Texts, draft.City).Count, draft.Limit);
        // A new page takes the button away below a finger that is still down, and the click gets lost.
        if (!Input.IsMouseButtonPressed(MouseButton.Left) && (now != _seen || _seenAt == long.MinValue || Math.Abs(World.Now - _seenAt) > TicksBetweenLooks))
        {
            (_seen, _seenAt) = (now, World.Now);
            Look(draft, now.Item5);
        }
        Put();
    }

    protected override void Again() => _seenAt = long.MinValue;

    private void Look(DealDraft draft, string? obstacle)
    {
        var city = draft.City;
        var rows = DealWords.Rows(World, Texts, city);
        var (ours, theirs) = (DealWords.Options(World, Texts, city, true, draft), DealWords.Options(World, Texts, city, false, draft));
        var (reply, now) = (DealWords.Reply(World, Texts, city), DealWords.Now(World, Texts, draft));
        var shape = string.Join('|', rows.Select(row => $"{row.Id},{string.Join(',', row.Gives)},{string.Join(',', row.Gets)},{row.Cost}")
            .Concat(ours.Concat(theirs).Select(option => $"{option.Id},{option.Name}"))
            .Append($"{city};{draft.Gives};{draft.Gets};{draft.IsEachSeason};{reply};{now};{obstacle};{_asked}"));
        if (shape == _shape)
        {
            return;
        }
        _shape = shape;
        Style.Clear(this);
        var page = Style.Column(7, Head(
            new FlagSign(NeighborNews.FlagOf(World, city), FlagSize), RelationWords.Name(World, city), TipLayer.For(Line(now), () => new(now.Words, now.More == now.Words ? "" : now.More)), _play.ToggleRelation, Texts.KeyOf(KeyActions.Neighbors), hasMore: false));
        page.AddChild(new PartLine());
        if (rows.Count > 0)
        {
            foreach (var (row, number) in rows.Select((row, number) => (row, number)))
            {
                page.AddChild(Running(row, number));
            }
            page.AddChild(new PartLine());
        }
        if (reply is not null)
        {
            page.AddChild(Answer(draft, city, reply));
        }
        page.AddChild(Style.Row(Gap, List(draft, ours, true), List(draft, theirs, false)));
        page.AddChild(Rhythm(draft));
        page.AddChild(new PartLine());
        page.AddChild(End(draft, obstacle));
        AddChild(page);
    }

    // What we give is always on the left, as in the new deal below. The days and the trips that are left are in the tip.
    private VBoxContainer Running(DealLine row, int number)
    {
        VBoxContainer Of(IReadOnlyList<string> names, IReadOnlyList<string> parts, float width)
        {
            var list = Style.Column(0);
            list.CustomMinimumSize = new(width, 0);
            foreach (var (name, part) in names.Zip(parts))
            {
                list.AddChild(TipLayer.For(Style.Paragraph(name, width, Style.Small), () => new(name, part)));
            }
            return list;
        }
        var isSure = _asked == row.Id;
        var key = row.IsBreach ? "deal.stop" : "deal.let-go";
        var sides = Style.Row(6, Of(row.Names.Gives, row.Gives, ListWide - 12), new Glyph(Sign.Into, 16, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Of(row.Names.Gets, row.Gets, ListWide - StopSide - 16));
        if (!isSure)
        {
            sides.AddChild(new SlotButton(StopSide, "", () => Stop(row.Id), sign: Sign.Close) { Name = $"StopDeal{number}", IsBare = true, SizeFlagsVertical = SizeFlags.ShrinkCenter, Tip = () => new(Texts[key], $"{Texts[$"{key}.help"]} {(row.IsBreach ? row.Cost : "")}".TrimEnd()) });
            return Style.Column(4, sides);
        }

        // A broken word costs much and nobody can take it back, so the page asks again and says the price.
        var sure = new WordButton(Style.Row(6, new Glyph(Sign.Danger, 17, Style.Bad), Style.Text(Texts[$"{key}-sure"], Style.Body, Style.Bad)), () => Stop(row.Id)) { Name = $"StopDeal{number}", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        return Style.Column(4, sides, Style.Row(Style.Near, Style.Paragraph(row.Cost, Wide - 180, Style.Small, Style.Bad), sure));
    }

    private void Stop(int deal)
    {
        if (_asked == deal)
        {
            _play.Give([new EndDeal(deal)]);
        }
        (_asked, _seenAt) = (_asked == deal ? 0 : deal, long.MinValue);
    }

    private Steps Rhythm(DealDraft draft)
    {
        Step Of(string name, bool isOn) => new(Texts[$"deal.{name}"], () =>
        {
            if (!isOn)
            {
                draft.ChangeRhythm();
            }
        }, $"Deal{TopBar.Capital(name)}", () => new(Texts[$"deal.{name}"], Texts[$"deal.{name}.help"]));
        return new([Of("once", !draft.IsEachSeason), Of("season", draft.IsEachSeason)], draft.IsEachSeason ? 1 : 0) { SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
    }

    // The words of the messenger who came back.
    private VBoxContainer Answer(DealDraft draft, int city, string words)
    {
        var part = Style.Column(4, Style.Row(8, new Glyph(Sign.Person, 20, Style.SoftInk), Style.Paragraph(words, Wide - 30, Style.Body)));
        if (DealTalks.LastReply(World, city, Sim.Cities.Ownership.FirstCity) is { IsCounter: true } reply)
        {
            var take = new WordButton(Style.Row(6, new Glyph(Sign.Done, 17, Style.Good), Style.Text(Texts["deal.take-price"], Style.Body)), () => draft.Take(reply.Gives, reply.Gets)) { Name = "TakePrice", SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
            part.AddChild(TipLayer.For(take, () => new(Texts["deal.take-price"], Texts["deal.take-price.help"])));
        }
        return part;
    }

    private VBoxContainer List(DealDraft draft, IReadOnlyList<DealOption> options, bool isGift)
    {
        var list = Style.Column(3, Style.Text(Texts[isGift ? "deal.we-give" : "deal.we-get"], Style.Small, Style.TerracottaDark));
        list.CustomMinimumSize = new(ListWide, 0);
        if (options.Any(option => option.IsGoods))
        {
            var goods = Style.Quiet(new HFlowContainer { CustomMinimumSize = new(ListWide, 0) });
            goods.AddThemeConstantOverride("h_separation", 4);
            goods.AddThemeConstantOverride("v_separation", 2);
            foreach (var option in options.Where(option => option.IsGoods))
            {
                goods.AddChild(Goods(draft, option, isGift));
            }
            list.AddChild(goods);
        }
        foreach (var option in options.Where(option => !option.IsGoods))
        {
            list.AddChild(Promise(draft, option, isGift));
        }
        return list;
    }

    // One click on the tile is one load more, and the small sign on its corner takes one away.
    private Tile Goods(DealDraft draft, DealOption option, bool isGift)
    {
        var amount = draft.Chosen(isGift, option.Part) is { } part ? part.Load.Amount * part.Loads : 0;
        var tile = new Tile(_studio.Of(option.Part.Load.Good), () => draft.Change(isGift, option.Part, 1))
        {
            Name = option.Id,
            Number = amount == 0 ? "" : $"{amount}",
            IsChosen = amount > 0,
            AccessibilityName = option.Name,
            Tip = () => new(option.Name, option.Text),
        };
        if (amount > 0)
        {
            tile.AddChild(new SlotButton(18, "", () => draft.Change(isGift, option.Part, -1), sign: Sign.Down) { Name = $"Less{option.Id}", Position = new(-3, -3), Tip = () => new($"−{option.Part.Load.Amount}") });
        }
        return tile;
    }

    // What is in the deal is gold, as each choice.
    private static WordButton Promise(DealDraft draft, DealOption option, bool isGift)
    {
        var isIn = draft.Chosen(isGift, option.Part) is not null;
        var button = new WordButton(Style.Row(6, new Glyph(isIn ? Sign.Done : Sign.None, 15, Style.Good), Style.Paragraph(option.Name, ListWide - 42, Style.Small)), () =>
        {
            if (option.Trade is { } trade)
            {
                draft.Toggle(trade);
            }
            else
            {
                draft.Toggle(isGift, option.Part);
            }
        })
        { Name = option.Id, IsBare = !isIn };
        return TipLayer.For(button, () => new(option.Name, option.Text));
    }

    private CommandRow End(DealDraft draft, string? obstacle)
    {
        var send = new CommandButton(Sign.Person, Texts["verb.Send"], "", () => Send(draft), CommandWide)
        {
            Name = "SendDeal",
            IsOff = obstacle is not null,
            Tip = () => new(Texts["deal.send"], obstacle ?? Texts["deal.send.help"], DealWords.Cost(World, Texts, draft) ?? ""),
        };
        var back = new CommandButton(Sign.Left, Texts["verb.Back"], "", _play.CloseDeals, CommandWide) { Name = "DealBack", Tip = () => new(Texts["verb.Back"], Texts["deal.back.help"]) };
        var row = new CommandRow();
        row.Set([send, back]);
        return row;
    }

    // The rules answer a moment later. The draft stays until a messenger has it.
    private void Send(DealDraft draft)
    {
        _play.Give([draft.Order]);
        _sent = draft;
    }
}

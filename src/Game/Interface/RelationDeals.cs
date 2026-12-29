using Godot;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim.Orders;

namespace Terra.Game.Interface;

/// <summary>The deals on the page of a neighbor: their messenger, our last offer, what both agreed on, and the payments.</summary>
internal sealed partial class RelationPage
{
    private const int Edge = 7;
    private const float Inside = Wide - (2 * Edge);
    private const float DealSide = (Inside - 24 - (2 * 6)) / 2;
    private const float PartSize = 28;

    /// <summary>All that goes on between the two cities.</summary>
    /// <param name="Waiting">Their messenger with an offer, or null.</param>
    /// <param name="Ours">Our last offer, or null.</param>
    /// <param name="Agreed">What both agreed on.</param>
    /// <param name="Others">Payments and shared views.</param>
    private sealed record DealsHere(int? Waiting, OfferLine? Ours, IReadOnlyList<AgreedDeal> Agreed, IReadOnlyList<TradeLine> Others);

    private VBoxContainer Deals(int city, DealsHere deals)
    {
        var title = Style.Text(Texts["deal.list"], Style.Body, Style.TerracottaDark);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var list = Style.Column(6, Style.Row(6, title, Gold("DealsButton", Texts["deal.new"], Sign.Plus, _play.OpenDeals, new(Texts["deal.new"], Texts["deal.new.help"]))));
        if (deals.Waiting is { } messenger)
        {
            var words = Style.Text(Texts["deal.row.came"]);
            (words.SizeFlagsHorizontal, words.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
            list.AddChild(DealLook.Box(Style.Row(Style.Near, TopBar.Picture(_studio.OfPerson(World, messenger), PartSize), words,
                Gold("SeeOffer", Texts["deal.see"], Sign.None, () => _play.OpenOffer(city), new(Texts["deal.see.offer"], Texts["deal.see.help"]))), Edge));
        }
        if (deals.Ours is { } line)
        {
            list.AddChild(Offer(line, city));
        }
        foreach (var (deal, number) in deals.Agreed.Select((deal, number) => (deal, number)))
        {
            list.AddChild(Agreed(deal, number));
        }
        foreach (var (deal, number) in deals.Others.Select((deal, number) => (deal, number)))
        {
            list.AddChild(Other(deal, number));
        }
        return list;
    }

    private static WordButton Gold(string name, string words, Sign sign, Action press, Tip tip)
    {
        Control[] parts = [.. sign == Sign.None ? (Control[])[] : [new Glyph(sign, 13, Style.Ink) { SizeFlagsVertical = SizeFlags.ShrinkCenter }], Style.Text(words)];
        return TipLayer.For(new WordButton(Style.Row(5, parts), press) { Name = name, IsMain = true, SizeFlagsVertical = SizeFlags.ShrinkCenter, AccessibilityName = tip.Title }, () => tip);
    }

    // What it was about, and below it the messenger or the answer.
    private PanelContainer Offer(OfferLine line, int city)
    {
        var about = Style.Row(6, Style.Paragraph(line.Text, Inside - (line.IsRefused ? 30 : 0), Style.Small, Style.SoftInk));
        if (line.IsRefused)
        {
            about.AddChild(Cross("ForgetOffer", () => _forgotten.Add((city, line.At)), () => new(Texts["deal.row.forget"])));
        }
        var color = line.IsRefused ? Style.Bad : Style.Ink;
        var state = Style.Row(7, new Glyph(line.IsRefused ? Sign.Close : Sign.Feet, line.IsRefused ? 13 : 20, color) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Style.Paragraph(line.State, Inside - 30, Style.Body, color));
        return DealLook.Box(Style.Column(2, about, state), Edge);
    }

    // Both sides stay in sight until all is done, also the side that is done already.
    private PanelContainer Agreed(AgreedDeal deal, int number)
    {
        var title = Style.Text(deal.Title);
        title.AddThemeFontOverride("font", Style.Strong);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var isSure = _asked == deal.Id;
        var key = deal.IsBreach ? "deal.stop" : "deal.let-go";
        var head = Style.Row(6, title);
        if (isSure)
        {
            head.AddChild(Cross("KeepDeal", () => _asked = 0, () => new(Texts["deal.keep"])));
        }
        else
        {
            // A cross only hides a row. This one has words, because it can cost much. The first click shows the price.
            head.AddChild(TipLayer.For(new WordButton(Style.Text($"{Texts[key]}…", Style.Small, Style.SoftInk), () => Stop(deal.Id)) { Name = $"StopDeal{number}", IsBare = true, SizeFlagsVertical = SizeFlags.ShrinkCenter }, () => new(Texts[key], $"{Texts[$"{key}.help"]} {(deal.IsBreach ? deal.Cost : "")}".TrimEnd())));
        }
        var all = Style.Column(4, head);
        if (!deal.IsPresent)
        {
            var arrows = DealLook.Arrows();
            arrows.CustomMinimumSize = new(24, 24);
            all.AddChild(Style.Row(6, Side("deal.title.we-give", "We", deal.Gives, DealSide), arrows, Side("deal.title.they-give", "They", deal.Gets, DealSide)));
        }
        else
        {
            // A present has only one side.
            all.AddChild(deal.Gives.Count > 0 ? Side("deal.title.we-give", "We", deal.Gives, Inside) : Side("deal.title.they-give", "They", deal.Gets, Inside));
        }
        if (isSure)
        {
            // A broken word costs much and nobody can take it back, so the page asks again and says the price.
            var sure = new WordButton(Style.Row(6, new Glyph(Sign.Danger, 17, Style.Bad), Style.Text(Texts[$"{key}-sure"], Style.Body, Style.Bad)), () => Stop(deal.Id)) { Name = $"StopDeal{number}", SizeFlagsVertical = SizeFlags.ShrinkCenter };
            all.AddChild(Style.Row(Style.Near, Style.Paragraph(deal.Cost, Inside - 170, Style.Small, Style.Bad), sure));
        }
        return DealLook.Box(all, Edge);
    }

    private VBoxContainer Side(string title, string who, IReadOnlyList<DealProgress> parts, float width)
    {
        var list = Style.Column(5, [Style.Text(Texts[title], Style.Small, Style.TerracottaDark), .. parts.Count == 0 ? (Control[])[Style.Text(TopBar.Capital(Texts["deal.part.nothing"]), Style.Small, Style.SoftInk)] : [.. parts.Select(part => Part(part, who, width))]]);
        list.CustomMinimumSize = new(width, 0);
        return list;
    }

    private HBoxContainer Part(DealProgress part, string who, float width)
    {
        var name = Style.Paragraph(part.Card.Name, width - PartSize - 6 - (part.Count.Length > 0 ? 62 : 0), Style.Small);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var first = Style.Row(4, name);
        if (part.Count.Length > 0)
        {
            var count = Style.Text(part.Count, Style.Small);
            count.AddThemeFontOverride("font", Style.Strong);
            first.AddChild(count);
        }
        var color = part.Level switch { Level.Good => Style.Good, Level.Bad => Style.Bad, _ => Style.SoftInk };
        var words = Style.Column(-1, first);
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (part.Card.Line.Length > 0)
        {
            words.AddChild(Style.Paragraph(part.Card.Line, width - PartSize - 6, Style.Mark, Style.SoftInk));
        }
        words.AddChild(Style.Paragraph(part.State, width - PartSize - 6, Style.Mark, color));
        var picture = DealLook.Picture(_studio, part.Card.Part, PartSize);
        picture.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        var row = Style.Row(6, picture, words);
        row.Name = $"{who}{part.Card.Id}"; // A robot looks for both sides.
        return TipLayer.For(row, () => new($"{part.Card.Name}: {part.State}", part.More.Length > 0 ? part.More : part.Card.Text));
    }

    private void Stop(int deal)
    {
        if (_asked == deal)
        {
            _play.Give([new EndDeal(deal)]);
        }
        _asked = _asked == deal ? 0 : deal;
    }

    // A payment, or the view that friends share.
    private HBoxContainer Other(TradeLine deal, int number)
    {
        var row = Style.Row(6, deal.IsView
            ? [new Glyph(Sign.Follow, SignSize, Style.SoftInk), Style.Text(TopBar.Capital(deal.State), Style.Small)]
            : [TopBar.Picture(_studio.Of(deal.Owed.Good), 24), Style.Text(deal.Text, Style.Small)]);
        if (deal.IsWaiting)
        {
            row.AddChild(new Glyph(Sign.Warning, 16, Style.Care) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        }
        row.AccessibilityName = $"{deal.Text}. {deal.State}";
        TipLayer.For(row, () => new(deal.Text, deal.State));
        row.AddChild(Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }));
        if (deal.IsView)
        {
            row.AddChild(Cross($"EndDeal{number}", () => _play.Give([new EndAgreement(deal.Id)]), () => new(Texts["deal.end-view"], Texts["deal.end-view.help"])));
        }
        return row;
    }

    private static SlotButton Cross(string name, Action press, Func<Tip> tip) =>
        new(22, "", press, sign: Sign.Close) { Name = name, IsBare = true, SizeFlagsVertical = SizeFlags.ShrinkCenter, Tip = tip };
}

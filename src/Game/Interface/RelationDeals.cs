using Godot;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim.Orders;

namespace Terra.Game.Interface;

/// <summary>The deals on the page of a neighbor: their messenger, our orders for them, what both agreed on, and the payments.</summary>
internal sealed partial class RelationPage
{
    private const int Edge = 7;
    private const float Inside = Wide - (2 * Edge);
    private const float PartSize = 28;

    /// <summary>All that goes on between the two cities.</summary>
    /// <param name="Waiting">Their messenger with an offer, or null.</param>
    /// <param name="Ours">Our orders for them in the square, also with their no.</param>
    /// <param name="Agreed">What both agreed on.</param>
    /// <param name="Others">Payments and shared views.</param>
    private sealed record DealsHere(int? Waiting, IReadOnlyList<SquareOrder> Ours, IReadOnlyList<AgreedDeal> Agreed, IReadOnlyList<TradeLine> Others);

    private VBoxContainer Deals(int city, DealsHere deals)
    {
        var title = Style.Text(Texts["deal.list"], Style.Body, Style.TerracottaDark);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var list = Style.Column(6, Style.Row(6, title, New(city)));
        if (deals.Waiting is { } messenger)
        {
            var words = Style.Text(Texts["deal.row.came"]);
            (words.SizeFlagsHorizontal, words.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
            list.AddChild(DealLook.Box(Style.Row(Style.Near, TopBar.Picture(_studio.OfPerson(World, messenger), PartSize), words,
                DealLook.Gold("SeeOffer", Texts["deal.see"], Sign.None, () => _play.OpenOffer(city), new(Texts["deal.see.offer"], Texts["deal.see.help"]))), Edge));
        }
        foreach (var (order, number) in deals.Ours.Select((order, number) => (order, number)))
        {
            list.AddChild(OrderBox.Of(_play, _studio, order, number, Inside));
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

    // Each deal of ours begins at the square. Before the city has one, the button gives it to the hand.
    private WordButton New(int city)
    {
        if (_play.CanBuildSquare)
        {
            return DealLook.Gold("BuildSquare", Texts["step.Square"], Sign.Build, _play.BuildSquare, new(Texts["step.Square"], Texts["refusal.NeedsSquare"]));
        }
        var obstacle = DealGuess.NoOrder(World, Texts, city);
        return DealLook.Gold("DealsButton", Texts["deal.new"], Sign.Plus, () => _play.OpenDeals(city), new(Texts["deal.new"], obstacle ?? Texts["deal.new.help"]), obstacle is not null);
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
        all.AddChild(DealSides.Of(_studio, Texts, deal, Inside));
        if (isSure)
        {
            // A broken word costs much and nobody can take it back, so the page asks again and says the price.
            var sure = new WordButton(Style.Row(6, new Glyph(Sign.Danger, 17, Style.Bad), Style.Text(Texts[$"{key}-sure"], Style.Body, Style.Bad)), () => Stop(deal.Id)) { Name = $"StopDeal{number}", SizeFlagsVertical = SizeFlags.ShrinkCenter };
            all.AddChild(Style.Row(Style.Near, Style.Paragraph(deal.Cost, Inside - 170, Style.Small, Style.Bad), sure));
        }
        return DealLook.Box(all, Edge);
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

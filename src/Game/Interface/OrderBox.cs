using Godot;
using Terra.Game.Play;
using Terra.Play.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;

namespace Terra.Game.Interface;

/// <summary>One order of the square: what it is about, and below it how far it is. The panel of the square and the page of the neighbor show the same box.</summary>
internal static class OrderBox
{
    private const int Edge = 7;
    private const float FlagSize = 20;
    private const float SignSize = 18;
    private const float CrossSize = 22;

    /// <param name="play">It gives the orders.</param>
    /// <param name="studio">It has the pictures.</param>
    /// <param name="order">The order.</param>
    /// <param name="number">Its place in the list, for the robot.</param>
    /// <param name="wide">The room between the edges.</param>
    /// <param name="hasFlag">The panel has orders for several neighbors, so each one says for whom it is.</param>
    public static PanelContainer Of(PlayState play, IconStudio studio, SquareOrder order, int number, float wide, bool hasFlag = false)
    {
        var texts = play.Texts;
        var room = wide - (order.Close is null ? 0 : CrossSize + 6);
        List<Control> first = [];
        if (hasFlag)
        {
            var name = Style.Text(order.Name, Style.Body);
            name.AddThemeFontOverride("font", Style.Strong);
            var flag = new FlagSign(NeighborNews.FlagOf(play.Whole, order.City), FlagSize) { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            first.AddRange([flag, name]);
            room -= FlagSize + name.GetCombinedMinimumSize().X + 12;
        }
        var about = Style.Paragraph(order.Text, room, Style.Small, Style.SoftInk);
        (about.SizeFlagsHorizontal, about.SizeFlagsVertical) = (Control.SizeFlags.ExpandFill, Control.SizeFlags.ShrinkCenter);
        first.Add(about);
        if (order.Close is { } close)
        {
            // Before an answer, the order itself ends. After it, only the line goes away.
            var help = order.IsOpen ? texts["square.row.end.help"] : order.Step == OrderStep.Yes ? texts["deal.row.forget.help"] : "";
            first.Add(new SlotButton(CrossSize, "", () => play.Give([order.Step == OrderStep.Yes ? new CloseDeal(order.Id) : new EndDeal(order.Id)]), sign: Sign.Close)
            {
                Name = $"CloseOrder{number}",
                IsBare = true,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                Tip = () => new(close, help),
            });
        }
        var all = Style.Column(3, Style.Row(6, [.. first]), State(studio, order, wide));
        if (order.Bar is { } state)
        {
            var bar = new MeterBar { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            bar.Set(state);
            all.AddChild(bar);
        }
        if (order.Agreed is { } agreed)
        {
            all.AddChild(DealSides.Of(studio, texts, agreed, wide));
        }
        var box = DealLook.Box(all, Edge);
        box.Name = $"Order{number}";
        return box;
    }

    // The good that comes together stands for itself. All others have a sign, and who only waits has none.
    private static HBoxContainer State(IconStudio studio, SquareOrder order, float wide)
    {
        var (sign, color) = order.Step switch
        {
            OrderStep.Lacks => (Sign.Warning, Style.Care),
            OrderStep.Walks => (Sign.Feet, Style.Ink),
            OrderStep.Yes => (Sign.Done, Style.Good),
            OrderStep.No => (Sign.Close, Style.Bad),
            OrderStep.Waits => (Sign.None, Style.SoftInk),
            _ => (Sign.None, Style.Ink),
        };
        List<Control> row = [];
        if (order.Good != Good.None)
        {
            row.Add(TopBar.Picture(studio.Of(order.Good), SignSize + 2));
        }
        if (sign != Sign.None)
        {
            row.Add(new Glyph(sign, order.Step == OrderStep.No ? 13 : SignSize, color) { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
        }
        row.Add(Style.Paragraph(order.State, wide - (row.Count * (SignSize + 8)), Style.Body, color));
        return Style.Row(6, [.. row]);
    }
}

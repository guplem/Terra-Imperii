using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Money;
using Terra.Sim.Money;

namespace Terra.Game.Money;

/// <summary>The controls for the numbers of one pay. A panel and the page of the chest have the same ones.</summary>
internal static class PayNumbers
{
    /// <param name="play">It gives the order.</param>
    /// <param name="row">The pay.</param>
    /// <param name="now">The pay at the moment of a change, so that one number does not put the other one back.</param>
    /// <param name="name">For a robot.</param>
    /// <param name="hasBring">The number to bring shows also where it is 0.</param>
    /// <param name="title">It stands before the first number. Without it, the words say what the number is for.</param>
    public static IEnumerable<NumberSlider> Of(PlayState play, PayRow row, Func<PayRow> now, string name, bool hasBring, Control? title = null)
    {
        var texts = play.Texts;
        if (row.HasCoins)
        {
            var words = row.Rate.Way == PayWay.Day ? texts["pay.number.day"] : texts["pay.number", PayWords.Measure(texts, row)];
            yield return Tip(new($"{name}Coins", title ?? Words(words), row.Rate.Coins, row.MostCoins, coins => Send(rate => rate with { Coins = coins }), row.Kind.UsualFor(row.Rate.Way).Coins), words, row.MostCoins);
        }
        if (row.HasBring && (hasBring || row.ShowsBring))
        {
            var words = texts["pay.number.bring"];
            var bring = Tip(new($"{name}Bring", !row.HasCoins && title is not null ? title : Words(words), row.Rate.Bring, row.MostToBring, load => Send(rate => rate with { Bring = load }), row.Kind.UsualFor(row.Rate.Way).Bring), words, row.MostToBring, row.HasCoins && row.Work == PaidWork.Place ? texts["pay.number.bring.help"] : "");
            bring.SetMeta("bring", true);
            yield return bring;
        }

        // A number for the logs is no number for the day.
        void Send(Func<PayRate, PayRate> with)
        {
            if (now() is var old && old.Rate.Way == row.Rate.Way)
            {
                play.Pay(old with { Rate = with(old.Rate) });
            }
        }

        NumberSlider Tip(NumberSlider number, string words, int most, string help = "") => TipLayer.For(number, () => new(words, $"{help}\n{texts["pay.write", most]}".TrimStart()));
    }

    /// <summary>The empty line for <see cref="Meaning"/>.</summary>
    /// <param name="wide">The room of the panel.</param>
    public static Label Line(float wide)
    {
        var line = Style.Paragraph("", wide, Style.Small, Style.SoftInk);
        (line.Name, line.Visible) = ("PayMeaning", false);
        return line;
    }

    /// <summary>Fills a line beside the numbers: what the pay would mean for the people while the knob moves. It is empty at the usual pay.</summary>
    /// <param name="play">It knows the city.</param>
    /// <param name="line">The line, from <see cref="Line"/>.</param>
    /// <param name="numbers">The controls of one pay.</param>
    /// <param name="now">The pay of now.</param>
    /// <param name="onlyMoving">A page with many pays shows the line only for the one that the player moves.</param>
    /// <returns>It writes the line again for the pay of now.</returns>
    public static Action Meaning(PlayState play, Label line, IReadOnlyList<NumberSlider> numbers, Func<PayRow> now, bool onlyMoving)
    {
        foreach (var number in numbers)
        {
            number.Moved += coins => Say(now() is var row && number.HasMeta("bring") ? row with { Rate = row.Rate with { Bring = coins } } : row with { Rate = row.Rate with { Coins = coins } });
        }
        return Refresh;

        void Refresh()
        {
            if (numbers.Any(number => number.IsBusy))
            {
                return;
            }
            if (onlyMoving || now() is not { } row || row.Rate == row.Kind.UsualFor(row.Rate.Way))
            {
                line.Visible = false;
                return;
            }
            Say(row);
        }

        void Say(PayRow row) => (line.Text, line.Visible) = (PayMood.Meaning(play.World, play.Texts, row), true);
    }

    private static Label Words(string text) => Style.Text(text, Style.Small, Style.SoftInk);
}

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
            yield return Tip(new($"{name}Coins", title ?? Words(words), row.Rate.Coins, row.MostCoins, coins => Send(rate => rate with { Coins = coins })), words, row.MostCoins);
        }
        if (row.HasBring && (hasBring || row.ShowsBring))
        {
            var words = texts["pay.number.bring"];
            var bring = Tip(new($"{name}Bring", !row.HasCoins && title is not null ? title : Words(words), row.Rate.Bring, row.MostToBring, load => Send(rate => rate with { Bring = load })), words, row.MostToBring, row.HasCoins && row.Work == PaidWork.Place ? texts["pay.number.bring.help"] : "");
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

    private static Label Words(string text) => Style.Text(text, Style.Small, Style.SoftInk);
}

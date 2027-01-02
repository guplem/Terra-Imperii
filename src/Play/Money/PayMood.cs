using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Money;
using Terra.Sim.Work;

namespace Terra.Play.Money;

/// <summary>What a pay does to the people, in words: before the player chooses it, and after the days with it.</summary>
public static class PayMood
{
    // "Half" is more words than a number, and it says more.
    private const int Half = 50;
    private const int NearHalf = 5;

    /// <summary>What these numbers would mean for the people of this work, while the knob moves.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="row">The work with the numbers below the finger.</param>
    public static string Meaning(World world, Texts texts, PayRow row)
    {
        var (number, chest) = (FeltPay.NumberOf(row.Kind, row.Rate), CoinRules.PayPercent(world));
        var percent = FeltPay.Promise(number, chest);
        var value = FeltPay.Value(percent, false);

        // Only who works at a place looks for better work. The people of a site, a soldier and a messenger do not.
        var canGo = row.Work == PaidWork.Place;
        List<string> lines = [value == 0 ? texts["pay.mood.usual"]
            : value > 0 ? texts[canGo && number - 100 > 100 - FeltPay.Little ? "pay.mood.high.calls" : "pay.mood.high"]
            : texts[percent < FeltPay.VeryLittle ? "pay.mood.none" : percent < FeltPay.Little ? "pay.mood.low" : "pay.mood.little", Part(texts, percent)]];
        if (canGo && number < FeltPay.Little)
        {
            lines.Add(texts["pay.mood.go"]);
        }
        if (chest < 100)
        {
            lines.Add(texts["pay.mood.chest", chest]);
        }
        return string.Join(' ', lines);
    }

    /// <summary>What the family of this person earned on its last days, with the way out, or nothing when the pay is good.</summary>
    public static string Felt(World world, Texts texts, Entity person) => FeltPay.Of(world, person) is { } felt && FeltPay.Value(felt.Percent, false) < 0
        ? FeltPay.IsGoodNow(world, person) ? texts["pay.felt.over"] : texts[felt.IsChest ? "pay.felt.Chest" : CoinRules.PayPercent(world) < FeltPay.Little ? "pay.felt.Both" : "pay.felt.Number", Part(texts, felt.Percent)] : "";

    /// <summary>The person left a badly paid work some days ago, such as "Left other work for a better pay: Quarry", or nothing.</summary>
    public static string Moved(World world, Texts texts, Entity person) =>
        world.TryGet<PayWish>(person, out var wish) && wish.HasLeft && world.TryGet<Sim.Buildings.Building>(new(wish.Place), out var place)
            ? texts["pay.moved", BuildingWords.Name(world, texts, place)] : "";

    /// <summary>The people who left this place for a better pay in the last days, or null.</summary>
    public static (string Words, string More)? Left(World world, Texts texts, Entity place) =>
        world.Ours<PayWish>().Count(item => item.Component.HasLeft && item.Component.Place == place.Id) is > 0 and var count
            ? (texts["pay.left", count], texts["pay.left.help"]) : null;

    private static string Part(Texts texts, int percent) => percent < FeltPay.VeryLittle ? texts["pay.part.none"]
        : Math.Abs(percent - Half) <= NearHalf ? texts["pay.part.half"] : texts["pay.part", percent];
}

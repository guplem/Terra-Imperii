using Terra.Sim.Core;

namespace Terra.Sim.Money;

/// <summary>
/// The part of the usual pay that the chest gives, in percent. A nearly empty chest gives less, so that nobody stands without
/// pay in the evening. A chest with more than the pay of a year gives more, or the coins of a city that stopped to grow would
/// all end in the chest, and no family could buy a comfort.
/// </summary>
internal static class PayPart
{
    /// <summary>The usual pay.</summary>
    public const int Usual = 100;

    /// <summary>The most that a full chest gives.</summary>
    public const int Most = 200;

    /// <summary>With less than the pay of so many hundredths of a day, all earn less.</summary>
    private const int LowChest = 50;

    /// <summary>The least part of the pay. The chest still gives no coin that it does not have.</summary>
    private const int LeastPay = 10;

    /// <summary>Above the usual pay, the part changes by so much from one look to the next one. So no number on the screen jumps.</summary>
    private const int Step = 10;

    /// <param name="now">The part until this look.</param>
    /// <param name="coins">What lies in the chest.</param>
    /// <param name="day">The full pay of a day.</param>
    /// <param name="year">The full pay of the last year, or 0 when the city does not pay for a whole year yet.</param>
    public static int Next(int now, long coins, long day, long year)
    {
        var low = day * LowChest / 100;
        if (low > 0 && coins < low)
        {
            return (int)Math.Max(LeastPay, coins * 10 / low * 10);
        }
        var goal = year <= 0 ? Usual : (int)Math.Clamp(coins * 10 / year * 10, Usual, Most);
        return Math.Max(Usual, Math.Clamp(goal, Math.Max(now, Usual) - Step, Math.Max(now, Usual - Step) + Step));
    }

    /// <summary>The full pay of the last year, or 0 when the city does not pay for a whole year yet.</summary>
    public static long YearOf(Chest chest) =>
        chest.Past.Items.Count < Calendar.DaysPerYear ? 0 : chest.Past.Items.TakeLast(Calendar.DaysPerYear).Sum(day => day.Due);
}

using System.Globalization;
using Calendar = Terra.Sim.Core.Calendar;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Money;

namespace Terra.Measure;

/// <summary>How the chest and the purses of one city go, at the end of each day.</summary>
internal sealed class MoneyBook
{
    private readonly List<(long Tick, Chest Chest, double Purse, double Poor, bool IsWhole, int Mood, double Low)> _days = [];

    /// <summary>One year. One day says little, because a load of today can be paid tomorrow.</summary>
    private const int Span = Calendar.DaysPerYear;

    public void See(World world)
    {
        // Right after the sunrise, because then the day before is whole.
        if (world.Now % Calendar.TicksPerDay != 1 || CoinRules.Of(world) is not { PaySince: >= 0 } chest)
        {
            return;
        }
        var families = FamilyUnits.All(world, Ownership.FirstCity);
        long[] purses = [.. families.Select(family => Purses.Of(world, family[0])?.Coins ?? 0).Order()];
        if (purses.Length == 0)
        {
            return;
        }
        var poor = families.Count(family => Purses.Of(world, family[0]) is { } purse && purse.Yesterday(world.Now).Given > 0);
        // A family that worked and bought for some days: does its pay cover its food and wood at the normal prices?
        var settled = families.Select(family => Purses.Of(world, family[0])).OfType<Purse>().Where(purse => purse.Past.Items.Count >= Span).Select(purse => purse.Past.Items.TakeLast(Span).ToArray()).ToArray();
        var isSettled = world.Now - chest.SaleSince > (Span + 1) * Calendar.TicksPerDay && settled.Length > 0;
        var low = isSettled ? settled.Count(days => days.Sum(day => day.Earned) < days.Sum(day => day.Food + day.Fuel)) * 100.0 / settled.Length : double.NaN;
        _days.Add((world.Now, chest, purses[purses.Length / 2], poor * 100.0 / purses.Length, chest.PaySince < world.Now - Calendar.TicksPerDay, Terra.Sim.Moods.Mood.Average(world, Ownership.FirstCity), low));
        if (CoinRules.All(world) != chest.Struck - chest.Gone)
        {
            throw new InvalidOperationException($"The coins of the world changed at {world.Now}.");
        }
    }

    /// <summary>One row for each year. The coins are means of the cities that pay, for each family or for each day.</summary>
    public static void Print(string player, int years, MoneyBook[] cities)
    {
        Console.WriteLine();
        Console.WriteLine($"The coins of the {player} player, in means of the cities that pay.");
        Console.WriteLine();
        Console.WriteLine("| Year | Cities that pay | Families | Chest at the end | Middle purse at the end | All coins for a family | Pay in a day | Sold in a day | Of it wood | Free in a day | Struck in a day | Days with less pay, % | Least pay, % | Families with city bread, % | Tax in a day | Mean mood | Families that earn less than their food and wood cost, % |");
        Console.WriteLine("| --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: |");
        for (var year = 0; year < years; year++)
        {
            var all = cities.Select(city => city._days.Where(day => (day.Tick - 1) / Calendar.TicksPerYear == year).ToArray()).Where(days => days.Length > 0).ToArray();
            var ends = all.Select(days => days[^1]).ToArray();
            var whole = all.SelectMany(days => days).Where(day => day.IsWhole).ToArray();
            string Mean<T>(IReadOnlyList<T> of, Func<T, double> value) => of.Count == 0 ? "" : of.Average(value).ToString("0", CultureInfo.InvariantCulture);
            Console.WriteLine($"| {year + 1} | {all.Length} | {Mean(ends, day => day.Chest.Families)} | {Mean(ends, day => day.Chest.Coins / 100.0)} | {Mean(ends, day => day.Purse / 100)} | "
                + $"{Mean(ends, day => (day.Chest.Struck - day.Chest.Gone) / 100.0 / Math.Max(1, day.Chest.Families))} | {Mean(whole, day => day.Chest.Yesterday.Paid / 100.0)} | {Mean(whole, day => day.Chest.Yesterday.Sold / 100.0)} | {Mean(whole, day => day.Chest.Yesterday.Fuel / 100.0)} | "
                + $"{Mean(whole, day => day.Chest.Yesterday.Given / 100.0)} | {Mean(whole, day => day.Chest.Yesterday.Struck / 100.0)} | {Mean(whole, day => day.Chest.Yesterday.Percent < 100 ? 100 : 0)} | {(whole.Length == 0 ? "" : whole.Min(day => day.Chest.Yesterday.Percent))} | {Mean(whole, day => day.Poor)} | {Mean(whole, day => day.Chest.Yesterday.Tax / 100.0)} | {Mean(whole, day => day.Mood)} | {Mean([.. whole.Where(day => !double.IsNaN(day.Low))], day => day.Low)} |");
        }
    }
}

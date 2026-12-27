using Terra.Play.History;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Money;

namespace Terra.Play.Money;

/// <summary>The chest and the purses in the last years, for the chart that the page of the city uses too.</summary>
public static class CoinChart
{
    /// <summary>Null before the second value, because one dot shows no way.</summary>
    public static LifeSheet? Of(World world, Texts texts)
    {
        if (CoinRules.Of(world) is not { Past.Items: { Count: > 0 } days } chest)
        {
            return null;
        }

        // A day ends at the next sunrise.
        var last = world.Now / Calendar.TicksPerDay * Calendar.TicksPerDay;
        long At(int number) => last - ((days.Count - 1 - number) * (long)Calendar.TicksPerDay);
        Line Line(string name, int look, Func<CoinDay, long> value, long now) => new(texts[$"budget.line.{name}"], look,
            [.. days.Select((day, number) => new Point(At(number), CoinWords.Whole(value(day)))).Where(point => point.At < world.Now), new(world.Now, CoinWords.Whole(now))]);
        var chart = new Chart("Coins", texts["budget.chart"], "", Level.Good,
            [Line("chest", 0, day => day.Chest, chest.Coins), Line("purses", 1, day => day.Purses, CoinRules.All(world) - chest.Coins)], []);
        return chart.Lines[0].Points.Count < 2 ? null
            : new(At(0), world.Now, [chart], TimeAxis.Of(texts, At(0), world.Now), [], "", "", [], [], null, false);
    }
}

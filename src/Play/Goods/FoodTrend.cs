using Terra.Sim.Core;
using Terra.Sim.History;

namespace Terra.Play.Goods;

/// <summary>Does the food last longer than a day ago? Only a change that matters counts.</summary>
public static class FoodTrend
{
    // In hundredths of a day.
    private const int Matters = 25;

    /// <returns>1 for more, -1 for less, and 0 for about the same or for a city that is too young.</returns>
    public static int Of(World world, int now)
    {
        var before = CityHistory.Of(world)?.Samples.Items.LastOrDefault(sample => sample.At <= world.Now - Calendar.TicksPerDay);
        return before is null || Math.Abs(now - before.FoodDays) < Matters ? 0 : Math.Sign(now - before.FoodDays);
    }
}

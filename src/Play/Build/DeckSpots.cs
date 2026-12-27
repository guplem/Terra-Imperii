using System.Numerics;

namespace Terra.Play.Build;

/// <summary>Where the people of a bridge wait for their next job.</summary>
internal static class DeckSpots
{
    /// <summary>The best place that nobody has. A person who already waits stays there.</summary>
    /// <param name="plan">The work of the bridge.</param>
    /// <param name="floor">The end of the floor.</param>
    /// <param name="isEndBusy">Others need the end of the floor.</param>
    /// <param name="person">The number of the person.</param>
    /// <param name="worker">The person who has no job.</param>
    /// <param name="people">All people of the crew.</param>
    public static Vector2 Free(DeckPlan plan, float floor, bool isEndBusy, int person, DeckWorker worker, SortedDictionary<int, DeckWorker> people)
    {
        var bank = new Vector2(1.9f + (0.5f * people.Keys.TakeWhile(other => other != person).Count()), -1);
        if (floor < 1.9f)
        {
            return bank;
        }
        var free = plan.Spots(floor, isEndBusy).Where(spot => spot.Y > 0
            && people.All(pair => pair.Key == person || Vector2.Distance(pair.Value.Spot ?? pair.Value.Feet, spot) > 0.42f)).ToArray();
        return worker.Spot is { } now && free.Contains(now) ? now : free.Length > 0 ? free[0] : bank;
    }
}

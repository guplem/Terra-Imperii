namespace Terra.Sim.Saves;

/// <summary>Before format 42, no city counted its weddings. The lives of its people and its dead still tell them.</summary>
internal static class OldWeddings
{
    private const string Log = "Terra.Sim.Families.CityLog";

    /// <summary>Gives the log of each city its own number.</summary>
    /// <param name="saved">The save.</param>
    internal static void Count(SavedWorld saved)
    {
        if (saved.Kinds.All(kind => kind.Name != Log))
        {
            return;
        }
        var owners = All(saved, "Terra.Sim.Cities.Owner").ToDictionary(item => item.Id, item => (int)(long)item.Thing["City"]!);

        // Both partners have a line. One of them can be gone.
        var weddings = All(saved, "Terra.Sim.Lives.Life")
            .GroupBy(item => owners.GetValueOrDefault(item.Id), item => ((item.Thing["Lines"] as SavedThing)?["_lines"] as object?[] ?? []).OfType<SavedThing>().Count(line => $"{line["Event"]}" == "Married"))
            .ToDictionary(city => city.Key, city => (city.Sum() + 1L) / 2);

        // The log of a neighbor is on its city. The first city has no entity, so its log has one of its own.
        var cities = All(saved, "Terra.Sim.Cities.City").Select(item => item.Id).ToHashSet();
        var logs = All(saved, Log).ToDictionary(item => item.Thing, item => cities.Contains(item.Id) ? item.Id : 0);
        saved.AddField(Log, "Married", log =>
        {
            // Who left took the wedding along, and an old life forgets lines. Then nobody can say that the next one is the first.
            var isUnsure = saved.Now >= Core.Calendar.TicksPerYear || (long)log["Left"]! > 0;
            return Math.Max(weddings.GetValueOrDefault(logs.GetValueOrDefault(log)), isUnsure ? 1 : 0);
        });
    }

    private static IEnumerable<(int Id, SavedThing Thing)> All(SavedWorld saved, string kind) =>
        saved.Stores.Where(store => store.Things[0].Kind.Name == kind).SelectMany(store => store.Ids.Zip(store.Things));
}

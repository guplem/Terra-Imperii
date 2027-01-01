using Terra.Sim.Core;

namespace Terra.Sim.Saves;

/// <summary>
/// The save step for the statistics. Nobody counted before, so each city of an older game begins at zero in the moment when it opens.
/// The page says so, and no number is a guess.
/// </summary>
internal static class LateStatistics
{
    private const string Names = "Terra.Sim.History.";

    public static void Begin(SavedWorld saved)
    {
        // The first city keeps its counts at the land, and each other one at its own entity.
        int[] cities = [.. saved.Stores.Where(store => store.Things[0].Kind.Name is "Terra.Sim.Terrain.Land" or "Terra.Sim.Cities.City").SelectMany(store => store.Ids).Order()];
        if (cities.Length == 0)
        {
            return;
        }
        saved.Stores.Add(([.. cities], [.. cities.Select(_ => saved.Make(
            $"{Names}Statistics", ("Since", saved.Now), ("Year", saved.Now / LongerSeasons.OldYear), ("Total", None(saved)), ("Before", None(saved))))]));
    }

    private static SavedThing None(SavedWorld saved) => saved.Make($"{Names}Counts", ("_of", new SavedAmounts([])));
}

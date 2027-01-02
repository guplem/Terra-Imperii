namespace Terra.Sim.Saves;

/// <summary>Before format 58, a place had a list of what the player asked for, beside the numbers of its shelves.</summary>
internal static class OldAsks
{
    private static readonly string[] Orders = ["Terra.Sim.Orders.AskFor", "Terra.Sim.Orders.StopAsking"];

    /// <summary>Takes the lists away, and the orders for them that still wait.</summary>
    /// <param name="saved">The save.</param>
    internal static void End(SavedWorld saved)
    {
        foreach (var kind in (string[])["Terra.Sim.Orders.PendingOrder", "Terra.Sim.Orders.RefusedOrder"])
        {
            saved.Remove(kind, saved.Stores.Where(store => store.Things[0].Kind.Name == kind).SelectMany(store => store.Ids.Zip(store.Things))
                .Where(item => Orders.Contains((item.Second["Order"] as SavedThing)?.Kind.Name)).Select(item => (long)item.First).ToHashSet());
        }
        foreach (var gone in (string[])["Terra.Sim.Asks.AskList", "Terra.Sim.Asks.AskLines", "Terra.Sim.Asks.AskLine", "Terra.Sim.Asks.AskForm", .. Orders])
        {
            if (saved.Kinds.Any(kind => kind.Name == gone))
            {
                saved.Drop(gone);
            }
        }
    }
}
